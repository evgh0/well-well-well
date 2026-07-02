using UnityEngine;

namespace Project.Scripts.Terminal
{
    public interface ITerminalContainer
    {
        bool TryGetTerminal(
            Ray worldRay,
            Vector3 worldHitPoint,
            out global::BreadboardTerminal terminal);
    }
}
