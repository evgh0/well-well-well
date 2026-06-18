using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;


public static class SetupSockets
{
    // Name of the attach-point-child.
    private const string AttachPointName = "AttachPoint";

    [MenuItem("Tools/Setup Socket")]
    private static void SetupSocketsForSelection()
    {
        GameObject[] selectedObjects = Selection.gameObjects;

        if (selectedObjects.Length <= 1)
        {
            Debug.LogWarning("Not enough objects for the setup");
            return;
        }
        GameObject master = selectedObjects[0];
        if (master.GetComponent<BoxCollider>() == null || master.GetComponent<XRSocketInteractor>() == null)
        {
            Debug.LogWarning("Master is no Master");
            return;
        }

        int successCount = 0;

        for(int i = 1; i < selectedObjects.Length; i++)
        {
            GameObject target = selectedObjects[i];

            if(CopySocketSetup(master, target))
            {
                successCount++;
            }
        }
        Debug.Log($"Setup Socket: Master '{master.name}' -> {successCount} von " +
                  $"{selectedObjects.Length - 1} Zielobjekten kopiert.");

    }

    private static bool CopySocketSetup(GameObject master, GameObject target)
    {
        if (target == null || master == null)
        {
            return false;
        }

        //Adding the components from master to target:

        //BoxCollider:
        BoxCollider masterCollider = master.GetComponent<BoxCollider>();
        BoxCollider targetCollider = target.AddComponent<BoxCollider>();
        CopyComponentValues(masterCollider, targetCollider);

        //XR-Socket:
        XRSocketInteractor masterSocket = master.GetComponent<XRSocketInteractor>();
        XRSocketInteractor targetSocket = target.AddComponent<XRSocketInteractor>();
        CopyComponentValues(masterSocket, targetSocket);

        //creating the child, setting it as Attach transform:
        GameObject attachPoint = new GameObject(AttachPointName);
        Transform attachPointT = attachPoint.transform;
        attachPointT.SetParent(target.transform);

        attachPointT.localPosition = Vector3.zero;
        attachPointT.localRotation = Quaternion.identity;
        attachPointT.localScale = Vector3.one;

        targetSocket.attachTransform = attachPointT;

        //markiert die objekte als verändert
        EditorUtility.SetDirty(targetCollider);
        EditorUtility.SetDirty(targetSocket);
        EditorUtility.SetDirty(target);

        return true;

    }


    // Generische Hilfsfunktion: kopiert ALLE Felder einer Komponente von
    // "source" auf "destination"
    private static void CopyComponentValues(Component source, Component destination)
    {
        if (source == null || destination == null)
        {
            return;
        }

        ComponentUtility.CopyComponent(source);
        ComponentUtility.PasteComponentValues(destination);
    }
}