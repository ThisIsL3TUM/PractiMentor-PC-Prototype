using DG.Tweening;
using UnityEngine;
using System.Collections;

public class SliderInteractionHandler : MonoBehaviour
{
    [SerializeField] private SliderInteractionController sliderController;
    [SerializeField, Min(0f)] private float delayBetweenSliderActions = 0.5f;

    [SerializeField] private Player playerController;
    [SerializeField] private HandController handController;
    [SerializeField] private InteractionSequenceController sequenceController;
    [SerializeField] private GameObject drinkMug;

    [SerializeField] private SocketInteractionHandler socketHandler;

    private bool sliderCompleted;
    private bool movingToSliderHands;
    private bool restoringSliderTarget;
    private bool sliderReady;

    private Coroutine timedSliderRoutine;
    private bool holdingTimedSliderTarget;

    private int completedSliderActions;
    private Grabbable activeSliderGrabbable;
    private bool restoringBetweenSliderActions;
    private bool completingSliderAction;

    private SliderActionSequence activeSliderSequence;
    private SliderTarget activeSliderTarget;

    private Transform rightReturnTransform;
    private Transform leftReturnTransform;

    private Vector3 rightReturnPosition;
    private Vector3 leftReturnPosition;

    private Camera playerCamera;

    private void Awake()
    {
        playerCamera = Camera.main;
    }

    public void Tick()
    {
        if (socketHandler != null &&
        socketHandler.IsHandlingRotation)
        {
            return;
        }

        UpdateInteractionSlider();
    }

