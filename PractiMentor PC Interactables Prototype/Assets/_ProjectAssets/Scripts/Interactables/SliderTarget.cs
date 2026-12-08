using UnityEngine;
using static SliderTarget;

public class SliderTarget : MonoBehaviour
{
    public enum SliderRepresentation
    {
        _2D,
        _3D
    }
    public enum TransformProperty
    {
        Position, 
        Rotation, 
        Scale
    }

    public enum TargetSource
    {
        NumericValue,
        MatchTransform
    }

    public enum Axis
    {
        X, Y, Z
    }

    public enum CompletionBehavior
    {
        ReturnToHand,
        LeaveAtSliderPosition
    }

    //SLIDER DIMENSION
    [Header("Slider Dimension")]
    [SerializeField] SliderRepresentation representation = SliderRepresentation._2D;

    //MOVEMENT
    [Header("Transform")]
    [SerializeField] private TransformProperty property = TransformProperty.Rotation;
    [SerializeField] private TargetSource targetSource = TargetSource.NumericValue;
    [SerializeField] private Transform referenceTransform;

    [SerializeField] private Axis axis = Axis.X;
    [SerializeField] private bool useLocalSpace = true;
    [SerializeField] private float tolerance = 1f;//for scale, this needs to be a lot smaller (e.g. 0.01)

    [Header("Slider Values")]
    [SerializeField] private float initialValue = 0f;
    [SerializeField] protected float targetValue = 60f;

    //SNAPPING
    [Header("Rotation Snapping")]
    [SerializeField] private bool snappingActive;
    [Range(0, 90)][SerializeField] private float rotationSnapAngle = 15f;

    [Header("Slider Display")]
    [SerializeField] private Transform sliderAnchor;

    [Header("Completion")]
    [SerializeField] private CompletionBehavior completionBehavior = CompletionBehavior.ReturnToHand;

    [Header("Sequence Checkpoint")]
    [SerializeField] private Socket checkpointSocket;

    public SliderRepresentation Representation => representation;
    public TargetSource Source => targetSource;
    public Transform ReferenceTransform => referenceTransform;
    public TransformProperty Property => property;
    public Axis TransformAxis => axis;
    public bool UseLocalSpace => useLocalSpace;
    public float InitialValue => initialValue;
    public float TargetValue => targetValue;
    public bool SnappingActive => snappingActive;
    public float RotationSnapAngle => rotationSnapAngle;
    public float Tolerance => tolerance;
    public Transform SliderAnchor => sliderAnchor != null
        ? sliderAnchor
        : transform;
    public CompletionBehavior CompletionMode => completionBehavior;

    public Socket CheckpointSocket => checkpointSocket;

    public void SetCheckpointSocket(Socket socket)
    {
        checkpointSocket = socket;
    }
}
