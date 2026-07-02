using UnityEngine;

public class Diode : ComponentObject<Diode>
{
    [SerializeField] private GameObject inspectorTemplate;
    [SerializeField] private ComponentTerminal[] inspectorComponentTerminals;
    [SerializeField] private GameObject inspectorHalfBridgeTemplate;

    public override ComponentType Type => ComponentType.Diode;

    public override GameObject SpawnPrefab => inspectorTemplate;

    void Awake()
    {
        ConfigureComponent(inspectorComponentTerminals, inspectorHalfBridgeTemplate);
    }
}
