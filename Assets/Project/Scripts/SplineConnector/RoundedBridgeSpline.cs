using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

[ExecuteAlways]
[RequireComponent(typeof(SplineContainer))]
public sealed class RoundedBridgeSpline : MonoBehaviour
{
    [Header("Red endpoints")]
    [SerializeField] private Transform point1;
    [SerializeField] private Transform point2;

    public Transform Point1
    {
        get => point1;
        set
        {
            if (point1 == value)
                return;

            point1 = value;
            Rebuild();
        }
    }

    public Transform Point2
    {
        get => point2;
        set
        {
            if (point2 == value)
                return;

            point2 = value;
            Rebuild();
        }
    }

    [Header("Bridge shape")]
    [Tooltip("Distance from each red point to its theoretical sharp corner.")]
    [SerializeField, Min(0f)] private float height = 5f;

    [Tooltip("World-space radius of both rounded corners.")]
    [SerializeField, Min(0f)] private float roundingRadius = 1f;

    [Header("Orientation")]
    [Tooltip(
        "The Up axis of this Transform defines the bridge normal. " +
        "When empty, this GameObject's Up axis is used.")]
    [SerializeField] private Transform upReference;

    [Header("Updating")]
    [Tooltip("Rebuild when the endpoints, orientation, or parameters change.")]
    [SerializeField] private bool autoRebuild = true;

    // Cubic Bézier handle length for a quarter-circle.
    private const float QuarterCircleHandle = 0.55228475f;
    private const float Epsilon = 0.0001f;

    private SplineContainer splineContainer;

    private InputState previousState;
    private bool hasPreviousState;
    
    private Vector3 splineNormalWorld = Vector3.forward;

    private struct InputState
    {
        public Transform point1Reference;
        public Transform point2Reference;
        public Transform upReference;

        public Vector3 point1Position;
        public Vector3 point2Position;
        public Vector3 up;

        public Matrix4x4 containerMatrix;

        public float height;
        public float radius;
    }

    private void OnEnable()
    {
        CacheComponents();
        Rebuild();
    }

    private void OnValidate()
    {
        height = Mathf.Max(0f, height);
        roundingRadius = Mathf.Max(0f, roundingRadius);

        CacheComponents();
        Rebuild();
    }

    private void LateUpdate()
    {
        if (!autoRebuild)
            return;

        InputState currentState = ReadState();

        if (!hasPreviousState || !StatesMatch(currentState, previousState))
            Rebuild();
    }

    [ContextMenu("Rebuild Bridge")]
    public void Rebuild()
    {
        CacheComponents();

        previousState = ReadState();
        hasPreviousState = true;

        if (splineContainer == null)
            return;

        if (point1 == null || point2 == null)
        {
            SetSpline(new Spline());
            return;
        }

        Vector3 start = point1.position;
        Vector3 end = point2.position;
        Vector3 up = GetUpDirection();

        Vector3 projectedSpan =
            Vector3.ProjectOnPlane(end - start, up);

        float horizontalSpan = projectedSpan.magnitude;

        if (horizontalSpan < Epsilon)
        {
            // The endpoints lie above one another relative to the selected Up.
            SetSpline(new Spline());
            return;
        }

        Vector3 across = projectedSpan / horizontalSpan;
        // Perpendicular to the plane containing the bridge.
        splineNormalWorld = Vector3.Cross(across, up).normalized;

        if (height < Epsilon)
        {
            SetSpline(CreateStraightSpline(start, end));
            return;
        }

        // Prevent the two corner arcs from overlapping and prevent the
        // radius from extending below either endpoint.
        float maximumRadius = Mathf.Min(
            height,
            horizontalSpan * 0.499f
        );

        float radius = Mathf.Clamp(
            roundingRadius,
            0f,
            maximumRadius
        );

        Spline result = radius < Epsilon
            ? CreateSharpBridge(start, end, up)
            : CreateRoundedBridge(
                start,
                end,
                up,
                across,
                horizontalSpan,
                radius
            );

        SetSpline(result);
    }

