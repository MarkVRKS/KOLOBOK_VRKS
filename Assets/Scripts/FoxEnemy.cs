using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class FoxEnemy : MonoBehaviour
{
    public Transform target;
    public float chaseSpeed = 8.8f;
    public float catchDistance = 2.3f;
    public float treeCircleRadius = 3.5f;
    private NavMeshAgent agent;
    private GameManager gameManager;
    private float repathTimer = 0f;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = chaseSpeed;
        gameManager = FindAnyObjectByType<GameManager>();
        if (target == null) {
            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (player != null) target = player.transform;
        }
        // спавн лисы
        if (!agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 15f, NavMesh.AllAreas)) {
            agent.Warp(hit.position);
        }
    }

    void Update()
    {
        if (target == null) return;
        if (gameManager != null && !gameManager.IsGameActive) {
            if (agent.isOnNavMesh) agent.isStopped = true;
            return;
        }
        if (agent.isOnNavMesh && agent.isStopped) {
            agent.isStopped = false;
        }
        // проверка поимки колобка лисой работает даже если лиса в этот кадр перестраивает путь
        Vector3 flatFox = new Vector3(transform.position.x, 0f, transform.position.z);
        Vector3 flatPlayer = new Vector3(target.position.x, 0f, target.position.z);
        float heightDiff = Mathf.Abs(target.position.y - transform.position.y);

        if (Vector3.Distance(flatFox, flatPlayer) <= catchDistance && heightDiff <= 2.1f) {
            if (gameManager != null) gameManager.TriggerGameOver();
            return;
        }

        if (!agent.isOnNavMesh) return;

        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f) {
            repathTimer = 0.15f;
            if (target.position.y - transform.position.y > 2.4f) {
                float angle = Time.time * 1.8f;
                Vector3 circleOffset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * treeCircleRadius;
                Vector3 waitPos = new Vector3(target.position.x, transform.position.y, target.position.z) + circleOffset;
                agent.SetDestination(waitPos);
            }
            else {
                agent.SetDestination(target.position);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerController>() != null) {
            if (gameManager != null) gameManager.TriggerGameOver();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.GetComponentInParent<PlayerController>() != null) {
            if (gameManager != null) gameManager.TriggerGameOver();
        }
    }
}