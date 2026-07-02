using System.Collections.Generic;
using CircuitSimulator.Unity;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

public class CircuitController : MonoBehaviour
{
    [SerializeField] private GameObject resistorPrefab;
    [SerializeField] private GameObject acPowerSupplyPrefab;

    [SerializeField] private CircuitSimulation simulation;
    
    private Dictionary<ComponentType, GameObject> prefabTranslationTable = new Dictionary<ComponentType, GameObject>();

    public void SpawnTwoTerminalComponent(ComponentType type, BreadboardTerminal from, BreadboardTerminal to)
    {
        //GameObject prefab = TryResolvePrefabFromType(type);
        var prefab = resistorPrefab;
        GameObject gameObject = Instantiate(prefab); 
        var component = gameObject.GetComponent<TwoTerminalComponent>();
        component.PlaceBetween(from, to);
        
        var twoTerminalCircuitComponent = component.Register(simulation) as TwoTerminalCircuitComponent;
        if (twoTerminalCircuitComponent == null)
        {
            Debug.LogError($"Cannot register two-terminal component {type}");
            return;
        }

        foreach (var terminal in from.GetConnectedTo())
        {
            simulation.Connect(terminal.SimulationTerminal, twoTerminalCircuitComponent.Positive);
        }

        foreach (var terminal in to.GetConnectedTo())
        {
            simulation.Connect(terminal.SimulationTerminal, twoTerminalCircuitComponent.Negative);
        }

    }


    private GameObject TryResolvePrefabFromType(ComponentType type)
    {
        return prefabTranslationTable.GetValueOrDefault(type);
    }

}