    private Spline CreateRoundedBridge(
        Vector3 start,
        Vector3 end,
        Vector3 up,
        Vector3 across,
        float horizontalSpan,
        float radius)
    {
        // These are the theoretical 90-degree corner positions.
        Vector3 leftCorner = start + up * height;
        Vector3 rightCorner = end + up * height;

        // Tangency points around the left corner.
        Vector3 leftArcStart = leftCorner - up * radius;
        Vector3 leftArcEnd = leftCorner + across * radius;

        // Tangency points around the right corner.
        Vector3 rightArcStart = rightCorner - across * radius;
        Vector3 rightArcEnd = rightCorner - up * radius;

        float verticalStraightLength = height - radius;
        float verticalHandle = verticalStraightLength / 3f;

        float arcHandle = radius * QuarterCircleHandle;

        float deckStraightLength =
            Mathf.Max(0f, horizontalSpan - radius * 2f);

        float deckHandle = deckStraightLength / 3f;

        BezierKnot[] knots =
        {
            // P1.
            CreateKnot(
                start,
                Vector3.zero,
                up * verticalHandle
            ),

            // Beginning of the left rounded corner.
            CreateKnot(
                leftArcStart,
                -up * verticalHandle,
                up * arcHandle
            ),

            // End of the left rounded corner.
            CreateKnot(
                leftArcEnd,
                -across * arcHandle,
                across * deckHandle
            ),

            // Beginning of the right rounded corner.
            CreateKnot(
                rightArcStart,
                -across * deckHandle,
                across * arcHandle
            ),

            // End of the right rounded corner.
            CreateKnot(
                rightArcEnd,
                up * arcHandle,
                -up * verticalHandle
            ),

            // P2.
            CreateKnot(
                end,
                up * verticalHandle,
                Vector3.zero
            )
        };

        Spline spline = new Spline(knots, false);

        // The handle lengths differ on either side of several knots,
        // so Broken mode preserves the explicitly supplied tangents.
        spline.SetTangentMode(TangentMode.Broken);

        return spline;
    }

    private Spline CreateSharpBridge(
        Vector3 start,
        Vector3 end,
        Vector3 up)
    {
        Vector3 leftCorner = start + up * height;
        Vector3 rightCorner = end + up * height;

        Vector3 leftHandle = (leftCorner - start) / 3f;
        Vector3 deckHandle = (rightCorner - leftCorner) / 3f;
        Vector3 rightHandle = (end - rightCorner) / 3f;

        BezierKnot[] knots =
        {
            CreateKnot(
                start,
                Vector3.zero,
                leftHandle
            ),

            CreateKnot(
                leftCorner,
                -leftHandle,
                deckHandle
            ),

            CreateKnot(
                rightCorner,
                -deckHandle,
                rightHandle
            ),

            CreateKnot(
                end,
                -rightHandle,
                Vector3.zero
            )
        };

        Spline spline = new Spline(knots, false);
        spline.SetTangentMode(TangentMode.Broken);

        return spline;
    }

