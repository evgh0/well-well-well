using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

[ExecuteAlways]
[RequireComponent(typeof(SplineContainer))]
public sealed class HalfBridgeSpline : MonoBehaviour
{
    [Header("Endpoints")]

    [Tooltip("The free upper endpoint.")]
    [SerializeField]
    private Transform point1;

    [Tooltip("The lower endpoint of the vertical leg.")]
    [SerializeField]
    private Transform point2;

    [Header("Shape")]

    [Tooltip("Radius of the rounded corner in world units.")]
    [SerializeField, Min(0f)]
    private float roundingRadius = 1f;

    [Header("Orientation")]

    [Tooltip(
        "This Transform's Up direction defines the height axis. " +
        "When empty, this GameObject's Up direction is used."
    )]
    [SerializeField]
    private Transform upReference;

    [Header("Updating")]

    [SerializeField]
    private bool autoRebuild = true;

    private const float Epsilon = 0.0001f;

    // Bézier handle factor for a 90-degree circular arc.
    private const float QuarterCircleHandle = 0.55228475f;

    private SplineContainer splineContainer;
    private Vector3 splineNormalWorld;

    private Transform previousPoint1;
    private Transform previousPoint2;
    private Transform previousUpReference;

    private Vector3 previousPoint1Position;
    private Vector3 previousPoint2Position;
    private Vector3 previousUp;
    private Matrix4x4 previousContainerMatrix;
    private float previousRadius;

    private bool hasPreviousState;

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

    /// <summary>
    /// Signed difference between Point 1 and Point 2 along the Up axis.
    /// </summary>
    public float ComputedHeight
    {
        get
        {
            if (point1 == null || point2 == null)
                return 0f;

            return Vector3.Dot(
                point1.position - point2.position,
                GetUpDirection()
            );
        }
    }

    private void OnEnable()
    {
        CacheComponents();
        Rebuild();
    }

    private void OnValidate()
    {
        roundingRadius = Mathf.Max(0f, roundingRadius);

        CacheComponents();
        Rebuild();
    }

    private void LateUpdate()
    {
        if (autoRebuild && InputsChanged())
            Rebuild();
    }

