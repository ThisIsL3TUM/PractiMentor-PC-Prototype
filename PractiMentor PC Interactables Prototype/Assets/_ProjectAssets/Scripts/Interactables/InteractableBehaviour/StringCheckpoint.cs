using UnityEngine;

public class StringCheckpoint : MonoBehaviour
{
    [Header("Placement")]
    [SerializeField] private Transform placementPoint;

    [Header("Slider Validation")]
    [SerializeField] private Socket checkpointSocket;

    public Transform PlacementPoint => placementPoint != null ? placementPoint : transform;

    public Socket CheckpointSocket => checkpointSocket;

}
