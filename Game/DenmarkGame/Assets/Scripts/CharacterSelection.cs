using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class CharacterSelection : MonoBehaviour
{
    public CharacterRoster roster;
    public Image player1Preview;
    public Image player2Preview;
    public TMP_Text player1Label;
    public TMP_Text player2Label;
    public TMP_Text player1ReadyText;
    public TMP_Text player2ReadyText;
    public Button backButton;
    public string nextScene = "MapSelection";

    public static int Player1Character { get; private set; }
    public static int Player2Character { get; private set; } = 1;


    private readonly int[] choices = { 0, 1 };
    private readonly bool[] hasPreview = { false, false };

    private readonly int[] selectedCharacters = { 0, 1 };
    private readonly bool[] ready = { false, false };

    private readonly SelectionBorder[] highlights = new SelectionBorder[CharacterRoster.CharacterCount + 1];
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
            Image button = FindUI<Image>(i == CharacterRoster.RandomChoice ? "RandomCharButton" : "Character" + (i + 1) + "Button");
            if (button == null || player1Preview == null || player2Preview == null ||
                player1Label == null || player2Label == null)
            {
                Debug.LogError("CharacterSelection: attach this script to Canvas and assign both previews and labels.", this);
                enabled = false;
                return;
            }
            Outline oldBorder = button.GetComponent<Outline>();
            if (oldBorder != null) oldBorder.enabled = false;
            highlights[i] = button.GetComponentInChildren<SelectionBorder>(true);
            CharacterRoster.Character character = roster != null ? roster.Get(i) : null;
            if (character != null && character.icon != null)
            {
                button.sprite = character.icon;
                button.color = Color.white;
                button.type = Image.Type.Simple;
                button.preserveAspect = true;
                TMP_Text number = button.GetComponentInChildren<TMP_Text>(true);
                if (number != null) number.gameObject.SetActive(false);
            }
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

        if (loading) return;

        if (PlayerControls.Escape) { GoBack(); return; }

        // Cancel takes priority, and only unlocks the player who pressed it.
        bool cancelled = false;
        if (PlayerControls.Cancel(0) && ready[0])
        {
            ready[0] = false;
            cancelled = true;
        }
        if (PlayerControls.Cancel(1) && ready[1])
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

        if (PlayerControls.ControllerBack && !ready[0]) { GoBack(); return; }
        if (ready[0] && ready[1])
        {
            // A new press is required: the last selection cannot skip this popup.
            if (Time.frameCount > popupOpenedFrame &&
                PlayerControls.Continue)
            {
                ContinueToMaps();
            }
            return;
        }

        bool left = PlayerControls.Left(activePlayer);
        bool right = PlayerControls.Right(activePlayer);
        bool confirm = PlayerControls.Confirm(activePlayer);

        if (left) Browse(-1);
        if (right) Browse(1);
        bool down = PlayerControls.Random(activePlayer);
        if (down) choices[activePlayer] = CharacterRoster.RandomChoice;
        if (left || right || down || confirm) hasPreview[activePlayer] = true;
        if (confirm && !IsTaken(choices[activePlayer]))
        {
            // Random is resolved only when the fighting scene opens.
            selectedCharacters[activePlayer] = choices[activePlayer];
            ready[activePlayer] = true;
            Player1Character = selectedCharacters[0];
            Player2Character = selectedCharacters[1];
            if (ready[0] && ready[1])
            {
                popupOpenedFrame = Time.frameCount;
                readyPanel.SetActive(true);
            }
            else
            {
                activePlayer = ready[0] ? 1 : 0;
                if (IsTaken(choices[activePlayer])) Browse(1);
            }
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
        SetPreview(player1Preview, first, hasPreview[0]);
        SetPreview(player2Preview, second, hasPreview[1]);
        player1Label.text = "P1" + (!hasPreview[0] ? "" : "\n" + CharacterName(first));
        player2Label.text = "P2" + (!hasPreview[1] ? "" : "\n" + CharacterName(second));
        if (title != null) title.text = ready[0] && ready[1] ? "READY!" : "P" + (activePlayer + 1) + " SELECT";
        for (int i = 0; i < highlights.Length; i++)
        {
            bool firstBorder = hasPreview[0] && choices[0] == i && (ready[0] || activePlayer == 0);
            bool secondBorder = hasPreview[1] && choices[1] == i && (ready[1] || activePlayer == 1);
            if (highlights[i] != null) highlights[i].SetPlayers(firstBorder, secondBorder);
        }
    }

    private bool IsTaken(int choice)
    {
        int other = 1 - activePlayer;
        return choice != CharacterRoster.RandomChoice && ready[other] && selectedCharacters[other] == choice;
    }

    private void Browse(int direction)
    {
        do
        {
            choices[activePlayer] = (choices[activePlayer] + direction + highlights.Length) % highlights.Length;
        } while (IsTaken(choices[activePlayer]));
    }

    private string CharacterName(int choice)
    {
        if (choice == CharacterRoster.RandomChoice) return "RANDOM";
        CharacterRoster.Character character = roster != null ? roster.Get(choice) : null;
        return character != null ? character.displayName : "Character " + (choice + 1);
    }

    private void SetPreview(Image image, int choice, bool visible)
    {
        CharacterRoster.Character character = visible && roster != null ? roster.Get(choice) : null;
        image.sprite = character != null
            ? (character.fullBodyPreview != null ? character.fullBodyPreview : character.idleSprite) : null;
        if (character != null && character.previewIdle != null && character.previewIdle.Length > 0)
            image.sprite = character.previewIdle[Mathf.FloorToInt(Time.time * character.framesPerSecond) % character.previewIdle.Length];
        image.preserveAspect = true;
        image.color = visible && choice == CharacterRoster.RandomChoice ? Color.gray : Color.white;
    }

    private void LateUpdate()
    {
        if (player1Preview != null) SetPreview(player1Preview, choices[0], hasPreview[0]);
        if (player2Preview != null) SetPreview(player2Preview, choices[1], hasPreview[1]);
    }

    public static void ResolveCharactersForFight()
    {
        int first = Player1Character;
        int second = Player2Character;
        if (first == CharacterRoster.RandomChoice) first = RandomOtherThan(second);
        if (second == CharacterRoster.RandomChoice || second == first) second = RandomOtherThan(first);
        Player1Character = first;
        Player2Character = second;
    }

    private static int RandomOtherThan(int excluded)
    {
        if (excluded < 0 || excluded >= CharacterRoster.CharacterCount)
            return Random.Range(0, CharacterRoster.CharacterCount);
        int result = Random.Range(0, CharacterRoster.CharacterCount - 1);
        return result >= excluded ? result + 1 : result;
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
        // Keep Random hidden until the fight.
        Player1Character = selectedCharacters[0];
        Player2Character = selectedCharacters[1];
        loading = true;
        SceneManager.LoadScene(nextScene);
    }
}
