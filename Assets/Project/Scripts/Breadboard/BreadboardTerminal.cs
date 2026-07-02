using System.Collections.Generic;
using Project.Scripts.Terminal;
using UnityEngine;

public class BreadboardTerminal : Terminal
{
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Material hoverMaterial;
    [SerializeField] private Material selectedMaterial;

    private Material normalMaterial;
    private bool isHovered;
    private bool isSelected;

    private void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponentInChildren<Renderer>();

        if (targetRenderer != null)
            normalMaterial = targetRenderer.sharedMaterial;

        UpdateVisual();
    }

    public void SetHovered(bool hovered)
    {
        isHovered = hovered;
        UpdateVisual();
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (targetRenderer == null)
            return;

        targetRenderer.sharedMaterial = GetVisualMaterial();
        targetRenderer.enabled = isHovered || isSelected;
    }

    private Material GetVisualMaterial()
    {
        if (isSelected && selectedMaterial != null)
            return selectedMaterial;

        if (isHovered && hoverMaterial != null)
            return hoverMaterial;

        return normalMaterial;
    }

    public override List<ComponentTerminal> GetConnectedTo()
    {
        return new List<ComponentTerminal>();
    }
}
