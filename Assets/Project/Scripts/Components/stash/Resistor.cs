using UnityEngine;

public class Resistor : ComponentObject<Resistor>
{
    [SerializeField] private GameObject inspectorTemplate;
    [SerializeField] private ComponentTerminal[] inspectorComponentTerminals;
    [SerializeField] private GameObject inspectorHalfBridgeTemplate;

    public override ComponentType Type => ComponentType.Resistor;

    public override GameObject SpawnPrefab => inspectorTemplate;

    void Awake()
    {
        ConfigureComponent(inspectorComponentTerminals, inspectorHalfBridgeTemplate);
    }
}
