using UnityEngine;

public class StringCheckpoint : MonoBehaviour
{
    [Header("Placement")]
    [SerializeField] private Transform placementPoint;

    public Transform PlacementPoint => placementPoint != null ? placementPoint : transform;

}
