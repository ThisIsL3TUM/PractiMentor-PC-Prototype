using System;
using System.Collections;
using UnityEngine;
using static InteractionSequenceController;

public sealed class CoffeeSequence : IInteractionSequence
{
    private readonly MonoBehaviour coroutineHost;

    private InteractionSequenceController.Step currentStep;
    public InteractionSequenceController.Step CurrentStep => currentStep;

    public bool IsInteractionLocked {  get; private set; }

    public event Action<InteractionSequenceController.Step> CoffeeStepChanged;

    public event Action<string> StepChanged;
    public event Action SequenceCompleted;

    public event Action BrewStarted;
    public event Action<float> BrewProgressChanged;
    public event Action BrewCompleted;

    public string CurrentStepId => currentStep.ToString();

    public bool IsComplete => currentStep == InteractionSequenceController.Step.Complete;

    public CoffeeSequence(MonoBehaviour coroutineHost, InteractionSequenceController.Step startingStep)
    {
        this.coroutineHost = coroutineHost;
        currentStep = startingStep;
    }

    public bool CanStartInteraction(GameObject primaryObject, GameObject secondaryObject)
    {
        if (currentStep == InteractionSequenceController.Step.Complete)
            return false;

        if (primaryObject == null || secondaryObject == null)
            return false;

        CoffeeTool primaryTool = primaryObject.GetComponentInParent<CoffeeTool>();

        CoffeeTool secondaryTool = secondaryObject.GetComponentInParent<CoffeeTool>();

        if (primaryTool == null || secondaryTool == null)
            return false;

        return IsValidForCurrentStep(primaryTool.ToolType, secondaryTool.ToolType);
    }

    public bool CanStartSingleObjectInteraction(GameObject primaryObject)
    {
        return false;
    }

    public void HandleInteraction(InteractionCompletedEvent interactionEvent)
    {
        switch (interactionEvent.Type)
        {
            case InteractionType.SliderCompleted:
                HandleSliderCompleted(interactionEvent);
                break;

            case InteractionType.ObjectPlaced:
                HandleObjectPlaced(interactionEvent);
                break;

            case InteractionType.SocketRotationCompleted:
                HandleSocketRotationCompleted(interactionEvent);
                break;

            case InteractionType.ClickablePressed:
                HandleClickablePressed(interactionEvent);
                break;
        }
    }

    private void HandleSliderCompleted(InteractionCompletedEvent interactionEvent)
    {
        if (interactionEvent.PrimaryObject == null)

            return;

        if (currentStep == InteractionSequenceController.Step.DrinkCoffee)
        {
            CoffeeTool mug = interactionEvent.PrimaryObject.GetComponentInParent<CoffeeTool>();

            if (mug != null && mug.ToolType == CoffeeToolType.Mug)
            {
                AdvanceStep();
            }
            return;
        }

        if (interactionEvent.SecondaryObject == null)

            return;

        CoffeeTool primaryTool = interactionEvent.PrimaryObject.GetComponentInParent<CoffeeTool>();

        CoffeeTool secondaryTool = interactionEvent.SecondaryObject.GetComponentInParent<CoffeeTool>();

        if (primaryTool == null || secondaryTool == null)
            return;

        if (!IsValidForCurrentStep(primaryTool.ToolType, secondaryTool.ToolType))
        {
            Debug.Log("Slider interaction was not valid for the current step.");
            return;
        }

        AdvanceStep();
    }

    private void HandleObjectPlaced(InteractionCompletedEvent interactionEvent)
    {
        if (interactionEvent.PrimaryObject == null || interactionEvent.SecondaryObject == null)
        {
            return;
        }

        CoffeeTool tool = interactionEvent.PrimaryObject.GetComponentInParent<CoffeeTool>();

        Socket socket = interactionEvent.SecondaryObject.GetComponentInParent<Socket>();

        if (tool == null || socket == null)
            return;

        if (currentStep == InteractionSequenceController.Step.SetPortafilter)
        {
            if (tool.ToolType != CoffeeToolType.Portafilter)
                return;

            Debug.Log("Portafilter placed. Waiting for rotation.");
            return;
        }

        if (currentStep == InteractionSequenceController.Step.SetMug)
        {
            if (tool.ToolType != CoffeeToolType.Mug)
                return;

            Debug.Log("Mug placed. Starting brew step.");
            AdvanceStep();
        }
    }

