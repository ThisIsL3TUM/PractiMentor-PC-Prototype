using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class InteractionSequenceController : MonoBehaviour
{
    public enum SequenceType
    {
        Sandbox, //mainly for development
        CoffeeBrewing,
        IndustrialEmbroideryMachineSetUp
    }

    public enum Step
    {
        FillPortafilter,
        TampCoffee,
        SetPortafilter,
        SetMug,
        BrewCoffee,
        DrinkCoffee,
        Complete
    }

    [Header("Sequence")]
    [SerializeField] private SequenceType sequenceType = SequenceType.CoffeeBrewing;
    [SerializeField] private Step currentStep = Step.FillPortafilter;

    [Header("Interaction Source")]
    [SerializeField] private HandController handController;

    public Step CurrentStep => currentStep;
    public SequenceType ActiveSequenceType => sequenceType;

    public bool IsInteractionLocked { get; private set; }
    public event Action<Step> StepChanged;
    public event Action SequenceCompleted;

    public event Action BrewStarted;
    public event Action<float> BrewProgressChanged;
    public event Action BrewCompleted;

    private CoffeeSequence coffeeSequence;

    private void OnEnable()
    {
        SubscribeToHandController();
    }

    private void Awake()
    {
        if (sequenceType != SequenceType.CoffeeBrewing)
            return;

        coffeeSequence = new CoffeeSequence(this, currentStep);

        coffeeSequence.StepChanged += OnCoffeeStepChanged;
        coffeeSequence.SequenceCompleted += OnCoffeeSequenceCompleted;

        coffeeSequence.BrewStarted += () => BrewStarted?.Invoke();

        coffeeSequence.BrewProgressChanged += progress => BrewProgressChanged?.Invoke(progress);

        coffeeSequence.BrewCompleted += () => BrewCompleted?.Invoke();
    }

    private void Start()
    {
        SubscribeToHandController();
    }

    private void OnDisable()
    {
        if (handController != null)
            handController.InteractionCompleted -= OnInteractionCompleted;
    }

    private void SubscribeToHandController()
    {
        if (handController == null)
        {
            Debug.LogError(
                "InteractionSequenceController has no HandController reference.",
                this);
            return;
        }

        handController.InteractionCompleted -= OnInteractionCompleted;

        handController.InteractionCompleted += OnInteractionCompleted;

        Debug.Log(
            $"InteractionSequenceController subscribed to {handController.name}.",
            this);
    }

    private void OnInteractionCompleted(InteractionCompletedEvent interactionEvent)
    {
        switch (sequenceType)
        {
            case SequenceType.CoffeeBrewing:
                coffeeSequence?.HandleInteraction(interactionEvent); 
                break;

            case SequenceType.IndustrialEmbroideryMachineSetUp:
                HandleEmbroideryInteraction(interactionEvent);
                break;

            case SequenceType.Sandbox:
                break;
        }
    }

    private void OnCoffeeStepChanged(Step nextStep)
    {
        currentStep = nextStep;
        StepChanged?.Invoke(nextStep);
    }

    private void OnCoffeeSequenceCompleted()
    {
        SequenceCompleted?.Invoke();
    }

    private void HandleEmbroideryInteraction(InteractionCompletedEvent interactionEvent) //to implement after coffee sequence separation
    {
        switch (interactionEvent.Type)
        {
            case InteractionType.SliderCompleted:
                //HandleSliderCompleted(interactionEvent);
                break;

            case InteractionType.ObjectPlaced:
               // HandleObjectPlaced(interactionEvent);
                break;

            case InteractionType.SocketRotationCompleted:
               // HandleSocketRotationCompleted(interactionEvent);
                break;

            case InteractionType.ClickablePressed:
               // HandleClickablePressed(interactionEvent);
                break;
        }
    }

    public bool CanStartInteraction(GameObject primaryObject, GameObject secondaryObject)
    {
        if (sequenceType == SequenceType.CoffeeBrewing)
        {
            return coffeeSequence != null && coffeeSequence.CanStartInteraction(primaryObject, secondaryObject);
        }

        return false;
    }

    private void OnDestroy()
    {
        if (coffeeSequence == null)
            return;

        coffeeSequence.StepChanged -= OnCoffeeStepChanged;
        coffeeSequence.SequenceCompleted -= OnCoffeeSequenceCompleted;
    }
}
