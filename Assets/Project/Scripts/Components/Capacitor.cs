using UnityEngine;

public class Capacitor : ComponentObject<Capacitor>
{
    [SerializeField] private GameObject inspectorTemplate;
    [SerializeField] private ComponentTerminal[] inspectorComponentTerminals;
    [SerializeField] private GameObject inspectorHalfBridgeTemplate;

    void Awake()
    {
        template = inspectorTemplate;
        componentTerminals = inspectorComponentTerminals;
        ui = GameObject.FindGameObjectWithTag("component-list");
        breadboard = GameObject.FindGameObjectWithTag("breadboard");
        halfBridgeTemplate = inspectorHalfBridgeTemplate;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
