using System;
using UnityEngine;

public interface IInteractionSequence
{
    string CurrentStepId { get; }

    bool IsComplete { get; }

    bool CanStartInteraction(GameObject primaryObject, GameObject secondaryObject);

    bool CanStartSingleObjectInteraction(GameObject primaryObject);

    void HandleInteraction(InteractionCompletedEvent interactionEvent);

    event Action<string> StepChanged;
    event Action SequenceCompleted;
}
