using UnityEngine;
using UnityEditor;
using System;
using System.Collections.Generic;

public static class CrossProjectCopier
{
    private const string ComponentMenuRoot = "CONTEXT/Component/Cross-Project Copier/";

    // Data Structures
    [Serializable]
    private class ComponentDataWrapper
    {
        public string typeName;
        public string componentJSON;
    }

    [Serializable]
    private class MultiComponentWrapper
    {
        public ComponentDataWrapper[] components;
    }

    // Copy Functions

    // Copy Component Single 
    [MenuItem(ComponentMenuRoot + "Copy This Component", false, 21)]
    private static void CopySingleComponent(MenuCommand command)
    {
        Component targetComponent = command.context as Component;
        if (targetComponent != null)
        {
            CopyToClipboard(new Component[] { targetComponent });
            Debug.Log($"[Cross-Project Copier] Copied {targetComponent.GetType().Name}.");
        }
    }

    // Copy Component All 
    [MenuItem(ComponentMenuRoot + "Copy All Components", false, 22)]
    private static void CopyAllComponents(MenuCommand command)
    {
        GameObject targetGO = GetTargetGameObject(command);
        if (targetGO == null) return;

        Component[] allComponents = targetGO.GetComponents<Component>();
        CopyToClipboard(allComponents);
        Debug.Log($"[Cross-Project Copier] Copied {allComponents.Length} components from {targetGO.name}.");
    }

    // Core Copy Logic
    private static void CopyToClipboard(Component[] components)
    {
        List<ComponentDataWrapper> wrappers = new List<ComponentDataWrapper>();
        foreach (Component comp in components)
        {
            if (comp == null) continue; 
            
            wrappers.Add(new ComponentDataWrapper
            {
                typeName = comp.GetType().AssemblyQualifiedName,
                componentJSON = EditorJsonUtility.ToJson(comp)
            });
        }

        MultiComponentWrapper multiWrapper = new MultiComponentWrapper { components = wrappers.ToArray() };
        GUIUtility.systemCopyBuffer = JsonUtility.ToJson(multiWrapper);
    }

    // Paste Functions

    // Paste Component Single 
    [MenuItem(ComponentMenuRoot + "Paste This Component(s)", false, 23)]
    private static void PasteComponentFromInspector(MenuCommand command)
    {
        Component clickedComponent = command.context as Component;
        if (clickedComponent != null) PasteToGameObject(clickedComponent.gameObject);
    }

    // Paste Component All 
    [MenuItem(ComponentMenuRoot + "Paste All Components", false, 24)]
    private static void PasteComponentFromHierarchy(MenuCommand command)
    {
        GameObject targetGO = GetTargetGameObject(command);
        if (targetGO != null) PasteToGameObject(targetGO);
    }

    [MenuItem(ComponentMenuRoot + "Copy All Components", true, 22)]
    [MenuItem(ComponentMenuRoot + "Copy This Component", true, 21)]
    [MenuItem(ComponentMenuRoot + "Paste This Component(s)", true, 23)]
    private static bool ValidateTargetAvailable(MenuCommand command)
    {
        return GetTargetGameObject(command) != null;
    }

    [MenuItem(ComponentMenuRoot + "Paste All Components", true, 24)]
    private static bool ValidatePasteAll(MenuCommand command)
    {
        return GetTargetGameObject(command) != null && TryGetClipboardPayload(out _);
    }

    // Core Paste Logic 
    private static void PasteToGameObject(GameObject targetGameObject)
    {
        try
        {
            if (!TryGetClipboardPayload(out MultiComponentWrapper multiWrapper)) return;

            Undo.RegisterFullObjectHierarchyUndo(targetGameObject, "Paste Cross-Project Component(s)");

            int pastedCount = 0;
            foreach (var wrapper in multiWrapper.components)
            {
                Type componentType = Type.GetType(wrapper.typeName);
                if (componentType == null)
                {
                    Debug.LogWarning($"[Cross-Project Copier] Skipping '{wrapper.typeName}' (Script not found in this project).");
                    continue;
                }

                Component targetComp = targetGameObject.GetComponent(componentType);
                if (targetComp == null) targetComp = targetGameObject.AddComponent(componentType);

                EditorJsonUtility.FromJsonOverwrite(wrapper.componentJSON, targetComp);
                pastedCount++;
            }

            Debug.Log($"[Cross-Project Copier] Successfully pasted {pastedCount} component(s) onto {targetGameObject.name}.");
        }
        catch (Exception e)
        {
            Debug.LogError($"[Cross-Project Copier] Failed to paste. Error: {e.Message}");
        }
    }

    // Get Target GameObject
    private static GameObject GetTargetGameObject(MenuCommand command)
    {
        if (command != null)
        {
            if (command.context is GameObject contextGO) return contextGO;
            if (command.context is Component contextComponent) return contextComponent.gameObject;
        }

        return Selection.activeGameObject;
    }

    // Get Clipboard Payload
    private static bool TryGetClipboardPayload(out MultiComponentWrapper multiWrapper)
    {
        multiWrapper = null;
        string clipboard = GUIUtility.systemCopyBuffer;
        if (string.IsNullOrEmpty(clipboard)) return false;

        try
        {
            multiWrapper = JsonUtility.FromJson<MultiComponentWrapper>(clipboard);
            return multiWrapper != null && multiWrapper.components != null;
        }
        catch
        {
            return false;
        }
    }
}