using System.Collections.Generic;
using Project.Scripts.Terminal;
using UnityEngine;

public abstract class Terminal : MonoBehaviour
{
    
    public abstract List<ComponentTerminal> GetConnectedTo();
}
