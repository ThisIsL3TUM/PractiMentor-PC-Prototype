using UnityEngine;

public class StringRouteController : MonoBehaviour
{

    [Header("References")]
    [SerializeField] private StringBehaviour stringBehaviour;
    [SerializeField] private HandController handController;

    [Header("Required Order")]
    [SerializeField] private StringCheckpoint[] checkpoints;

    private int currentStep;

    private bool routeInProgress;
    private bool sliderActionActive;

    public bool IsRouteInProgress => routeInProgress;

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
    }

    public void ResetRoute()
    {
        currentStep = 0;
        stringBehaviour.ClearCheckpointTrail();
    }

}
