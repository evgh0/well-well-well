using System.Collections.Generic;
using CircuitSimulator.Unity;

namespace Project.Scripts.Terminal
{
    public class ComponentTerminal: global::Terminal
    {
        public ComponentBase BaseComponent { get; set; }
        public CircuitTerminal SimulationTerminal { get; set; }

        public override List<ComponentTerminal> GetConnectedTo()
        {
            throw new System.NotImplementedException();
        }
    }
}