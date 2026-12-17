using System;
using UnityEngine;

public sealed class IndustrialEmbroideryMachineSetUpSequence : IInteractionSequence
{
    public enum Step
    {
        PutInTopKnob,
        PutInBottomKnob,
        PutInPart3,
        PutInPart4,
        PutInPart5,
        PutInPart6,
        PutInPart7,
        PutInNeedle,
        Complete
    }

    private Step currentStep;

    public string CurrentStepId => currentStep.ToString();
    public bool IsComplete => currentStep == Step.Complete;

    public event Action<string> StepChanged;
    public event Action SequenceCompleted;

    public IndustrialEmbroideryMachineSetUpSequence(Step startingStep = Step.PutInTopKnob)
    {
        currentStep = startingStep;
    }

    public bool CanStartInteraction(GameObject primaryObject, GameObject secondaryObject)
    {
        return false;
    }

    public bool CanStartSingleObjectInteraction(GameObject primaryObject)
    {
        if (primaryObject == null || IsComplete)
            return false;

        IndustrialEmbroideryMachineTool thread = primaryObject.GetComponentInParent<IndustrialEmbroideryMachineTool>();

        if (thread == null || thread.PartType != EmbroideryMachinePartType.StringEdge)
        {
            return false;
        }

        SliderTarget sliderTarget = GetSliderTarget(primaryObject);

        if (sliderTarget == null || sliderTarget.CheckpointSocket == null)
        {
            return false;
        }

        return IsExpectedCheckpoint(sliderTarget.CheckpointSocket);
    }
    public void HandleInteraction(InteractionCompletedEvent interactionEvent)
    {
        if (interactionEvent.Type != InteractionType.SliderCompleted)
        {
            return;
        }

        HandleStringSliderCompleted(interactionEvent.PrimaryObject);
    }

    private void HandleStringSliderCompleted(GameObject primaryObject)
    {
        if (primaryObject == null)
            return;

        IndustrialEmbroideryMachineTool thread =primaryObject.GetComponentInParent<IndustrialEmbroideryMachineTool>();

        if (thread == null || thread.PartType != EmbroideryMachinePartType.StringEdge)
        {
            return;
        }

        SliderTarget sliderTarget = GetSliderTarget(primaryObject);

        if (sliderTarget == null || sliderTarget.CheckpointSocket == null)
        {
            return;
        }

        if (!IsExpectedCheckpoint(sliderTarget.CheckpointSocket))
        {
            Debug.Log("String reached the wrong embroidery checkpoint.");

            return;
        }

        AdvanceStep();
    }

    private bool IsExpectedCheckpoint(Socket socket)
    {
        if (socket == null)
            return false;

        string expectedSocketId =
        currentStep switch
        {
            Step.PutInTopKnob => "TopKnob1",

            Step.PutInBottomKnob => "BottomKnob1",

            Step.PutInPart3 => "Part3_1",

            Step.PutInPart4 => "Part4_1",
            
            Step.PutInPart5 => "Part5_1",

            Step.PutInPart6 => "Part6_1",

            Step.PutInPart7 => "Part7_1",

            Step.PutInNeedle => "Needle_1",

            _ => null
        };

        return socket.SocketId == expectedSocketId;
    }

    private SliderTarget GetSliderTarget(GameObject objectToCheck)
    {
        SliderTarget target = objectToCheck.GetComponent<SliderTarget>();

        if (target == null)
        {
            target = objectToCheck.GetComponentInChildren<SliderTarget>();
        }

        if (target == null)
        {
            target = objectToCheck.GetComponentInParent<SliderTarget>();
        }

        return target;
    }

    private void AdvanceStep()
    {
        switch (currentStep)
        {
            case Step.PutInTopKnob:
                SetStep(Step.PutInBottomKnob);
                break;

            case Step.PutInBottomKnob:
                SetStep(Step.PutInPart3);
                break;

            case Step.PutInPart3:
                SetStep(Step.PutInPart4);
                break;

            case Step.PutInPart4:
                SetStep(Step.PutInPart5);
                break;

            case Step.PutInPart5:
                SetStep(Step.PutInPart6);
                break;

            case Step.PutInPart6:
                SetStep(Step.PutInPart7);
                break;

            case Step.PutInPart7:
                SetStep(Step.PutInNeedle);
                break;

            case Step.PutInNeedle:
                SetStep(Step.Complete);
                SequenceCompleted?.Invoke();
                break;
        }
    }

    private void SetStep(Step nextStep)
    {
        currentStep = nextStep;

        StepChanged?.Invoke(currentStep.ToString());

        Debug.Log($"embroidery machine set-up sequence advanced to: {currentStep}");
    }

}
