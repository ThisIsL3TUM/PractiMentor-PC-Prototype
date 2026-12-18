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

    public bool IsInteractionLocked => coffeeSequence != null && coffeeSequence.IsInteractionLocked;
    public event Action<Step> StepChanged;
    public event Action SequenceCompleted;

    public event Action BrewStarted;
    public event Action<float> BrewProgressChanged;
    public event Action BrewCompleted;

    //sequence type
    private CoffeeSequence coffeeSequence;
    private IndustrialEmbroideryMachineSetUpSequence embroideryMachineSetUpSequence;

    private IInteractionSequence activeSequence;

    public string CurrentStepId => activeSequence != null ? activeSequence.CurrentStepId : string.Empty;
    private void OnEnable()
    {
        SubscribeToHandController();
    }

    private void Awake()
    {
        switch (sequenceType)
        {
            case SequenceType.CoffeeBrewing: 
                
                coffeeSequence = new CoffeeSequence(this, currentStep);

                activeSequence = coffeeSequence;

                coffeeSequence.CoffeeStepChanged += OnCoffeeStepChanged;

                coffeeSequence.BrewStarted += () => BrewStarted?.Invoke();

                coffeeSequence.BrewProgressChanged += progress => BrewProgressChanged?.Invoke(progress);

                coffeeSequence.BrewCompleted += () => BrewCompleted?.Invoke();

                break;

            case SequenceType.IndustrialEmbroideryMachineSetUp:

                embroideryMachineSetUpSequence = new IndustrialEmbroideryMachineSetUpSequence();

                activeSequence = embroideryMachineSetUpSequence;

                break;

            case SequenceType.Sandbox:

                activeSequence = null;
                break;
        }

        if (activeSequence != null)
        {
            activeSequence.StepChanged += OnSequenceStepChanged;

            activeSequence.SequenceCompleted += OnSequenceCompleted;
        }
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
        activeSequence?.HandleInteraction(interactionEvent);
    }

    private void OnCoffeeStepChanged(Step nextStep)
    {
        currentStep = nextStep;
        StepChanged?.Invoke(nextStep);
    }

    private void OnSequenceStepChanged(string stepId)
    {
        Debug.Log($"Active sequence advanced to: {stepId}", this);
    }

    private void OnSequenceCompleted()
    {
        SequenceCompleted?.Invoke();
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

    public bool CanStartSingleObjectInteraction(GameObject primaryObject)
    {
        return activeSequence != null && activeSequence.CanStartSingleObjectInteraction(primaryObject);
    }

    private void OnDestroy()
    {
        if (activeSequence != null)
        {
            activeSequence.StepChanged -= OnSequenceStepChanged;

            activeSequence.SequenceCompleted -= OnSequenceCompleted;
        }

        if (coffeeSequence != null)
        {
            coffeeSequence.CoffeeStepChanged -= OnCoffeeStepChanged;
        }
    }
}