    private void UpdateInteractionSlider()
    {
        if (handController != null && handController.IsPickupAnimating)
        {
            return;
        }

        if (restoringBetweenSliderActions)
        {
            return;
        }

        SliderTarget rightSliderTarget = GetInteractionTarget(handController.HeldRight);

        bool isDrinkStep = sequenceController != null && sequenceController.CurrentStep == InteractionSequenceController.Step.DrinkCoffee;

        bool hasValidDrinkMug = handController.HeldRight != null && handController.HeldRight.GetComponentInParent<CoffeeTool>()?.ToolType == CoffeeToolType.Mug && GetSliderTarget(handController.HeldRight) != null;

        bool rightHeld = handController.HeldRight != null;

        bool leftHeld = handController.HeldLeft != null;

        bool rightCanInteract = rightHeld && CanInteract(handController.HeldRight);

        bool leftCanInteract = leftHeld && CanInteract(handController.HeldLeft);

        bool validSequencePair = sequenceController != null && rightHeld && leftHeld && sequenceController.CanStartInteraction(handController.HeldRight, handController.HeldLeft);


        bool validSingleObjectSequence = sequenceController != null && rightHeld && rightSliderTarget != null && rightCanInteract && sequenceController.CanStartSingleObjectInteraction(handController.HeldRight);

        bool canUseSlider = isDrinkStep ? hasValidDrinkMug && rightCanInteract
            : validSingleObjectSequence ||
          (
              validSequencePair && rightSliderTarget != null && rightCanInteract && leftCanInteract
          );

        if (!canUseSlider)
        {
            handController?.SetHeldObjectUpdateSuppressed(false);

            sliderCompleted = false;
            sliderReady = false;

            if (sliderController != null)
            {
                sliderController.TargetTransformReached -= OnSliderTargetReached;
                sliderController.ClearTarget();
                sliderController.SetVisible(false);
            }

            if (playerController != null)
                playerController.SetPlayerState(Player.PlayerMode.Navigate);

            return;
        }

        bool enteringSliderMode = !sliderCompleted && !movingToSliderHands && playerController != null && playerController.CurrentMode != Player.PlayerMode.SliderInteraction;

        if (enteringSliderMode)
        {
            activeSliderSequence = GetUsableSliderSequence(handController.HeldRight);

            if (activeSliderSequence != null)
            {
                activeSliderSequence.Begin();
                activeSliderTarget = activeSliderSequence.RuntimeTarget;
            }
            else
            {
                activeSliderTarget = GetSliderTarget(handController.HeldRight);
            }

            activeSliderGrabbable = GetGrabbableForSliderTarget(activeSliderTarget);

            completedSliderActions = 0;
            sliderCompleted = false;
            sliderReady = false;

            playerController.SetPlayerState(Player.PlayerMode.SliderInteraction);

            MoveHeldObjectsToSliderHands(activeSliderTarget);
        }

        bool showSlider = !sliderCompleted && sliderReady && !movingToSliderHands;

        if (sliderController != null)
            sliderController.SetVisible(showSlider);

        if (!showSlider || sliderController == null)
            return;

        sliderController.TargetTransformReached -= OnSliderTargetReached;
        sliderController.TargetTransformReached += OnSliderTargetReached;

        sliderController.SetTarget(activeSliderTarget);

        if (activeSliderTarget.Representation == SliderTarget.SliderRepresentation._3D)
            sliderController.FollowWorldTarget(activeSliderTarget.SliderAnchor);

        sliderController.FollowObjectOnScreen(handController.SliderHoldRight, playerCamera, new Vector2(120f, 0f));

    }
    private void OnSliderTargetReached()
    {
        if (completingSliderAction)
            return;

        completingSliderAction = true;

        Grabbable grabbable = activeSliderGrabbable;

        if (grabbable != null && grabbable.IsInteractionTimed)
        {
            completingSliderAction = true;
            holdingTimedSliderTarget = true;
            timedSliderRoutine = StartCoroutine(HoldSliderTarget(grabbable.TimeAmount));
            return;
        }

        Debug.Log("1. Slider target reached");

        CompleteSliderAction();
    }
    private void CompleteSliderAction()
    {
        Debug.Log("2. Completing slider action");

        if (activeSliderSequence != null && activeSliderSequence.HasNext)
        {
            StartCoroutine(PrepareNextPlannedAction());
            return;
        }

        Grabbable grabbable = activeSliderGrabbable;

        if (grabbable == null)
        {
            Debug.LogError("Slider completed, but activeSliderGrabbable is null.", this);
            FinishSliderInteraction();
            return;
        }

        completedSliderActions++;

        bool needsAnotherAction = grabbable.HasInteractableMoreAction && completedSliderActions < grabbable.ActionCount;

        Debug.Log($"Needs another action: {needsAnotherAction}");

        if (needsAnotherAction)
        {
            StartCoroutine(WaitForPointerReleaseThenRestore());
        }
        else
        {
            handController.ReportInteractionCompleted(new InteractionCompletedEvent(InteractionType.SliderCompleted, handController.HeldRight, handController.HeldLeft));
            FinishSliderInteraction();
        }
    }
    private IEnumerator WaitForPointerReleaseThenRestore()
    {
        Debug.Log("Waiting for 3D slider pointer release.");

        while (sliderController != null && sliderController.IsPointerHeld)
            yield return null;

        Debug.Log("Pointer released; restoring slider.");

        float delay = activeSliderGrabbable != null
        ? activeSliderGrabbable.DelayBetweenSliderAction
        : 0f;

        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        RestoreAndPrepareNextAction();
    }
    private void RestoreAndPrepareNextAction()
    {
        if (sliderController == null)
        {
            FinishSliderInteraction();
            return;
        }

        restoringBetweenSliderActions = true;
        sliderReady = false;

        Tween restoreTween = sliderController.RestoreStartingTransform();

        Debug.Log($"Restore tween created: {restoreTween != null}");

        sliderController.ClearTarget();
        sliderController.ResetTimedProgress();
        sliderController.SetVisible(false);

        if (restoreTween != null)
        {
            restoreTween.OnComplete(() =>
            {
                Debug.Log("Restore tween completed");

                restoringBetweenSliderActions = false;
                PrepareNextSliderAction();
            });
        }
        else
        {
            restoringBetweenSliderActions = false;
            PrepareNextSliderAction();
        }
    }
    private void PrepareNextSliderAction()
    {

        if (handController.HeldRight == null)
        {
            FinishSliderInteraction();
            return;
        }

        SliderTarget target = GetSliderTarget(handController.HeldRight);

        if (target == null)
        {
            FinishSliderInteraction();
            return;
        }

        restoringBetweenSliderActions = false;
        sliderCompleted = false;
        sliderReady = true;
        completingSliderAction = false;

        sliderController.SetAutomaticResetEnabled(false);
        sliderController.RearmTarget(target);

        if (target.Representation == SliderTarget.SliderRepresentation._3D)
        {
            sliderController.FollowWorldTarget(target.SliderAnchor);
        }
        else
        {
            sliderController.FollowObjectOnScreen(target.transform, playerCamera, new Vector2(120f, 0f));
        }

        sliderController.SetVisible(true);
    }
    private void FinishSliderInteraction()
    {
        completingSliderAction = false;
        sliderCompleted = true;

        if (sliderController != null)
            sliderController.SetAutomaticResetEnabled(true);

        SliderTarget currentTarget = activeSliderTarget != null ? activeSliderTarget : GetSliderTarget(handController.HeldRight);

        bool isPositionSlider = currentTarget != null && currentTarget.Property == SliderTarget.TransformProperty.Position;

        if (!isPositionSlider && sliderController != null)
        {
            sliderController.RestoreStartingTransform();
        }

        bool leaveAtSliderPosition = ShouldLeaveAtSliderPosition();

        if (leaveAtSliderPosition)
        {
            handController.DetachHeldObject(HandController.Hand.Right);
            handController.DetachHeldObject(HandController.Hand.Left);

            handController.SetHeldObjectUpdateSuppressed(false);

            sliderController?.ClearTarget();
            sliderController?.ResetTimedProgress();
            sliderController?.SetVisible(false);

            playerController?.SetPlayerState(Player.PlayerMode.Navigate);

            restoringSliderTarget = false;
            return;
        }

        sliderController?.ClearTarget();
        sliderController?.ResetTimedProgress();
        sliderController?.SetVisible(false);

        MoveHeldObjectsBackToNormalHands();

        activeSliderSequence = null;
        activeSliderTarget = null;
        activeSliderGrabbable = null;
    }
    private void MoveHeldObjectsToSliderHands(SliderTarget sliderTarget)
    {
        handController.SetHeldObjectUpdateSuppressed(true);

        rightReturnTransform = GetManipulatedTransform(HandController.Hand.Right);

        leftReturnTransform = GetManipulatedTransform(HandController.Hand.Left);

        if (rightReturnTransform != null && handController.NormalHoldRight != null)
            rightReturnPosition = rightReturnTransform.position;

        if (leftReturnTransform != null && handController.NormalHoldLeft != null)
            leftReturnPosition = leftReturnTransform.position;

        Debug.Log($"Saved return positions: " + $"right={rightReturnPosition}, " + $"left={leftReturnPosition}");

        movingToSliderHands = true;
        sliderReady = false;

        DG.Tweening.Sequence sequence = DG.Tweening.DOTween.Sequence();

        Transform rightObject = GetManipulatedTransform(HandController.Hand.Right);
        Transform leftObject = GetManipulatedTransform(HandController.Hand.Left);

        rightObject?.DOKill();
        leftObject?.DOKill();

        if (rightObject != null && handController.SliderHoldRight != null)
        {
            sequence.Join(MoveManipulatedObjectTo(HandController.Hand.Right, handController.SliderHoldRight));
        }

        if (leftObject != null && handController.SliderHoldLeft != null)
        {
            sequence.Join(MoveManipulatedObjectTo(HandController.Hand.Left, handController.SliderHoldLeft));
        }

        Debug.Log(
    $"Slider-hand transfer: " +
    $"right={rightObject?.name}, " +
    $"left={leftObject?.name}, " +
    $"duration={sequence.Duration()}"
);

        sequence.OnComplete(() =>
        {
            movingToSliderHands = false;

            if (sliderController != null && sliderTarget != null)
                sliderController.SetTarget(sliderTarget);

            sliderReady = true;
            Debug.Log(
    $"Slider-hand transfer completed: " +
    $"right={rightObject?.position}, " +
    $"left={leftObject?.position}"
);
        });
    }
    private void MoveHeldObjectsBackToNormalHands()
    {
        Debug.Log($"Right return transform: {rightReturnTransform}, " + $"Left return transform: {leftReturnTransform}");

        handController.MoveTransformsToNormalHands(rightReturnTransform, rightReturnPosition, leftReturnTransform, leftReturnPosition, 0.5f, () =>
        {
            Debug.Log("Return hand tween completed");
            restoringSliderTarget = false;
            playerController?.SetPlayerState(Player.PlayerMode.Navigate);
        });
    }
    private IEnumerator HoldSliderTarget(float duration)
    {
        float elapsed = 0f;

        while (true)
        {
            // if (!IsSliderKnobStillHeld() || sliderController == null)
            // {
            // sliderController?.ResetTimedProgress();
            // FinishSliderInteraction();
            // yield break;
            // }

            if (!sliderController.IsPointerHeld || !sliderController.IsTargetReached)
            {
                elapsed = 0f;
                sliderController.ResetTimedProgress();

                yield return null;
                continue;
            }

            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / duration);
            sliderController.SetTimedProgress(progress);

            if (elapsed >= duration)
            {
               // if (socketRotationMode)
                   // CompleteSocketRotation();
              //  else
                    CompleteSliderAction();

                yield break;
            }

            yield return null;
        }
    }
    private Grabbable GetGrabbableForSliderTarget(SliderTarget sliderTarget)
    {
        if (sliderTarget == null)
            return null;

        Grabbable grabbable = sliderTarget.GetComponentInParent<Grabbable>();

        if (grabbable != null)
            return grabbable;

        return handController.HeldRight?.GetComponentInParent<Grabbable>();
    }
    private SliderTarget GetSliderTarget(GameObject obj)
    {
        if (obj == null)
            return null;

        SliderTarget target = obj.GetComponent<SliderTarget>();

        if (target == null)
            target = obj.GetComponentInChildren<SliderTarget>();

        if (target == null)
            target = obj.GetComponentInParent<SliderTarget>();

        return target;
    }
    private bool CanInteract(GameObject obj)
    {
        Grabbable grabbable = obj.GetComponentInParent<Grabbable>();
        return grabbable != null && grabbable.HasInteractableAction;
    }
    private Tween MoveManipulatedObjectTo(HandController.Hand hand, Transform anchor)
    {
        GameObject heldObject = handController.GetHeldObject(hand);
        Transform manipulatedObject = GetManipulatedTransform(hand);

        if (heldObject == null || manipulatedObject == null || anchor == null)
        {
            return null;
        }

        Vector3 childOffset = manipulatedObject.position - heldObject.transform.position;

        Vector3 targetPosition = anchor.position + childOffset;

        return manipulatedObject.DOMove(targetPosition, 0.5f).SetEase(Ease.InOutCirc);
    }
    private Transform GetManipulatedTransform(HandController.Hand hand)
    {
        GameObject heldObject = handController.GetHeldObject(hand);

        if (heldObject == null)
            return null;

        bool isDrinkMug = hand == HandController.Hand.Right && heldObject == drinkMug && heldObject.GetComponent<CoffeeTool>()?.ToolType == CoffeeToolType.Mug;

        if (isDrinkMug)
            return heldObject.transform;

        if (hand == HandController.Hand.Right)
        {
            SliderTarget sliderTarget = GetSliderTarget(handController.HeldRight);

            if (sliderTarget != null)
                return sliderTarget.transform;
        }

        return heldObject.transform;
    }

    private bool ShouldLeaveAtSliderPosition()
    {
        SliderTarget target = activeSliderTarget != null ? activeSliderTarget : GetSliderTarget(handController.HeldRight);

        return target != null && target.CompletionMode == SliderTarget.CompletionBehavior.LeaveAtSliderPosition;
    }

    private SliderActionSequence GetUsableSliderSequence(GameObject obj)
    {
        if (obj == null) 
            return null;

        SliderActionSequence sequence = obj.GetComponentInParent<SliderActionSequence>();

        if (sequence == null) 
            return null;

        if (sequenceController == null)
            return null;

        if (!sequence.IsActiveFor(sequenceController.CurrentStepId))
            return null;

        return sequence.IsValid ? sequence : null;
    }

    private SliderTarget GetInteractionTarget(GameObject obj)
    {
        SliderActionSequence sequence = GetUsableSliderSequence(obj);

        if (sequence != null)
            return sequence.RuntimeTarget;

        return GetSliderTarget(obj);
    }

    private IEnumerator PrepareNextPlannedAction()
    {
        restoringBetweenSliderActions = true;
        sliderReady = false;

        while (sliderController != null && sliderController.IsPointerHeld)
        {
            yield return null;
        }

        if (activeSliderSequence.DelayBetweenActions > 0f)
        {
            yield return new WaitForSeconds(activeSliderSequence.DelayBetweenActions);
        }

        sliderController.ClearTarget();
        sliderController.ResetTimedProgress();
        sliderController.SetVisible(false);

        activeSliderSequence.Advance();

        activeSliderTarget = activeSliderSequence.RuntimeTarget;

        if (activeSliderTarget == null)
        {
            FinishSliderInteraction();
            yield break;
        }

        sliderController.SetAutomaticResetEnabled(false);
        sliderController.SetTarget(activeSliderTarget);

        if (activeSliderTarget.Representation == SliderTarget.SliderRepresentation._3D)
        {
            sliderController.FollowWorldTarget(activeSliderTarget.SliderAnchor);
        }
        else
        {
            sliderController.FollowObjectOnScreen(activeSliderTarget.transform, playerCamera, new Vector2(120f, 0f));
        }

        restoringBetweenSliderActions = false;
        sliderReady = true;
        completingSliderAction = false;

        sliderController.SetVisible(true);
    }
}
