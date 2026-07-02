using CircuitSimulator.Unity;
using Project.Scripts.Terminal;
using UnityEngine;

public abstract class TwoTerminalComponent : ComponentBase
{
    [SerializeField] private GameObject firstTerminal;
    [SerializeField] private GameObject secondTerminal;
    
    public void PlaceBetween(BreadboardTerminal from, BreadboardTerminal to) 
    {
        if((to.transform.position - from.transform.position).magnitude >= (firstTerminal.transform.position - secondTerminal.transform.position).magnitude)
        {
            Vector3 direction = to.transform.position - from.transform.position;
            Vector3 center = (to.transform.position + from.transform.position) / 2;
            center.y = 1f;

            Quaternion zAlignment = Quaternion.LookRotation(direction, Vector3.up);
            Quaternion xAlignment = zAlignment * Quaternion.Euler(0, -90, 0);

            transform.position = center;
            transform.rotation = xAlignment;
            transform.localScale *= 1f;

            // connect terminals bidrectional
            // componentTerminals[0].SetConnection(from);
            // componentTerminals[1].SetConnection(to);

            GameObject wireA = Instantiate(halfBridgePrefab, transform);
            GameObject wireB = Instantiate(halfBridgePrefab, transform);

            HalfBridgeSpline splineA = wireA.GetComponent<HalfBridgeSpline>();
            HalfBridgeSpline splineB = wireB.GetComponent<HalfBridgeSpline>();

            splineA.Point2 = from.transform;
            splineA.Point1 = firstTerminal.transform;

            splineB.Point2 = to.transform;
            splineB.Point1 = secondTerminal.transform;
        }
        else
        {
            Debug.LogWarning("Vertical Component placement has not been implemented yet");
        }
    } 
    

    public override CircuitComponent Register(CircuitSimulation simulation)
    {
        return null;
    }
}
