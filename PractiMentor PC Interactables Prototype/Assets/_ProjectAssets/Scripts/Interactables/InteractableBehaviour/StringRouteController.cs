using System.Collections;
using UnityEngine;

public class StringRouteController : MonoBehaviour
{

    [Header("References")]
    [SerializeField] private StringBehaviour stringBehaviour;
    [SerializeField] private HandController handController;
    [SerializeField] private SliderTarget stringSliderTarget;

    [Header("Required Order")]
    [SerializeField] private StringCheckpoint[] checkpoints;

    private int currentStep;

    public StringCheckpoint CurrentCheckpoint => currentStep < checkpoints.Length 
        ? checkpoints[currentStep] 
        : null;

    private void Awake()
    {
        if (stringBehaviour == null)
            stringBehaviour = GetComponent<StringBehaviour>();
    }

    private void OnEnable()
    {
        if (handController != null)
            handController.InteractionCompleted += OnInteractionCompleted;
    }

    private void OnDisable()
    {
        if (handController != null)
            handController.InteractionCompleted -= OnInteractionCompleted;
    }

    private void OnInteractionCompleted(InteractionCompletedEvent interactionEvent)
    {
        if (interactionEvent.Type != InteractionType.SliderCompleted)
        {
            return;
        }

        if (interactionEvent.PrimaryObject != stringBehaviour.StringEdge)
        {
            return;
        }

        ConfirmCurrentCheckpoint();
    }

    private void ConfirmCurrentCheckpoint()
    {
        StringCheckpoint checkpoint = CurrentCheckpoint;

        if (checkpoint == null)
        {
            Debug.Log("string route is already complete");
            return;
        }

        stringBehaviour.PlaceAtCheckpoint(checkpoint.PlacementPoint);

        currentStep++;

        Debug.Log($"string checkpoint completed: {checkpoint.name}");

        StartCoroutine(PrepareNextSliderTarget());
    }

    private IEnumerator PrepareNextSliderTarget()
    {
        yield return null;

        StringCheckpoint nextCheckpoint = CurrentCheckpoint;

        if (nextCheckpoint == null)
        {
            Debug.Log("all string checkpoints completed");
            yield break;
        }

        if (stringSliderTarget == null)
        {
            Debug.LogWarning("StringRouteController has no SliderTarget", this);

            yield break;
        }

        if (nextCheckpoint.CheckpointSocket == null)
        {
            Debug.LogWarning($"checkpoint {nextCheckpoint.name} has no socket assigned.", nextCheckpoint);

            yield break;
        }

        stringSliderTarget.SetReferenceTarget(nextCheckpoint.PlacementPoint);

        stringSliderTarget.SetCheckpointSocket(nextCheckpoint.CheckpointSocket);

        Debug.Log($"next string slider target prepared: " + $"{nextCheckpoint.name}");
    }
    public void ResetRoute()
    {
        currentStep = 0;
        stringBehaviour.ClearCheckpointTrail();

        if (stringSliderTarget == null ||
        checkpoints == null ||
        checkpoints.Length == 0)
        {
            return;
        }

        StringCheckpoint firstCheckpoint = checkpoints[0];

        stringSliderTarget.SetReferenceTarget(firstCheckpoint.PlacementPoint);

        stringSliderTarget.SetCheckpointSocket(firstCheckpoint.CheckpointSocket);
    }

}
