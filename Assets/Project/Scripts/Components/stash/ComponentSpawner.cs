using System;
using System.Collections.Generic;
using UnityEngine;

public class ComponentSpawner : MonoBehaviour
{
    [Serializable]
    private class ComponentPrefabEntry
    {
        public ComponentType type;
        public GameObject prefab;
        [Min(1)] public int requiredTerminalCount;
    }

    [SerializeField] private Transform componentParent;
    [SerializeField] private ComponentPrefabEntry[] componentPrefabs;

    private readonly Dictionary<ComponentType, ComponentPrefabEntry> prefabByType =
        new Dictionary<ComponentType, ComponentPrefabEntry>();

    private bool hasBuiltCatalog;

    public bool CanSpawnType(ComponentType type)
    {
        EnsureCatalog();
        return prefabByType.ContainsKey(type);
    }

    public int GetRequiredTerminalCount(ComponentType type)
    {
        EnsureCatalog();

        if (prefabByType.TryGetValue(type, out ComponentPrefabEntry entry))
            return GetRequiredTerminalCount(entry);

        return GetDefaultRequiredTerminalCount(type);
    }

    public bool IsReadyToSpawn(
        ComponentType type,
        IReadOnlyList<BreadboardTerminal> terminals)
    {
        if (terminals == null || !CanSpawnType(type))
            return false;

        return terminals.Count >= GetRequiredTerminalCount(type);
    }

    public bool TrySpawn(
        ComponentType type,
        IReadOnlyList<BreadboardTerminal> terminals,
        out ComponentObject spawnedComponent)
    {
        spawnedComponent = null;
        EnsureCatalog();

        if (!prefabByType.TryGetValue(type, out ComponentPrefabEntry entry))
        {
            Debug.LogWarning($"No prefab registered for component type {type}.");
            return false;
        }

        int requiredTerminalCount = GetRequiredTerminalCount(entry);
        if (terminals == null || terminals.Count < requiredTerminalCount)
        {
            Debug.LogWarning($"{type} needs {requiredTerminalCount} terminals to spawn.");
            return false;
        }

        GameObject instance = Instantiate(entry.prefab, ResolveComponentParent());
        spawnedComponent = instance.GetComponent<ComponentObject>();

        if (spawnedComponent == null)
        {
            Debug.LogWarning($"{entry.prefab.name} does not have a ComponentObject.");
            Destroy(instance);
            return false;
        }

        if (spawnedComponent.PlaceOn(terminals))
            return true;

        Destroy(instance);
        spawnedComponent = null;
        return false;
    }

    private void EnsureCatalog()
    {
        if (hasBuiltCatalog)
            return;

        prefabByType.Clear();
        RegisterInspectorPrefabs();
        RegisterSceneDefinitions();
        hasBuiltCatalog = true;
    }

    private void RegisterInspectorPrefabs()
    {
        if (componentPrefabs == null)
            return;

        foreach (ComponentPrefabEntry entry in componentPrefabs)
        {
            if (entry == null || entry.prefab == null)
                continue;

            RegisterPrefab(entry.type, entry.prefab, entry.requiredTerminalCount);
        }
    }

    private void RegisterSceneDefinitions()
    {
        ComponentObject[] definitions = FindObjectsOfType<ComponentObject>(true);

        foreach (ComponentObject definition in definitions)
        {
            if (definition == null || definition.SpawnPrefab == null)
                continue;

            RegisterPrefab(
                definition.Type,
                definition.SpawnPrefab,
                definition.RequiredTerminalCount);
        }
    }

    private void RegisterPrefab(
        ComponentType type,
        GameObject prefab,
        int requiredTerminalCount)
    {
        if (prefab == null || prefabByType.ContainsKey(type))
            return;

        prefabByType.Add(
            type,
            new ComponentPrefabEntry
            {
                type = type,
                prefab = prefab,
                requiredTerminalCount = requiredTerminalCount
            });
    }

    private int GetRequiredTerminalCount(ComponentPrefabEntry entry)
    {
        if (entry.requiredTerminalCount > 0)
            return entry.requiredTerminalCount;

        return GetDefaultRequiredTerminalCount(entry.type);
    }

    private static int GetDefaultRequiredTerminalCount(ComponentType type)
    {
        if (type == ComponentType.Jumper_Wire)
            return 2;

        return Mathf.Max(1, type.ToPinAmount());
    }

    private Transform ResolveComponentParent()
    {
        if (componentParent != null)
            return componentParent;

        GameObject breadboard = GameObject.FindGameObjectWithTag("breadboard");
        if (breadboard != null)
        {
            componentParent = breadboard.transform;
            return componentParent;
        }

        return transform;
    }
}
