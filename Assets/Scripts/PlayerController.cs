using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerController : MonoBehaviour
{
    [Header("Движение и прыжок")]
    public float moveAcceleration = 30f;
    public float maxSpeed = 14f;
    public float jumpVelocity = 9.5f;
    public LayerMask groundMask = ~0;

    [Header("Рывок (Shift) и эффекты")]
    public float dashVelocity = 16f;
    public float dashCooldown = 2f;
    public ParticleSystem moveParticles;
    public ParticleSystem dashParticles;
    public TrailRenderer trailRenderer;

    [Header("Лазание по деревьям")]
    public float climbSpeed = 7.5f;

    private Rigidbody rb;
    private Collider playerCollider;
    private GameManager gameManager;
    private Transform camTransform;

    private bool jumpRequest = false;
    private bool dashRequest = false;
    private float dashCooldownTimer = 0f;
    private float dashBoostTimer = 0f;
    private float coyoteTimer = 0f;

    // Замедление от грязи
    private float mudSlowTimer = 0f;
    private float mudSpeedMultiplier = 1f;

    private TreeClimbZone nearbyTree = null;
    private TreeClimbZone climbingTree = null;
    private float climbRegrabCooldown = 0f;

    void Start() {
        rb = GetComponent<Rigidbody>();
        playerCollider = GetComponent<Collider>();
        if (rb == null) {
            Debug.LogError("[PlayerController] На Колобке нет Rigidbody!");
            enabled = false;
            return;
        }

        rb.interpolation = RigidbodyInterpolation.Interpolate;
        gameManager = FindAnyObjectByType<GameManager>();
        if (Camera.main != null) camTransform = Camera.main.transform;
    }

    void Update() {
        if (gameManager != null && !gameManager.IsGameActive) return;
        if (dashCooldownTimer > 0f) dashCooldownTimer -= Time.deltaTime;
        if (dashBoostTimer > 0f) dashBoostTimer -= Time.deltaTime;
        if (climbRegrabCooldown > 0f) climbRegrabCooldown -= Time.deltaTime;

        if (mudSlowTimer > 0f) {
            mudSlowTimer -= Time.deltaTime;
            if (mudSlowTimer <= 0f) {
                mudSlowTimer = 0f;
                mudSpeedMultiplier = 1f;
            }
        }

        if (IsGrounded())
            coyoteTimer = 0.14f;
        else if (coyoteTimer > 0f)
            coyoteTimer -= Time.deltaTime;
        if (Input.GetKeyDown(KeyCode.Space) && (coyoteTimer > 0f || climbingTree != null)) {
            jumpRequest = true;
            coyoteTimer = 0f;
        }
        if (Input.GetKeyDown(KeyCode.LeftShift) && dashCooldownTimer <= 0f && climbingTree == null) {
            dashRequest = true;
        }

        UpdateMoveParticles();
    }

    public void ApplyMudSlow(float multiplier, float duration = 3f) {
        mudSpeedMultiplier = Mathf.Min(mudSpeedMultiplier == 1f ? multiplier : mudSpeedMultiplier, multiplier);
        mudSlowTimer = Mathf.Max(mudSlowTimer, duration);
    }

    private float CurrentSpeedFactor => mudSlowTimer > 0f ? mudSpeedMultiplier : 1f;

    private void UpdateMoveParticles() {
        if (moveParticles == null || rb == null) return;
        var emission = moveParticles.emission;
        float speed = rb.linearVelocity.magnitude;
        emission.rateOverTime = speed > 1.2f ? Mathf.Clamp(speed * 3f, 8f, 35f) : 0f;
    }

    void FixedUpdate() {
        if (rb == null) return;
        if (gameManager != null && !gameManager.IsGameActive) return;

        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");
        Vector3 moveDir = GetCameraRelativeMove(h, v);

        // игрок цепляется к дереву только если колобок реально едет в ствол 
        if (climbingTree == null && nearbyTree != null && climbRegrabCooldown <= 0f) {
            Vector3 toTrunk = GetDirectionToTrunk(nearbyTree);
            bool pushingIntoTree = moveDir.sqrMagnitude > 0.05f && Vector3.Dot(moveDir.normalized, toTrunk) > 0.35f;
            bool airGrab = !IsGrounded() && v > 0.2f;
            if (pushingIntoTree || airGrab) {
                StartClimbing(nearbyTree);
            }
        }
        if (climbingTree != null) {
            HandleTreeClimbing(h, v);
        }
        else {
            HandleGroundMovement(moveDir);
        }
        if (transform.position.y < -10f) {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    private Vector3 GetCameraRelativeMove(float h, float v) {
        Vector3 forward = camTransform != null ? camTransform.forward : Vector3.forward;
        Vector3 right = camTransform != null ? camTransform.right : Vector3.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 dir = forward * v + right * h;
        return dir.magnitude > 1f ? dir.normalized : dir;
    }

    private Vector3 GetDirectionToTrunk(TreeClimbZone tree) {
        Vector3 trunkPoint = new Vector3(tree.TrunkPosition.x, transform.position.y, tree.TrunkPosition.z);
        return (trunkPoint - transform.position).normalized;
    }

    private void StartClimbing(TreeClimbZone tree) {
        climbingTree = tree;
        rb.useGravity = false;
        rb.linearVelocity = Vector3.zero;
    }

    private void StopClimbing() {
        climbingTree = null;
        rb.useGravity = true;
    }

    private void HandleGroundMovement(Vector3 moveDir) {
        float factor = CurrentSpeedFactor;
        float effectiveMaxSpeed = maxSpeed * factor;

        rb.AddForce(moveDir * (moveAcceleration * factor), ForceMode.Acceleration);

        if (dashBoostTimer <= 0f) {
            Vector3 horizontalVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            if (horizontalVel.magnitude > effectiveMaxSpeed) {
                Vector3 clamped = horizontalVel.normalized * effectiveMaxSpeed;
                rb.linearVelocity = new Vector3(clamped.x, rb.linearVelocity.y, clamped.z);
            }
        }

        if (dashRequest) {
            Vector3 forward = camTransform != null ? camTransform.forward : Vector3.forward;
            forward.y = 0f;
            forward.Normalize();
            Vector3 dashDir = moveDir.sqrMagnitude > 0.01f ? moveDir.normalized : forward;
            rb.AddForce(dashDir * (dashVelocity * factor), ForceMode.VelocityChange);
            dashCooldownTimer = dashCooldown;
            dashBoostTimer = 0.4f;
            dashRequest = false;

            if (dashParticles != null) dashParticles.Play();
        }

        if (jumpRequest) {
            Vector3 vel = rb.linearVelocity;
            if (vel.y < 0f) vel.y = 0f;
            rb.linearVelocity = vel;
            rb.AddForce(Vector3.up * jumpVelocity, ForceMode.VelocityChange);
            jumpRequest = false;
        }
    }

    private void HandleTreeClimbing(float h, float v) {
        Vector3 toTrunk = GetDirectionToTrunk(climbingTree);
        Vector3 tangentRight = Vector3.Cross(Vector3.up, toTrunk).normalized;

        // когда колобок спускается к земле а игрок жмёт s и колобок спокойно слезает с дерева
        if (v < -0.2f && IsGrounded()) {
            StopClimbing();
            climbRegrabCooldown = 0.4f;
            rb.AddForce(-toTrunk * 4f, ForceMode.VelocityChange);
            return;
        }
        // если игрок не жмёт кнопки то он висит на месте и не соскальзываем, если жмет кнопки — то он ездит по стволу
        bool hasInput = Mathf.Abs(h) > 0.05f || Mathf.Abs(v) > 0.05f;
        float effectiveClimbSpeed = climbSpeed * CurrentSpeedFactor;
        Vector3 targetVelocity = hasInput
            ? (Vector3.up * v + tangentRight * h) * effectiveClimbSpeed + toTrunk * 0.45f
            : Vector3.zero;

        rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, targetVelocity, 14f * Time.fixedDeltaTime);

        if (jumpRequest) {
            Vector3 awayFromTrunk = -toTrunk;
            StopClimbing();
            climbRegrabCooldown = 0.4f;
            rb.linearVelocity = Vector3.zero;
            Vector3 jumpDir = (awayFromTrunk * 0.75f + Vector3.up).normalized;
            rb.AddForce(jumpDir * (jumpVelocity * 1.15f), ForceMode.VelocityChange);
            jumpRequest = false;
        }
    }

    private bool IsGrounded() {
        float radius = playerCollider != null ? playerCollider.bounds.extents.y : 0.5f;
        float checkDist = radius + 0.35f;
        bool rayHit = Physics.Raycast(transform.position, Vector3.down, checkDist, groundMask, QueryTriggerInteraction.Ignore);
        if (rayHit) return true;
        Vector3 spherePos = transform.position + Vector3.down * (radius * 0.75f);
        return Physics.CheckSphere(spherePos, radius * 0.55f, groundMask, QueryTriggerInteraction.Ignore);
    }

    private void OnTriggerEnter(Collider other) {
        Coin coin = other.GetComponentInParent<Coin>();
        if (coin != null && coin.Collect()) {
            if (gameManager != null) gameManager.AddScore();
            return;
        }

        if (other.GetComponentInParent<FoxEnemy>() != null) {
            if (gameManager != null) gameManager.TriggerGameOver();
            return;
        }

        TreeClimbZone tree = other.GetComponent<TreeClimbZone>();
        if (tree != null) {
            nearbyTree = tree;
        }
    }

    private void OnTriggerExit(Collider other) {
        TreeClimbZone tree = other.GetComponent<TreeClimbZone>();
        if (tree != null) {
            if (tree == nearbyTree) nearbyTree = null;
            if (tree == climbingTree) StopClimbing();
        }
    }

    private void OnCollisionEnter(Collision collision) {
        if (collision.gameObject.GetComponentInParent<FoxEnemy>() != null) {
            if (gameManager != null) gameManager.TriggerGameOver();
        }
    }
}