using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Keep the panel in the scene even if Unity still has an older scene open during a script reload.
[InitializeOnLoad]
public static class VictoryPanelSceneSetup
{
    static VictoryPanelSceneSetup()
    {
        EditorApplication.delayCall += Setup;
        EditorSceneManager.sceneOpened += (scene, mode) => Setup();
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Setup;
        };
    }

    [MenuItem("Tools/Game/Set Up Victory Panel")]
    public static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "FIghtingScene") return;
        Canvas canvas = null;
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.GetComponent<Canvas>() != null) canvas = root.GetComponent<Canvas>();
        if (canvas == null) return;
        FightResult result = canvas.GetComponent<FightResult>();
        if (result != null && result.victoryPanel != null) { EnsureTimer(result, canvas); return; }
        if (result == null) result = Undo.AddComponent<FightResult>(canvas.gameObject);
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Player1") result.player1 = root.GetComponent<PlayerHealth>();
            if (root.name == "Player2") result.player2 = root.GetComponent<PlayerHealth>();
        }
        result.roster = AssetDatabase.LoadAssetAtPath<CharacterRoster>("Assets/CharacterRoster.asset");
        RectTransform panel = Rect("VictoryPanel", canvas.transform, Vector2.zero, new Vector2(1200, 700));
        Image background = panel.gameObject.AddComponent<Image>();
        background.color = new Color(0.06f, 0.06f, 0.09f, 0.97f);
        result.victoryPanel = panel.gameObject;
        result.winnerText = Label("WinnerText", panel, "VICTORY!", new Vector2(0, 250), new Vector2(1100, 140), 55);
        RectTransform portrait = Rect("WinnerCharacter", panel, new Vector2(-390, -40), new Vector2(260, 400));
        result.winnerImage = portrait.gameObject.AddComponent<Image>();
        result.winnerImage.preserveAspect = true;
        result.winnerImage.raycastTarget = false;
        result.playAgainButton = Button("PlayAgainButton", panel, "PLAY AGAIN", 70);
        result.charactersButton = Button("CharactersButton", panel, "CHARACTER SELECTION", -80);
        result.introButton = Button("IntroButton", panel, "INTRO SCREEN", -230);
        EnsureTimer(result, canvas);
        panel.gameObject.SetActive(false);
        EditorUtility.SetDirty(result);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("VictoryPanel added under Canvas. Save the fighting scene to keep it.");
    }

    private static void EnsureTimer(FightResult result, Canvas canvas)
    {
        if (result.timerText != null) return;
        Transform existing = canvas.transform.Find("RoundTimer");
        result.timerText = existing != null ? existing.GetComponent<TMP_Text>() : null;
        if (result.timerText == null)
        {
            result.timerText = Label("RoundTimer", canvas.transform, "60", Vector2.zero, new Vector2(260, 100), 70);
            RectTransform rect = result.timerText.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1);
            rect.anchoredPosition = new Vector2(0, -80);
        }
        EditorUtility.SetDirty(result);
        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Set up victory panel");
        go.layer = parent.gameObject.layer;
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static TMP_Text Label(string name, Transform parent, string text, Vector2 position, Vector2 size, float fontSize)
    {
        TextMeshProUGUI label = Rect(name, parent, position, size).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        label.text = text;
        label.fontSize = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    private static Button Button(string name, Transform parent, string text, float y)
    {
        RectTransform rect = Rect(name, parent, new Vector2(160, y), new Vector2(700, 105));
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(0.22f, 0.22f, 0.26f);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        Label("Text", rect, text, Vector2.zero, new Vector2(680, 100), 40);
        return button;
    }
}
