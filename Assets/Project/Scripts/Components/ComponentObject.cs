using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class ComponentObject<T> : MonoBehaviour where T : ComponentObject<T>
{
    [SerializeField] protected float componentHeight;
    [SerializeField] protected float componentScale;

    protected static ComponentTerminal[] componentTerminals;
    protected static GameObject halfBridgeTemplate;
    protected static GameObject ui;
    protected static GameObject breadboard;
    protected static GameObject template;
    public void PlaceBetween(BreadboardTerminal from, BreadboardTerminal to) 
    {
        if((to.transform.position - from.transform.position).magnitude >= (componentTerminals[0].transform.position - componentTerminals[1].transform.position).magnitude)
        {
            Vector3 direction = to.transform.position - from.transform.position;
            Vector3 center = (to.transform.position + from.transform.position) / 2;
            center.y = componentHeight;

            Quaternion zAlignment = Quaternion.LookRotation(direction, Vector3.up);
            Quaternion xAlignment = zAlignment * Quaternion.Euler(0, -90, 0);

            this.transform.position = center;
            this.transform.rotation = xAlignment;
            this.transform.localScale *= componentScale;

            // connect terminals bidrectional
            componentTerminals[0].SetConnection(from);
            componentTerminals[1].SetConnection(to);

            GameObject wireA = Instantiate(halfBridgeTemplate, transform);
            GameObject wireB = Instantiate(halfBridgeTemplate, transform);

            HalfBridgeSpline splineA = wireA.GetComponent<HalfBridgeSpline>();
            HalfBridgeSpline splineB = wireB.GetComponent<HalfBridgeSpline>();

            splineA.Point2 = from.transform;
            splineA.Point1 = componentTerminals[0].transform;

            splineB.Point2 = to.transform;
            splineB.Point1 = componentTerminals[1].transform;
        }
        else
        {
            Debug.LogWarning("Vertical Component placement has not been implemented yet");
        }
    }

    public static bool CheckPlacementPossible(List<BreadboardTerminal> terminals)
    {
        return terminals.Count == componentTerminals.Length;
    }

    public static void Spawn(List<BreadboardTerminal> terminals)
    {
        if (template == null) Debug.Log("template null");
        if (breadboard == null) Debug.Log("breadboard null");
        GameObject component = Instantiate(template, breadboard.transform);
        component.GetComponent<ComponentObject<T>>().PlaceBetween(terminals[0], terminals[1]);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
