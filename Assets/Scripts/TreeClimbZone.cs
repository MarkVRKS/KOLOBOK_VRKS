using UnityEngine;

public class TreeClimbZone : MonoBehaviour
{
    [Tooltip("центр ствола (если пусто то объект возьмётся сам)")]
    public Transform trunkCenter;

    [Tooltip("Пустые объекты на ветках где могут появиться монеты")]
    public Transform[] coinSpawnPoints;

    public Vector3 TrunkPosition => trunkCenter != null ? trunkCenter.position : transform.position;
}