    private void HandleSocketRotationCompleted(InteractionCompletedEvent interactionEvent)
    {
        if (currentStep != InteractionSequenceController.Step.SetPortafilter)
            return;

        if (interactionEvent.PrimaryObject == null || interactionEvent.SecondaryObject == null)
        {
            return;
        }

        CoffeeTool tool = interactionEvent.PrimaryObject.GetComponentInParent<CoffeeTool>();

        Socket socket = interactionEvent.SecondaryObject.GetComponentInParent<Socket>();

        if (tool == null || socket == null)
            return;

        if (tool.ToolType != CoffeeToolType.Portafilter)
        {
            Debug.Log("Socket rotation completed by the wrong tool.");

            return;
        }

        Debug.Log("Portafilter rotation completed.");

        AdvanceStep();
    }

    private void HandleClickablePressed(InteractionCompletedEvent interactionEvent)
    {
        if (currentStep != InteractionSequenceController.Step.BrewCoffee)
            return;

        if (IsInteractionLocked)
            return;
        Clickable clickable = interactionEvent.PrimaryObject.GetComponentInParent<Clickable>();

        if (clickable == null)
            return;

        if (!clickable.IsActivatingWaiting)
            return;

        if (coroutineHost == null)
        {
            Debug.LogError("CoffeeSequence has no coroutine host.");

            return;
        }

        coroutineHost.StartCoroutine(BrewCoffee(clickable.WaitingTime));

    }

    private bool IsValidForCurrentStep(CoffeeToolType first, CoffeeToolType second)
    {
        return currentStep switch
        {
            InteractionSequenceController.Step.FillPortafilter => IsCorrectPair(first, second, CoffeeToolType.CoffeeBag, CoffeeToolType.Portafilter),
            InteractionSequenceController.Step.TampCoffee => IsCorrectPair(first, second, CoffeeToolType.CoffeeTamper, CoffeeToolType.Portafilter),
            InteractionSequenceController.Step.Complete => false,
            _ => false
        };
    }

    private bool IsCorrectPair(CoffeeToolType first, CoffeeToolType second, CoffeeToolType requiredA, CoffeeToolType requiredB)
    {
        return (first == requiredA && second == requiredB) || (first == requiredB && second == requiredA);
    }

    private void AdvanceStep()
    {
        switch (currentStep)
        {
            case InteractionSequenceController.Step.FillPortafilter:
                SetStep(InteractionSequenceController.Step.TampCoffee);
                break;
            case InteractionSequenceController.Step.TampCoffee:
                SetStep(InteractionSequenceController.Step.SetPortafilter);
                break;
            case InteractionSequenceController.Step.SetPortafilter:
                SetStep(InteractionSequenceController.Step.SetMug);
                break;
            case InteractionSequenceController.Step.SetMug:
                SetStep(InteractionSequenceController.Step.BrewCoffee);
                break;
            case InteractionSequenceController.Step.BrewCoffee:
                SetStep(InteractionSequenceController.Step.DrinkCoffee);
                break;
            case InteractionSequenceController.Step.DrinkCoffee:
                SetStep(InteractionSequenceController.Step.Complete);
                SequenceCompleted?.Invoke();
                break;
        }
    }

    private void SetStep(InteractionSequenceController.Step nextStep)
    {
        currentStep = nextStep;
        CoffeeStepChanged?.Invoke(currentStep);
        StepChanged?.Invoke(currentStep.ToString());

        Debug.Log($"Sequence advanced to: {currentStep}");
    }

    private IEnumerator BrewCoffee(float duration)
    {
        IsInteractionLocked = true;

        duration = Mathf.Max(0.01f, duration);
        float elapsed = 0f;

        BrewStarted?.Invoke();
        BrewProgressChanged?.Invoke(0f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / duration);
            BrewProgressChanged?.Invoke(progress);

            yield return null;
        }

        BrewProgressChanged?.Invoke(1f);
        BrewCompleted?.Invoke();

        IsInteractionLocked = false;

        AdvanceStep();
    }
}