    private Spline CreateStraightSpline(
        Vector3 start,
        Vector3 end)
    {
        Vector3 handle = (end - start) / 3f;

        BezierKnot[] knots =
        {
            CreateKnot(start, Vector3.zero, handle),
            CreateKnot(end, -handle, Vector3.zero)
        };

        Spline spline = new Spline(knots, false);
        spline.SetTangentMode(TangentMode.Broken);

        return spline;
    }

    
    private BezierKnot CreateKnot(
    Vector3 worldPosition,
    Vector3 worldTangentIn,
    Vector3 worldTangentOut)
    {
        Vector3 localPosition =
            transform.InverseTransformPoint(worldPosition);

        // These are currently vectors in SplineContainer local space.
        Vector3 localTangentIn =
            transform.InverseTransformVector(worldTangentIn);

        Vector3 localTangentOut =
            transform.InverseTransformVector(worldTangentOut);

        Vector3 localNormal =
            transform.InverseTransformDirection(splineNormalWorld).normalized;

        // Pick the forward direction at this knot.
        Vector3 localForward;

        if (localTangentOut.sqrMagnitude > Epsilon)
        {
            localForward = localTangentOut.normalized;
        }
        else if (localTangentIn.sqrMagnitude > Epsilon)
        {
            localForward = -localTangentIn.normalized;
        }
        else
        {
            localForward = Vector3.forward;
        }

        // Ensure the normal is exactly perpendicular to the tangent.
        localNormal =
            Vector3.ProjectOnPlane(localNormal, localForward);

        if (localNormal.sqrMagnitude < Epsilon)
        {
            Vector3 fallback =
                Mathf.Abs(Vector3.Dot(localForward, Vector3.up)) < 0.99f
                    ? Vector3.up
                    : Vector3.right;

            localNormal =
                Vector3.ProjectOnPlane(fallback, localForward);
        }

        localNormal.Normalize();

        Quaternion knotRotation =
            Quaternion.LookRotation(localForward, localNormal);

        // BezierKnot tangents are stored relative to the knot rotation.
        Quaternion inverseRotation =
            Quaternion.Inverse(knotRotation);

        Vector3 knotTangentIn =
            inverseRotation * localTangentIn;

        Vector3 knotTangentOut =
            inverseRotation * localTangentOut;

        quaternion mathRotation = new quaternion(
            knotRotation.x,
            knotRotation.y,
            knotRotation.z,
            knotRotation.w
        );

        return new BezierKnot(
            ToFloat3(localPosition),
            ToFloat3(knotTangentIn),
            ToFloat3(knotTangentOut),
            mathRotation
        );
    }

    private void SetSpline(Spline spline)
    {
        splineContainer.Spline = spline;

        // Refresh an extrusion automatically when it is on this GameObject.
        if (TryGetComponent(out SplineExtrude extrusion))
            extrusion.Rebuild();
    }

    private Vector3 GetUpDirection()
    {
        Vector3 up = upReference != null
            ? upReference.up
            : transform.up;

        return up.sqrMagnitude > Epsilon
            ? up.normalized
            : Vector3.up;
    }

    private void CacheComponents()
    {
        if (splineContainer == null)
            splineContainer = GetComponent<SplineContainer>();
    }

    private InputState ReadState()
    {
        return new InputState
        {
            point1Reference = point1,
            point2Reference = point2,
            upReference = upReference,

            point1Position =
                point1 != null ? point1.position : Vector3.zero,

            point2Position =
                point2 != null ? point2.position : Vector3.zero,

            up = GetUpDirection(),

            containerMatrix = transform.localToWorldMatrix,

            height = height,
            radius = roundingRadius
        };
    }

    private static bool StatesMatch(
        InputState a,
        InputState b)
    {
        if (a.point1Reference != b.point1Reference ||
            a.point2Reference != b.point2Reference ||
            a.upReference != b.upReference)
        {
            return false;
        }

        if ((a.point1Position - b.point1Position).sqrMagnitude >
            Epsilon * Epsilon)
        {
            return false;
        }

        if ((a.point2Position - b.point2Position).sqrMagnitude >
            Epsilon * Epsilon)
        {
            return false;
        }

        if ((a.up - b.up).sqrMagnitude >
            Epsilon * Epsilon)
        {
            return false;
        }

        if (!Mathf.Approximately(a.height, b.height) ||
            !Mathf.Approximately(a.radius, b.radius))
        {
            return false;
        }

        return MatricesMatch(
            a.containerMatrix,
            b.containerMatrix
        );
    }

    private static bool MatricesMatch(
        Matrix4x4 a,
        Matrix4x4 b)
    {
        for (int i = 0; i < 16; i++)
        {
            if (Mathf.Abs(a[i] - b[i]) > Epsilon)
                return false;
        }

        return true;
    }

    private static float3 ToFloat3(Vector3 value)
    {
        return new float3(value.x, value.y, value.z);
    }
}