    [ContextMenu("Rebuild Half Bridge")]
    public void Rebuild()
    {
        CacheComponents();
        RememberState();

        if (splineContainer == null)
            return;

        if (point1 == null || point2 == null)
        {
            SetSpline(new Spline());
            return;
        }

        Vector3 start = point2.position;
        Vector3 end = point1.position;
        Vector3 up = GetUpDirection();

        Vector3 difference = end - start;

        /*
         * Height is derived from the difference between the endpoints
         * along the selected Up direction.
         */
        float signedHeight =
            Vector3.Dot(difference, up);

        float legLength =
            Mathf.Abs(signedHeight);

        Vector3 legDirection =
            signedHeight >= 0f ? up : -up;

        /*
         * Remove the Up component to get the upper section.
         * This guarantees that the upper section is perpendicular
         * to the selected Up direction.
         */
        Vector3 upperVector =
            Vector3.ProjectOnPlane(difference, up);

        float upperLength =
            upperVector.magnitude;

        /*
         * The theoretical sharp corner has the same Up-axis
         * coordinate as Point 1.
         */
        Vector3 sharpCorner =
            start + up * signedHeight;

        if (difference.sqrMagnitude < Epsilon * Epsilon)
        {
            SetSpline(new Spline());
            return;
        }

        if (legLength < Epsilon || upperLength < Epsilon)
        {
            SetSpline(CreateStraightSpline(start, end));
            return;
        }

        Vector3 upperDirection =
            upperVector / upperLength;

        /*
         * Stable normal perpendicular to the bridge plane.
         * This avoids Spline Extrude twisting when the path is vertical.
         */
        splineNormalWorld =
            Vector3.Cross(upperDirection, legDirection);

        if (splineNormalWorld.sqrMagnitude < Epsilon)
            splineNormalWorld = FindFallbackNormal(legDirection);

        splineNormalWorld.Normalize();

        float maximumRadius =
            Mathf.Min(legLength, upperLength) * 0.999f;

        float radius =
            Mathf.Clamp(roundingRadius, 0f, maximumRadius);

        if (radius < Epsilon)
        {
            SetSpline(
                CreateSharpBridge(
                    start,
                    sharpCorner,
                    end,
                    legDirection,
                    upperDirection
                )
            );

            return;
        }

        Vector3 arcStart =
            sharpCorner - legDirection * radius;

        Vector3 arcEnd =
            sharpCorner + upperDirection * radius;

        float lowerStraightLength =
            Vector3.Distance(start, arcStart);

        float upperStraightLength =
            Vector3.Distance(arcEnd, end);

        float lowerStraightHandle =
            lowerStraightLength / 3f;

        float upperStraightHandle =
            upperStraightLength / 3f;

        float arcHandle =
            radius * QuarterCircleHandle;

        Spline spline = new Spline();

        // Point 2.
        spline.Add(
            CreateKnot(
                start,
                Vector3.zero,
                legDirection * lowerStraightHandle
            ),
            TangentMode.Broken
        );

        // Start of rounded corner.
        spline.Add(
            CreateKnot(
                arcStart,
                -legDirection * lowerStraightHandle,
                legDirection * arcHandle
            ),
            TangentMode.Broken
        );

        // End of rounded corner.
        spline.Add(
            CreateKnot(
                arcEnd,
                -upperDirection * arcHandle,
                upperDirection * upperStraightHandle
            ),
            TangentMode.Broken
        );

        // Point 1.
        spline.Add(
            CreateKnot(
                end,
                -upperDirection * upperStraightHandle,
                Vector3.zero
            ),
            TangentMode.Broken
        );

        SetSpline(spline);
    }

    private Spline CreateSharpBridge(
        Vector3 start,
        Vector3 corner,
        Vector3 end,
        Vector3 legDirection,
        Vector3 upperDirection)
    {
        float legHandle =
            Vector3.Distance(start, corner) / 3f;

        float upperHandle =
            Vector3.Distance(corner, end) / 3f;

        Spline spline = new Spline();

        spline.Add(
            CreateKnot(
                start,
                Vector3.zero,
                legDirection * legHandle
            ),
            TangentMode.Broken
        );

        spline.Add(
            CreateKnot(
                corner,
                -legDirection * legHandle,
                upperDirection * upperHandle
            ),
            TangentMode.Broken
        );

        spline.Add(
            CreateKnot(
                end,
                -upperDirection * upperHandle,
                Vector3.zero
            ),
            TangentMode.Broken
        );

        return spline;
    }

    private Spline CreateStraightSpline(
        Vector3 start,
        Vector3 end)
    {
        Vector3 difference = end - start;
        float length = difference.magnitude;

        if (length < Epsilon)
            return new Spline();

        Vector3 direction =
            difference / length;

        splineNormalWorld =
            FindFallbackNormal(direction);

        Vector3 handle =
            direction * (length / 3f);

        Spline spline = new Spline();

        spline.Add(
            CreateKnot(
                start,
                Vector3.zero,
                handle
            ),
            TangentMode.Broken
        );

        spline.Add(
            CreateKnot(
                end,
                -handle,
                Vector3.zero
            ),
            TangentMode.Broken
        );

        return spline;
    }

