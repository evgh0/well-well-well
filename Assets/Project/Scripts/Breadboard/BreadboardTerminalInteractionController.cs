using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;

namespace Project.Scripts.Terminal
{
    
    enum Mode {
        Neutral,
        Resistor,
        Capacitor,
        Diode,
        LED,
        Button,
        Voltage_Source,
        Current_Source,
        Breadboard,
        Inductor,
        Jumper_Wire
    }

    public class TerminalInteractionController : MonoBehaviour
    {
        [SerializeField] private NearFarInteractor rightControllerInteractor;
        [SerializeField] private bool useMouseFallbackInEditor;
        [SerializeField] private Camera targetCamera;
        [SerializeField] private LayerMask terminalContainerLayers = ~0;
        [SerializeField] private float maxRayDistance = 100f;
        [SerializeField] private GameObject prefab;

        private global::BreadboardTerminal hoveredTerminal;
        private global::BreadboardTerminal firstSelectedTerminal;
        private readonly List<Collider> controllerCastColliders = new List<Collider>();
        private readonly List<RaycastHit> controllerCastHits = new List<RaycastHit>();
        private PointerSource activePointerSource;
        private Mode mode = Mode.Neutral;
        private List<BreadboardTerminal> selectedTerminals = new List<BreadboardTerminal>();


        private enum PointerSource
        {
            None,
            RightController,
            MouseFallback
        }

        private void OnValidate()
        {
            if (rightControllerInteractor == null)
                rightControllerInteractor = GetComponent<NearFarInteractor>();
        }

        private void Awake()
        {
            if (rightControllerInteractor == null)
                rightControllerInteractor = GetComponent<NearFarInteractor>();

            if (useMouseFallbackInEditor && targetCamera == null)
                targetCamera = Camera.main;

        }

        private void Update()
        {
            UpdateHover();

            if (hoveredTerminal != null && WasSelectPressedThisFrame())
            {
                SelectTerminal(hoveredTerminal);
            }

            if (WasCancelPressedThisFrame())
            {
                CancelSelection();
            }
        }

        private void UpdateHover()
        {
            global::BreadboardTerminal newHoveredTerminal = FindTerminalUnderPointer(out PointerSource pointerSource);
            activePointerSource = pointerSource;

            if (newHoveredTerminal == hoveredTerminal)
                return;

            if (hoveredTerminal != null)
                hoveredTerminal.SetHovered(false);

            hoveredTerminal = newHoveredTerminal;

            if (hoveredTerminal != null)
                hoveredTerminal.SetHovered(true);
        }

        private global::BreadboardTerminal FindTerminalUnderPointer(out PointerSource pointerSource)
        {
            global::BreadboardTerminal terminal = FindTerminalUnderRightController();

            if (terminal != null)
            {
                pointerSource = PointerSource.RightController;
                return terminal;
            }

            terminal = FindTerminalUnderEditorMouseFallback();

            if (terminal != null)
            {
                pointerSource = PointerSource.MouseFallback;
                return terminal;
            }

            pointerSource = PointerSource.None;
            return null;
        }

        private global::BreadboardTerminal FindTerminalUnderRightController()
        {
            if (!TryGetRightControllerTerminalHit(
                    out Ray controllerRay,
                    out RaycastHit hit))
            {
                return null;
            }

            Debug.DrawRay(
                controllerRay.origin,
                controllerRay.direction * hit.distance,
                Color.red);

            return FindTerminalFromHit(controllerRay, hit);
        }

        private bool TryGetRightControllerTerminalHit(
            out Ray controllerRay,
            out RaycastHit hit)
        {
            controllerRay = default;
            hit = default;

            if (rightControllerInteractor == null ||
                !rightControllerInteractor.isActiveAndEnabled ||
                !rightControllerInteractor.enableFarCasting)
            {
                return false;
            }

            ICurveInteractionCaster farCaster =
                rightControllerInteractor.farInteractionCaster;

            if (farCaster == null ||
                rightControllerInteractor.interactionManager == null)
            {
                return false;
            }

            controllerCastColliders.Clear();
            controllerCastHits.Clear();

            if (!farCaster.TryGetColliderTargets(
                    rightControllerInteractor.interactionManager,
                    controllerCastColliders,
                    controllerCastHits) ||
                controllerCastHits.Count == 0)
            {
                return false;
            }

            hit = controllerCastHits[0];

            if (hit.collider == null ||
                !IsInLayerMask(hit.collider.gameObject.layer, terminalContainerLayers))
            {
                return false;
            }

            return TryGetRightControllerRay(out controllerRay);
        }

        private bool TryGetRightControllerRay(out Ray ray)
        {
            ray = default;

            if (rightControllerInteractor == null)
                return false;

            ICurveInteractionCaster farCaster =
                rightControllerInteractor.farInteractionCaster;

            if (farCaster == null)
                return false;

            if (farCaster.samplePoints.IsCreated &&
                farCaster.samplePoints.Length >= 2)
            {
                Vector3 origin = farCaster.samplePoints[0];

                for (int i = 1; i < farCaster.samplePoints.Length; i++)
                {
                    Vector3 direction = farCaster.samplePoints[i] - origin;

                    if (direction.sqrMagnitude <= Mathf.Epsilon)
                        continue;

                    ray = new Ray(origin, direction.normalized);
                    return true;
                }
            }

            Transform curveOrigin = rightControllerInteractor.curveOrigin;

            if (curveOrigin == null)
                return false;

            ray = new Ray(curveOrigin.position, curveOrigin.forward);
            return true;
        }

