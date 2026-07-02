using UnityEngine;

public class Inductor : ComponentObject<Inductor>
{
    [SerializeField] private GameObject inspectorTemplate;
    [SerializeField] private ComponentTerminal[] inspectorComponentTerminals;
    [SerializeField] private GameObject inspectorHalfBridgeTemplate;

    public override ComponentType Type => ComponentType.Inductor;

    public override GameObject SpawnPrefab => inspectorTemplate;

    void Awake()
    {
        ConfigureComponent(inspectorComponentTerminals, inspectorHalfBridgeTemplate);
    }
}
