using System;
using UnityEngine;

[Serializable]
public class SliderActionDefinition
{
    public string actionName;

    public Transform referenceTransform;

    public SliderTarget.ReferenceChannels referenceChannels = SliderTarget.ReferenceChannels.Position | SliderTarget.ReferenceChannels.Rotation;

    public SliderTarget.CompletionBehavior completionBehavior = SliderTarget.CompletionBehavior.LeaveAtSliderPosition;
}