        private global::BreadboardTerminal FindTerminalFromHit(
            Ray ray,
            RaycastHit hit)
        {
            if (hit.collider == null)
                return null;

            if (!IsInLayerMask(hit.collider.gameObject.layer, terminalContainerLayers))
                return null;

            global::BreadboardTerminal hitTerminal =
                hit.collider.GetComponentInParent<global::BreadboardTerminal>();

            if (hitTerminal != null)
                return hitTerminal;

            ITerminalContainer container =
                hit.collider.GetComponentInParent<ITerminalContainer>();

            if (container == null)
                return null;

            if (container.TryGetTerminal(
                    ray,
                    hit.point,
                    out global::BreadboardTerminal terminal))
            {
                return terminal;
            }

            return null;
        }

        private global::BreadboardTerminal FindTerminalUnderEditorMouseFallback()
        {
            if (!useMouseFallbackInEditor || !Application.isEditor)
                return null;

            return FindTerminalUnderCursor();
        }

        private global::BreadboardTerminal FindTerminalUnderCursor()
        {
            Mouse mouse = Mouse.current;

            if (mouse == null || targetCamera == null)
                return null;

            Vector2 mousePosition = mouse.position.ReadValue();
            Ray ray = targetCamera.ScreenPointToRay(mousePosition);

            Debug.DrawRay(
                ray.origin,
                ray.direction * maxRayDistance,
                Color.red);

            // ~0 means all layers.
            if (!Physics.Raycast(
                    ray,
                    out RaycastHit hit,
                    maxRayDistance,
                    terminalContainerLayers,
                    QueryTriggerInteraction.Collide))
            {
                return null;
            }

            return FindTerminalFromHit(ray, hit);
        }

        private bool WasSelectPressedThisFrame()
        {
            if (activePointerSource == PointerSource.RightController)
            {
                return rightControllerInteractor != null &&
                    rightControllerInteractor.selectInput.ReadWasPerformedThisFrame();
            }

            if (activePointerSource == PointerSource.MouseFallback)
            {
                Mouse mouse = Mouse.current;
                return mouse != null && mouse.leftButton.wasPressedThisFrame;
            }

            return false;
        }

        private bool WasCancelPressedThisFrame()
        {
            if (!useMouseFallbackInEditor || !Application.isEditor)
                return false;

            Mouse mouse = Mouse.current;
            return mouse != null && mouse.rightButton.wasPressedThisFrame;
        }

        private static bool IsInLayerMask(int layer, LayerMask layerMask)
        {
            return (layerMask.value & (1 << layer)) != 0;
        }

        public void SetSelectionMode(ComponentType type)
        {
            switch(type) {
                case ComponentType.Resistor:
                    mode = Mode.Resistor;
                    break;
                case ComponentType.Capacitor:
                    mode = Mode.Capacitor;
                    break;
                case ComponentType.Inductor:
                    mode = Mode.Inductor;
                    break;
                case ComponentType.Diode:
                    mode = Mode.Diode;
                    break;
                case ComponentType.Button:
                    mode = Mode.Button;
                    break;
                case ComponentType.LED:
                    mode = Mode.LED;
                    break;
                case ComponentType.Jumper_Wire:
                    mode = Mode.Jumper_Wire;
                    break;
                default:
                    mode = Mode.Neutral;
                    break;
            }
        }

        public void setSelectionNeutral()
        {
            mode = Mode.Neutral;
        }

        private void ClearSelection()
        {
            foreach (BreadboardTerminal terminal in selectedTerminals) terminal.SetSelected(false);
            selectedTerminals.Clear();
        }

        private void SelectTerminal(global::BreadboardTerminal terminal)
        {

            if(terminal != null) selectedTerminals.Add(terminal);

            switch (mode)
            {
                case Mode.Resistor:
                    if(Resistor.CheckPlacementPossible(selectedTerminals))
                    {
                        Resistor.Spawn(selectedTerminals);
                        ClearSelection();
                    }
                    break;

                case Mode.Capacitor:
                    if (Capacitor.CheckPlacementPossible(selectedTerminals))
                    {
                        Capacitor.Spawn(selectedTerminals);
                        ClearSelection();
                    }
                    break;

                case Mode.Inductor:
                    if (Inductor.CheckPlacementPossible(selectedTerminals))
                    {
                        Inductor.Spawn(selectedTerminals);
                        ClearSelection();
                    }
                    break;
                case Mode.Jumper_Wire:
                    if (JumperWire.CheckPlacementPossible(selectedTerminals))
                    {
                        JumperWire.Spawn(selectedTerminals);
                        ClearSelection();
                    }
                    break;
                case Mode.Diode:
                    if (Diode.CheckPlacementPossible(selectedTerminals))
                    {
                        Diode.Spawn(selectedTerminals);
                        ClearSelection();
                    }
                    break;
                default:
                    break;
            }
        }

        public List<BreadboardTerminal> GetSelectedTerminals()
        {
            return selectedTerminals;
        }


        private void ConnectWire(global::BreadboardTerminal first, global::BreadboardTerminal second)
        {
            var wire = Instantiate(prefab);
            var temp = wire.GetComponent<RoundedBridgeSpline>();
            temp.Point1 = first.transform;
            temp.Point2 = second.transform;
            Debug.Log($"Connect via Wire {first.name} to {second.name}");
        }
        
        private void ConnectResistor(global::BreadboardTerminal first, global::BreadboardTerminal second)
        {
            var wire = Instantiate(prefab);
            var temp = wire.GetComponent<RoundedBridgeSpline>();
            temp.Point1 = first.transform;
            temp.Point2 = second.transform;
            Debug.Log($"Connect via Resistor {first.name} to {second.name}");
        }

        private void CancelSelection()
        {
            if (firstSelectedTerminal != null)
                firstSelectedTerminal.SetSelected(false);

            firstSelectedTerminal = null;
        }
    }
}
