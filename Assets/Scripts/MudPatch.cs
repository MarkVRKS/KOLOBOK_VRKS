using UnityEngine;

public class MudPatch : MonoBehaviour
{
    [Tooltip("Множитель скорости в грязи (0.4 = 40% от обычной скорости)")]
    public float slowMultiplier = 0.4f;

    [Tooltip("Длительность замедления в секундах")]
    public float slowDuration = 3f;

    private void OnTriggerEnter(Collider other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player != null)
        {
            player.ApplyMudSlow(slowMultiplier, slowDuration);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player != null)
        {
            player.ApplyMudSlow(slowMultiplier, slowDuration);
        }
    }
}