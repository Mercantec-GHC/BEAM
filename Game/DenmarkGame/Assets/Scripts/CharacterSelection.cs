using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class CharacterSelection : MonoBehaviour
{
    public Image player1Preview;
    public Image player2Preview;
    public TMP_Text player1Label;
    public TMP_Text player2Label;
    public TMP_Text player1ReadyText;
    public TMP_Text player2ReadyText;
    public Button backButton;
    public string nextScene = "MapSelection";

    public static int Player1Character { get; private set; }
    public static int Player2Character { get; private set; }
    public static bool UseAlternatePlayer2Color => Player1Character == Player2Character;

    private readonly int[] choices = { 0, 1 };
    private readonly bool[] hasPreview = { false, false };
    private readonly Color[] previewColors = { Color.white, Color.white };
    private readonly int[] selectedCharacters = { 0, 1 };
    private readonly bool[] ready = { false, false };
    private readonly Color[] colors = { Color.green, Color.red };
    private readonly Outline[] highlights = new Outline[3];
    private TMP_Text title;
    public GameObject readyPanel;
    private int activePlayer;
    private int popupOpenedFrame;
    private bool loading;

    private T FindUI<T>(string objectName) where T : Component
    {
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
            if (child.name == objectName)
                return child.GetComponent<T>();
        return null;
    }

    private void Start()
    {
        if (player1Preview == null) player1Preview = FindUI<Image>("Player1Preview");
        if (player2Preview == null) player2Preview = FindUI<Image>("Player2Preview");
        if (player1Label == null) player1Label = FindUI<TMP_Text>("Player1Text");
        if (player2Label == null) player2Label = FindUI<TMP_Text>("Player2Text");
        title = FindUI<TMP_Text>("SelectTitle");

        for (int i = 0; i < highlights.Length; i++)
        {
            Image button = FindUI<Image>(i == 2 ? "RandomCharButton" : "Character" + (i + 1) + "Button");
            if (button == null || player1Preview == null || player2Preview == null ||
                player1Label == null || player2Label == null)
            {
                Debug.LogError("CharacterSelection: attach this script to Canvas and assign both previews and labels.", this);
                enabled = false;
                return;
            }
            highlights[i] = button.GetComponent<Outline>();
            if (highlights[i] == null) highlights[i] = button.gameObject.AddComponent<Outline>();
            highlights[i].effectDistance = new Vector2(6, -6);
            highlights[i].useGraphicAlpha = false;
            // Keyboard selection is handled here, rather than by EventSystem navigation.
            Button uiButton = button.GetComponent<Button>();
            if (uiButton != null)
            {
                uiButton.navigation = new Navigation { mode = Navigation.Mode.None };
                uiButton.transition = Selectable.Transition.None;
            }
        }

        if (readyPanel == null)
        {
            Debug.LogError("Assign the Ready Panel on Canvas's CharacterSelection component.", this);
            enabled = false;
            return;
        }
        readyPanel.SetActive(false);
        if (backButton != null) backButton.onClick.AddListener(GoBack);
        RefreshUI();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || loading) return;

        if (keyboard.escapeKey.wasPressedThisFrame) { GoBack(); return; }

        // Cancel takes priority, and only unlocks the player who pressed it.
        bool cancelled = false;
        if (keyboard.wKey.wasPressedThisFrame && ready[0])
        {
            ready[0] = false;
            cancelled = true;
        }
        if (keyboard.upArrowKey.wasPressedThisFrame && ready[1])
        {
            ready[1] = false;
            cancelled = true;
        }
        if (cancelled)
        {
            readyPanel.SetActive(false);
            activePlayer = ready[0] ? 1 : 0;
            RefreshUI();
            return;
        }

        if (ready[0] && ready[1])
        {
            // A new press is required: the last selection cannot skip this popup.
            if (Time.frameCount > popupOpenedFrame &&
                (keyboard.digit1Key.wasPressedThisFrame || keyboard.digit2Key.wasPressedThisFrame))
            {
                ContinueToMaps();
            }
            return;
        }

        bool left = activePlayer == 0 ? keyboard.aKey.wasPressedThisFrame : keyboard.leftArrowKey.wasPressedThisFrame;
        bool right = activePlayer == 0 ? keyboard.dKey.wasPressedThisFrame : keyboard.rightArrowKey.wasPressedThisFrame;
        bool confirm = activePlayer == 0 ? keyboard.digit1Key.wasPressedThisFrame : keyboard.digit2Key.wasPressedThisFrame;

        if (left) choices[activePlayer] = (choices[activePlayer] + 2) % 3;
        if (right) choices[activePlayer] = (choices[activePlayer] + 1) % 3;
        bool down = activePlayer == 0 ? keyboard.sKey.wasPressedThisFrame : keyboard.downArrowKey.wasPressedThisFrame;
        if (down) choices[activePlayer] = 2;
        if (left || right || down || confirm)
        {
            hasPreview[activePlayer] = true;
            int choice = choices[activePlayer];
            Color previewColor = choice == 2 ? Color.gray : colors[choice];
            if (activePlayer == 1 && choice < 2 && hasPreview[0] && choices[0] == choice)
                previewColor = Color.Lerp(previewColor, Color.white, 0.6f);
            previewColors[activePlayer] = previewColor;
        }
        if (confirm)
        {
            selectedCharacters[activePlayer] = choices[activePlayer] == 2
                ? Random.Range(0, 2) : choices[activePlayer];
            ready[activePlayer] = true;
            Player1Character = selectedCharacters[0];
            Player2Character = selectedCharacters[1];
            if (ready[0] && ready[1])
            {
                popupOpenedFrame = Time.frameCount;
                readyPanel.SetActive(true);
            }
            else activePlayer = ready[0] ? 1 : 0;
        }
        RefreshUI();
    }

    private void RefreshUI()
    {
        // Text content and appearance are authored in the scene.
        if (player1ReadyText != null) player1ReadyText.gameObject.SetActive(ready[0]);
        if (player2ReadyText != null) player2ReadyText.gameObject.SetActive(ready[1]);
        int first = choices[0];
        int second = choices[1];
        // Each preview changes only when that player browses or confirms.
        player1Preview.color = previewColors[0];
        player2Preview.color = previewColors[1];
        string firstName = !hasPreview[0] ? "" : first == 2 ? "RANDOM" : "Character " + (first + 1);
        string secondName = !hasPreview[1] ? "" : second == 2 ? "RANDOM" : "Character " + (second + 1);
        player1Label.text = "P1" + (firstName == "" ? "" : "\n" + firstName);
        player2Label.text = "P2" + (secondName == "" ? "" : "\n" + secondName);
        if (title != null) title.text = ready[0] && ready[1] ? "READY!" : "P" + (activePlayer + 1) + " SELECT";
        for (int i = 0; i < highlights.Length; i++)
        {
            highlights[i].enabled = !(ready[0] && ready[1]) && hasPreview[activePlayer] && choices[activePlayer] == i;
            highlights[i].effectColor = activePlayer == 0 ? Color.yellow : Color.cyan;
        }
    }

    public void GoBack()
    {
        if (loading) return;
        if (!Application.CanStreamedLevelBeLoaded("IntroScene")) return;
        loading = true;
        SceneManager.LoadScene("IntroScene");
    }

    private void ContinueToMaps()
    {
        if (!Application.CanStreamedLevelBeLoaded(nextScene))
        {
            Debug.LogWarning("Create the " + nextScene + " scene and add it to File > Build Profiles > Scene List.", this);
            return;
        }
        // Use the resolved characters, keeping Random hidden until the fight.
        Player1Character = selectedCharacters[0];
        Player2Character = selectedCharacters[1];
        loading = true;
        SceneManager.LoadScene(nextScene);
    }
}