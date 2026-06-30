using System.Collections.Generic;
using UnityEngine;

public class ComponentManager : MonoBehaviour
{
    [SerializeField] private GameObject resistorTemplate;
    [SerializeField] private GameObject diodeTemplate;
    [SerializeField] private GameObject capacitorTemplate;
    [SerializeField] private GameObject inductorTemplate;
    [SerializeField] private GameObject ledTemplate;
    [SerializeField] private GameObject wireTemplate;
    [SerializeField] private GameObject breadboard;
    [SerializeField] protected float componentScalingFactor;  // to keep the original scaling set this to 1/<breadboard-scale>

    private List<BreadboardTerminal> boardContacts;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        boardContacts = new List<BreadboardTerminal>();

        Transform board = breadboard.transform.Find("contacts");
        
        foreach (Transform row in board)
        {
            foreach (Transform contact in row)
            {
                boardContacts.Add(contact.GetComponent<BreadboardTerminal>());
            }
            
        }

    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
