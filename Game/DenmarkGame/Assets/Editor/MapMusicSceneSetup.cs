using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class MapMusicSceneSetup
{
    static MapMusicSceneSetup()
    {
        EditorApplication.delayCall += Setup;
        EditorSceneManager.sceneOpened += (scene, mode) => Setup();
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Setup;
        };
    }

    [MenuItem("Tools/Game/Set Up Map Music")]
    public static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "FIghtingScene") return;
        Camera camera = null;
        Canvas canvas = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.GetComponent<Camera>() != null) camera = root.GetComponent<Camera>();
            if (root.GetComponent<Canvas>() != null) canvas = root.GetComponent<Canvas>();
        }
        if (camera == null || canvas == null) return;
        bool changed = false;
        FightMusic music = camera.GetComponent<FightMusic>();
        if (music == null) { music = Undo.AddComponent<FightMusic>(camera.gameObject); changed = true; }
        if (music.library == null)
        {
            music.library = AssetDatabase.LoadAssetAtPath<MapMusicLibrary>("Assets/MapMusic.asset");
            changed = true;
        }
        if (music.creditText == null)
        {
            Transform existing = canvas.transform.Find("MusicCredits");
            if (existing != null) music.creditText = existing.GetComponent<TMP_Text>();
            if (music.creditText == null)
            {
                GameObject go = new GameObject("MusicCredits", typeof(RectTransform), typeof(TextMeshProUGUI));
                Undo.RegisterCreatedObjectUndo(go, "Add music credits");
                go.layer = canvas.gameObject.layer;
                RectTransform rect = go.GetComponent<RectTransform>();
                rect.SetParent(canvas.transform, false);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 0);
                rect.anchoredPosition = new Vector2(30, 20);
                rect.sizeDelta = new Vector2(900, 95);
                TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
                text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
                text.fontSize = 26;
                text.alignment = TextAlignmentOptions.Left;
                text.raycastTarget = false;
                text.text = "GTA VI\nChosen by Jonas";
                music.creditText = text;
            }
            changed = true;
        }
        if (music.creditText != null)
        {
            RectTransform rect = music.creditText.rectTransform;
            if (rect.anchorMin != Vector2.zero || rect.anchorMax != Vector2.zero ||
                rect.pivot != Vector2.zero || rect.anchoredPosition != new Vector2(30, 20) ||
                music.creditText.alignment != TextAlignmentOptions.Left)
            {
                Undo.RecordObject(rect, "Anchor music credits bottom left");
                Undo.RecordObject(music.creditText, "Align music credits");
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
                rect.anchoredPosition = new Vector2(30, 20);
                music.creditText.alignment = TextAlignmentOptions.Left;
                changed = true;
            }
        }
        if (changed)
        {
            EditorUtility.SetDirty(music);
            EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
