using UnityEngine;

public class SliderActionSequence : MonoBehaviour
{
    [SerializeField] private SliderTarget runtimeTarget;
    [SerializeField] private SliderActionDefinition[] actions;
    [SerializeField, Min(0f)] private float delayBetweenActions = 0.3f;
    [SerializeField] private string activationStepId;

    private int currentIndex;

    public SliderTarget RuntimeTarget => runtimeTarget;

    public SliderActionDefinition CurrentAction => actions != null && currentIndex >= 0 && currentIndex < actions.Length
            ? actions[currentIndex]
            : null;

    public bool HasNext => actions != null && currentIndex + 1 < actions.Length;

    public bool IsValid => runtimeTarget != null && actions != null && actions.Length > 0 && CurrentAction != null;

    public float DelayBetweenActions => delayBetweenActions;

    public string CurrentActionName => CurrentAction != null ? CurrentAction.actionName : string.Empty;

    public bool IsActiveFor(string stepId)
    {
        return string.IsNullOrEmpty(activationStepId) || activationStepId == stepId;
    }

    public void Begin()
    {
        currentIndex = 0;
        ApplyCurrentAction();
    }

    public bool Advance()
    {
        if (!HasNext)
            return false;

        currentIndex++;
        ApplyCurrentAction();
        return true;
    }

    public void ApplyCurrentAction()
    {
        if (runtimeTarget == null || CurrentAction == null)
            return;

        runtimeTarget.ConfigureReferenceTarget(CurrentAction.referenceTransform, CurrentAction.referenceChannels, CurrentAction.completionBehavior);
    }

    public void ResetSequence()
    {
        currentIndex = 0;
    }

}
