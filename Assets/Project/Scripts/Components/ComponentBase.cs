using CircuitSimulator.Unity;
using UnityEngine;

public abstract class ComponentBase : MonoBehaviour
{
    [SerializeField] protected GameObject halfBridgePrefab;
    public abstract CircuitComponent Register(CircuitSimulation simulation);
}
