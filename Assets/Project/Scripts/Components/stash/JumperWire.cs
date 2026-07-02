using UnityEngine;

public class JumperWire : ComponentObject<JumperWire>
{
    [SerializeField] private GameObject inspectorTemplate;
    [SerializeField] private ComponentTerminal[] inspectorComponentTerminals;
    [SerializeField] private GameObject inspectorHalfBridgeTemplate;

    public override ComponentType Type => ComponentType.Jumper_Wire;

    public override GameObject SpawnPrefab => inspectorTemplate;

    void Awake()
    {
        ConfigureComponent(inspectorComponentTerminals, inspectorHalfBridgeTemplate);
    }
}