    private BezierKnot CreateKnot(
        Vector3 worldPosition,
        Vector3 worldTangentIn,
        Vector3 worldTangentOut)
    {
        Vector3 localPosition =
            transform.InverseTransformPoint(worldPosition);

        Vector3 localTangentIn =
            transform.InverseTransformVector(worldTangentIn);

        Vector3 localTangentOut =
            transform.InverseTransformVector(worldTangentOut);

        Vector3 localForward;

        if (localTangentOut.sqrMagnitude > Epsilon)
        {
            localForward =
                localTangentOut.normalized;
        }
        else if (localTangentIn.sqrMagnitude > Epsilon)
        {
            localForward =
                -localTangentIn.normalized;
        }
        else
        {
            localForward = Vector3.forward;
        }

        Vector3 localNormal =
            transform.InverseTransformDirection(
                splineNormalWorld
            );

        localNormal =
            Vector3.ProjectOnPlane(
                localNormal,
                localForward
            );

        if (localNormal.sqrMagnitude < Epsilon)
            localNormal = FindFallbackNormal(localForward);

        localNormal.Normalize();

        Quaternion knotRotation =
            Quaternion.LookRotation(
                localForward,
                localNormal
            );

        Quaternion inverseRotation =
            Quaternion.Inverse(knotRotation);

        Vector3 knotTangentIn =
            inverseRotation * localTangentIn;

        Vector3 knotTangentOut =
            inverseRotation * localTangentOut;

        quaternion mathematicsRotation =
            new quaternion(
                knotRotation.x,
                knotRotation.y,
                knotRotation.z,
                knotRotation.w
            );

        return new BezierKnot(
            ToFloat3(localPosition),
            ToFloat3(knotTangentIn),
            ToFloat3(knotTangentOut),
            mathematicsRotation
        );
    }

    private void SetSpline(Spline spline)
    {
        splineContainer.Spline = spline;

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

    private static Vector3 FindFallbackNormal(
        Vector3 direction)
    {
        Vector3 reference =
            Mathf.Abs(
                Vector3.Dot(direction.normalized, Vector3.up)
            ) < 0.99f
                ? Vector3.up
                : Vector3.right;

        Vector3 normal =
            Vector3.Cross(direction, reference);

        if (normal.sqrMagnitude < Epsilon)
            normal = Vector3.forward;

        return normal.normalized;
    }

    private void CacheComponents()
    {
        if (splineContainer == null)
            splineContainer = GetComponent<SplineContainer>();
    }

    private bool InputsChanged()
    {
        if (!hasPreviousState)
            return true;

        if (point1 != previousPoint1 ||
            point2 != previousPoint2 ||
            upReference != previousUpReference)
        {
            return true;
        }

        Vector3 currentPoint1 =
            point1 != null ? point1.position : Vector3.zero;

        Vector3 currentPoint2 =
            point2 != null ? point2.position : Vector3.zero;

        if ((currentPoint1 - previousPoint1Position).sqrMagnitude >
            Epsilon * Epsilon)
        {
            return true;
        }

        if ((currentPoint2 - previousPoint2Position).sqrMagnitude >
            Epsilon * Epsilon)
        {
            return true;
        }

        if ((GetUpDirection() - previousUp).sqrMagnitude >
            Epsilon * Epsilon)
        {
            return true;
        }

        if (!Mathf.Approximately(
                roundingRadius,
                previousRadius
            ))
        {
            return true;
        }

        Matrix4x4 currentMatrix =
            transform.localToWorldMatrix;

        for (int i = 0; i < 16; i++)
        {
            if (Mathf.Abs(
                    currentMatrix[i] -
                    previousContainerMatrix[i]
                ) > Epsilon)
            {
                return true;
            }
        }

        return false;
    }

    private void RememberState()
    {
        previousPoint1 = point1;
        previousPoint2 = point2;
        previousUpReference = upReference;

        previousPoint1Position =
            point1 != null ? point1.position : Vector3.zero;

        previousPoint2Position =
            point2 != null ? point2.position : Vector3.zero;

        previousUp = GetUpDirection();
        previousRadius = roundingRadius;

        previousContainerMatrix =
            transform.localToWorldMatrix;

        hasPreviousState = true;
    }

    private static float3 ToFloat3(Vector3 value)
    {
        return new float3(
            value.x,
            value.y,
            value.z
        );
    }
}