using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Repairs the open scene in Edit Mode, so an older open scene cannot lose the new children.
[InitializeOnLoad]
public static class SelectionBorderSceneRepair
{
    static SelectionBorderSceneRepair()
    {
        EditorApplication.delayCall += RepairOpenScenes;
        EditorSceneManager.sceneOpened += OnSceneOpened;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    private static void OnSceneOpened(Scene scene, OpenSceneMode mode) { RepairOpenScenes(); }
    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += RepairOpenScenes;
    }

    [MenuItem("Tools/Game/Repair Selection Borders")]
    public static void RepairOpenScenes()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded || (scene.name != "CharacterSelection" && scene.name != "MapSelection")) continue;
            bool changed = false;
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                bool characterButton = button.name == "RandomCharButton" ||
                    System.Text.RegularExpressions.Regex.IsMatch(button.name, "^Character[1-4]Button$");
                bool mapButton = button.name == "RandomizerButton" ||
                    System.Text.RegularExpressions.Regex.IsMatch(button.name, "^Map[1-4]Button$");
                if (!characterButton && !mapButton) continue;
                if (button.GetComponentInChildren<SelectionBorder>(true) != null) continue;
                GameObject child = new GameObject("SelectionBorder", typeof(RectTransform), typeof(CanvasRenderer), typeof(SelectionBorder));
                Undo.RegisterCreatedObjectUndo(child, "Add selection border");
                child.layer = button.gameObject.layer;
                RectTransform rect = child.GetComponent<RectTransform>();
                rect.SetParent(button.transform, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                SelectionBorder border = child.GetComponent<SelectionBorder>();
                border.raycastTarget = false;
                border.maskable = false;
                Outline oldBorder = button.GetComponent<Outline>();
                if (oldBorder != null) oldBorder.enabled = false;
                changed = true;
            }
            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                Debug.Log("Selection borders restored in " + scene.name + ". Save the scene to keep them.");
            }
        }
    }
}
