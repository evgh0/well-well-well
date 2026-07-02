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
        [SerializeField] private ComponentSpawner componentSpawner;

        private global::BreadboardTerminal hoveredTerminal;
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

            if (componentSpawner == null)
                componentSpawner = GetComponent<ComponentSpawner>();
        }

        private void Awake()
        {
            if (rightControllerInteractor == null)
                rightControllerInteractor = GetComponent<NearFarInteractor>();

            if (useMouseFallbackInEditor && targetCamera == null)
                targetCamera = Camera.main;

            ResolveComponentSpawner();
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
            print(selectedTerminals);
        }

        private void SelectTerminal(global::BreadboardTerminal terminal)
        {
            if (terminal == null || mode == Mode.Neutral)
                return;

            if (!selectedTerminals.Contains(terminal))
            {
                selectedTerminals.Add(terminal);
                terminal.SetSelected(true);
            }

            if (!TryGetComponentType(mode, out ComponentType componentType))
                return;

            ResolveComponentSpawner();

            if (componentSpawner == null)
            {
                Debug.LogWarning("No ComponentSpawner available for terminal selection.");
                return;
            }

            if (!componentSpawner.IsReadyToSpawn(componentType, selectedTerminals))
                return;

            if (componentSpawner.TrySpawn(componentType, selectedTerminals, out _))
                ClearSelection();
        }

        public List<BreadboardTerminal> GetSelectedTerminals()
        {
            return selectedTerminals;
        }

        private void ResolveComponentSpawner()
        {
            if (componentSpawner != null)
                return;

            componentSpawner = GetComponent<ComponentSpawner>();

            if (componentSpawner == null)
                componentSpawner = FindObjectOfType<ComponentSpawner>();

            if (componentSpawner == null)
                componentSpawner = gameObject.AddComponent<ComponentSpawner>();
        }

        private static bool TryGetComponentType(
            Mode selectionMode,
            out ComponentType componentType)
        {
            switch (selectionMode)
            {
                case Mode.Resistor:
                    componentType = ComponentType.Resistor;
                    return true;
                case Mode.Capacitor:
                    componentType = ComponentType.Capacitor;
                    return true;
                case Mode.Inductor:
                    componentType = ComponentType.Inductor;
                    return true;
                case Mode.Diode:
                    componentType = ComponentType.Diode;
                    return true;
                case Mode.LED:
                    componentType = ComponentType.LED;
                    return true;
                case Mode.Button:
                    componentType = ComponentType.Button;
                    return true;
                case Mode.Voltage_Source:
                    componentType = ComponentType.Voltage_Source;
                    return true;
                case Mode.Current_Source:
                    componentType = ComponentType.Current_Source;
                    return true;
                case Mode.Breadboard:
                    componentType = ComponentType.Breadboard;
                    return true;
                case Mode.Jumper_Wire:
                    componentType = ComponentType.Jumper_Wire;
                    return true;
                default:
                    componentType = default;
                    return false;
            }
        }

        private void CancelSelection()
        {
            ClearSelection();
        }
    }
}
