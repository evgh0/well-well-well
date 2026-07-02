using System.Collections.Generic;
using UnityEngine;

public abstract class ComponentObject : MonoBehaviour
{
    public abstract ComponentType Type { get; }

    public abstract GameObject SpawnPrefab { get; }

    public virtual int RequiredTerminalCount => 2;

    public abstract bool CanPlaceOn(IReadOnlyList<BreadboardTerminal> terminals);

    public abstract bool PlaceOn(IReadOnlyList<BreadboardTerminal> terminals);

    public abstract void RebuildConnections();
}

public abstract class ComponentObject<T> : ComponentObject where T : ComponentObject<T>
{
    [SerializeField] protected float componentHeight;
    [SerializeField] protected float componentScale;

    protected ComponentTerminal[] componentTerminals;
    protected GameObject halfBridgeTemplate;

    private readonly List<GameObject> connectionVisuals = new List<GameObject>();
    private BreadboardTerminal[] connectedBreadboardTerminals;
    private Vector3 initialLocalScale;
    private bool hasInitialLocalScale;

    protected void ConfigureComponent(
        ComponentTerminal[] terminals,
        GameObject bridgeTemplate)
    {
        componentTerminals = terminals;
        halfBridgeTemplate = bridgeTemplate;
    }

    public override bool CanPlaceOn(IReadOnlyList<BreadboardTerminal> terminals)
    {
        return terminals != null && terminals.Count >= RequiredTerminalCount;
    }

    public override bool PlaceOn(IReadOnlyList<BreadboardTerminal> terminals)
    {
        if (!CanPlaceOn(terminals))
        {
            Debug.LogWarning($"{name} needs {RequiredTerminalCount} terminals to be placed.");
            return false;
        }

        connectedBreadboardTerminals = new[]
        {
            terminals[0],
            terminals[1]
        };

        return PlaceBetween(connectedBreadboardTerminals[0], connectedBreadboardTerminals[1]);
    }

    public override void RebuildConnections()
    {
        if (connectedBreadboardTerminals == null ||
            connectedBreadboardTerminals.Length < 2)
        {
            return;
        }

        PlaceBetween(connectedBreadboardTerminals[0], connectedBreadboardTerminals[1]);
    }

    public bool PlaceBetween(BreadboardTerminal from, BreadboardTerminal to)
    {
        ComponentTerminal[] terminals = GetPlacementTerminals();

        if (from == null || to == null)
        {
            Debug.LogWarning($"{name} placement needs two breadboard terminals.");
            return false;
        }

        if (terminals.Length < 2 || terminals[0] == null || terminals[1] == null)
        {
            Debug.LogWarning($"{name} placement is missing component terminals.");
            return false;
        }

        if (halfBridgeTemplate == null)
        {
            Debug.LogWarning($"{name} placement is missing a half-bridge template.");
            return false;
        }

        if((to.transform.position - from.transform.position).magnitude >= (terminals[0].transform.position - terminals[1].transform.position).magnitude)
        {
            Vector3 direction = to.transform.position - from.transform.position;
            Vector3 center = (to.transform.position + from.transform.position) / 2;
            center.y = componentHeight;

            Quaternion zAlignment = Quaternion.LookRotation(direction, Vector3.up);
            Quaternion xAlignment = zAlignment * Quaternion.Euler(0, -90, 0);

            this.transform.position = center;
            this.transform.rotation = xAlignment;
            if (!hasInitialLocalScale)
            {
                initialLocalScale = transform.localScale;
                hasInitialLocalScale = true;
            }

            this.transform.localScale = initialLocalScale * componentScale;

            // connect terminals bidrectional
            terminals[0].SetConnection(from);
            terminals[1].SetConnection(to);

            ClearConnectionVisuals();
            GameObject wireA = Instantiate(halfBridgeTemplate, transform);
            GameObject wireB = Instantiate(halfBridgeTemplate, transform);
            connectionVisuals.Add(wireA);
            connectionVisuals.Add(wireB);

            HalfBridgeSpline splineA = wireA.GetComponent<HalfBridgeSpline>();
            HalfBridgeSpline splineB = wireB.GetComponent<HalfBridgeSpline>();

            splineA.Point2 = from.transform;
            splineA.Point1 = terminals[0].transform;

            splineB.Point2 = to.transform;
            splineB.Point1 = terminals[1].transform;
            return true;
        }
        else
        {
            Debug.LogWarning("Vertical Component placement has not been implemented yet");
            return false;
        }
    }

    private ComponentTerminal[] GetPlacementTerminals()
    {
        if (componentTerminals != null && componentTerminals.Length > 0)
            return componentTerminals;

        componentTerminals = GetComponentsInChildren<ComponentTerminal>(true);
        return componentTerminals;
    }

    private void ClearConnectionVisuals()
    {
        foreach (GameObject connectionVisual in connectionVisuals)
        {
            if (connectionVisual != null)
                Destroy(connectionVisual);
        }

        connectionVisuals.Clear();
    }
}
