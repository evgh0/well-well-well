using UnityEngine;

public class LED : ComponentObject<LED>
{
    [SerializeField] private GameObject inspectorTemplate;
    [SerializeField] private ComponentTerminal[] inspectorComponentTerminals;
    [SerializeField] private GameObject inspectorHalfBridgeTemplate;

    public override ComponentType Type => ComponentType.LED;

    public override GameObject SpawnPrefab => inspectorTemplate;

    void Awake()
    {
        ConfigureComponent(inspectorComponentTerminals, inspectorHalfBridgeTemplate);
    }
}
