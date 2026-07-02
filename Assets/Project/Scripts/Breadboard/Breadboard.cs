using Project.Scripts.Terminal;
using UnityEngine;

namespace Project.Scripts.Breadboard
{
    public class Breadboard : MonoBehaviour,
        ITerminalContainer
    {
        private const float RayParallelThreshold = 0.00001f;

        [SerializeField] private global::BreadboardTerminal[] terminals;
        [SerializeField] private float terminalSelectionRadius = 0.01f;

        private void Awake()
        {
            RefreshTerminalsIfNeeded();
        }

        public bool TryGetTerminal(
            Ray worldRay,
            Vector3 worldHitPoint,
            out global::BreadboardTerminal closestTerminal)
        {
            RefreshTerminalsIfNeeded();

            closestTerminal = null;

            float radiusSquared =
                terminalSelectionRadius * terminalSelectionRadius;

            float closestDistanceSquared = radiusSquared;
            Vector3 localHitPoint = transform.InverseTransformPoint(worldHitPoint);
            Vector3 localRayOrigin = transform.InverseTransformPoint(worldRay.origin);
            Vector3 localRayDirection =
                transform.InverseTransformDirection(worldRay.direction);

            foreach (global::BreadboardTerminal terminal in terminals)
            {
                if (terminal == null)
                    continue;

                Vector3 localTerminalPoint =
                    transform.InverseTransformPoint(terminal.transform.position);

                Vector3 localCursorPoint =
                    GetLocalCursorPointAtTerminalHeight(
                        localRayOrigin,
                        localRayDirection,
                        localHitPoint,
                        localTerminalPoint.y);

                Vector3 localPlanarDifference =
                    localTerminalPoint - localCursorPoint;

                // Ignore distance into or out of the board.
                // Only measure distance across the board surface.
                localPlanarDifference.y = 0f;

                float distanceSquared = localPlanarDifference.sqrMagnitude;

                if (distanceSquared >= closestDistanceSquared)
                    continue;

                closestDistanceSquared = distanceSquared;
                closestTerminal = terminal;
            }

            return closestTerminal != null;
        }

        private static Vector3 GetLocalCursorPointAtTerminalHeight(
            Vector3 localRayOrigin,
            Vector3 localRayDirection,
            Vector3 fallbackLocalHitPoint,
            float terminalLocalHeight)
        {
            if (Mathf.Abs(localRayDirection.y) < RayParallelThreshold)
                return fallbackLocalHitPoint;

            float distanceAlongRay =
                (terminalLocalHeight - localRayOrigin.y) /
                localRayDirection.y;

            if (distanceAlongRay < 0f)
                return fallbackLocalHitPoint;

            return localRayOrigin + localRayDirection * distanceAlongRay;
        }

        private void RefreshTerminalsIfNeeded()
        {
            if (terminals == null || terminals.Length == 0)
                terminals = GetComponentsInChildren<global::BreadboardTerminal>(true);
        }
    }
}
