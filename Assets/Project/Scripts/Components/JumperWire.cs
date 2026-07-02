using System;
using System.Collections.Generic;
using UnityEngine;

public class JumperWire : ComponentObject<JumperWire>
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

    public static new Boolean CheckPlacementPossible(List<BreadboardTerminal> terminals)
    {
        return terminals.Count >= 2;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

}
