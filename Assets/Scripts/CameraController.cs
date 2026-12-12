using UnityEngine;

public class CameraController : MonoBehaviour
{
    public Transform target;
    public float distance = 7.5f;
    public float heightOffset = 1.6f;
    public float mouseSensitivity = 2.6f;
    public float minPitch = 10f;
    public float maxPitch = 60f;
    public float followSmooth = 16f;
    public float autoAlignDelay = 1.2f;
    public float autoAlignSpeed = 2.5f;
    public LayerMask wallCollisionMask = ~0;
    private float yaw = 0f;
    private float pitch = 22f;
    private float timeSinceMouseMove = 0f;
    private Rigidbody targetRb;

    void Start()
    {
        if (target == null) {
            enabled = false;
            return;
        }
        targetRb = target.GetComponent<Rigidbody>();
        yaw = target.eulerAngles.y;
        pitch = 22f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SnapBehindTarget();
    }

    void LateUpdate()
    {
        if (target == null || Time.timeScale == 0f) return;
        float mx = Input.GetAxis("Mouse X");
        float my = Input.GetAxis("Mouse Y");
        if (Mathf.Abs(mx) > 0.01f || Mathf.Abs(my) > 0.01f) {
            yaw += mx * mouseSensitivity;
            pitch -= my * mouseSensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            timeSinceMouseMove = 0f;
        }
        else {
            timeSinceMouseMove += Time.deltaTime;
            // гта 6
            if (timeSinceMouseMove >= autoAlignDelay && targetRb != null) {
                Vector3 flatVel = new Vector3(targetRb.linearVelocity.x, 0f, targetRb.linearVelocity.z);
                if (flatVel.magnitude > 2.5f) {
                    float targetYaw = Mathf.Atan2(flatVel.x, flatVel.z) * Mathf.Rad2Deg;
                    yaw = Mathf.LerpAngle(yaw, targetYaw, autoAlignSpeed * Time.deltaTime);
                }
            }
        }

        Vector3 focusPoint = target.position + Vector3.up * heightOffset;
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 dir = rotation * Vector3.back;
        float actualDistance = distance;
        if (Physics.Raycast(focusPoint, dir, out RaycastHit hit, distance, wallCollisionMask, QueryTriggerInteraction.Ignore)) {
            if (hit.transform != target && !hit.transform.IsChildOf(target))
            {
                actualDistance = Mathf.Max(2f, hit.distance - 0.4f);
            }
        }
        Vector3 desiredPosition = focusPoint + dir * actualDistance;
        transform.position = Vector3.Lerp(transform.position, desiredPosition, followSmooth * Time.deltaTime);
        transform.LookAt(focusPoint);
    }

    private void SnapBehindTarget()
    {
        Vector3 focusPoint = target.position + Vector3.up * heightOffset;
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        transform.position = focusPoint + rotation * Vector3.back * distance;
        transform.LookAt(focusPoint);
    }
}