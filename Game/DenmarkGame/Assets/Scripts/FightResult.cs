using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(200)]
public class FightResult : MonoBehaviour
{
    public PlayerHealth player1;
    public PlayerHealth player2;
    public CharacterRoster roster;
    public GameObject victoryPanel;
    public TMP_Text winnerText;
    public Image winnerImage;
    public Button playAgainButton;
    public Button charactersButton;
    public Button introButton;
    public TMP_Text timerText;
    [Min(1)] public float roundDuration = 60;
    private bool finished;
    private bool shown;
    private bool loading;
    private float showAt;
    private int shownFrame;
    private int selected;
    private int winnerCharacter;
    private int winnerPlayer;
    private bool winnerChoosing;
    private Button[] buttons;
    private float remainingTime;
    private bool tied;
    public bool IsFinished => finished;

    private void Start()
    {
        remainingTime = Mathf.Max(1, roundDuration);
        UpdateTimer();
        buttons = new[] { playAgainButton, charactersButton, introButton };
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (playAgainButton != null) playAgainButton.onClick.AddListener(PlayAgain);
        if (charactersButton != null) charactersButton.onClick.AddListener(CharacterMenu);
        if (introButton != null) introButton.onClick.AddListener(Intro);
        foreach (Button button in buttons)
            if (button != null)
            {
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.transition = Selectable.Transition.None;
                // A shared mouse or EventSystem submit cannot identify the winning player.
                button.interactable = false;
                foreach (Graphic graphic in button.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
            }
    }

    private void LateUpdate()
    {
        if (player1 == null || player2 == null || loading) return;
        if (!finished)
        {
            // A knockout already landed this frame takes priority over the clock.
            if (player1.IsDead || player2.IsDead) EndRound(false);
            else
            {
                remainingTime = Mathf.Max(0, remainingTime - Time.deltaTime);
                UpdateTimer();
                if (remainingTime <= 0) EndRound(true);
            }
        }
        if (!finished) return;
        if (!shown && Time.time >= showAt)
        {
            shown = true;
            shownFrame = Time.frameCount;
            if (victoryPanel != null) victoryPanel.SetActive(true);
            Highlight();
        }
        if (!shown) return;
        AnimateWinner();
        if (Time.frameCount <= shownFrame) return;
        bool up = tied ? Previous(0) || Previous(1) : Previous(winnerPlayer);
        bool down = tied ? Next(0) || Next(1) : Next(winnerPlayer);
        bool confirm = tied ? PlayerControls.Confirm(0) || PlayerControls.Confirm(1) : PlayerControls.Confirm(winnerPlayer);
        if (up && !down) { selected = (selected + 2) % 3; Highlight(); }
        if (down && !up) { selected = (selected + 1) % 3; Highlight(); }
        if (confirm && buttons[selected] != null)
        {
            winnerChoosing = true;
            buttons[selected].onClick.Invoke();
            winnerChoosing = false;
        }
    }

    private static bool Previous(int player) { return PlayerControls.Up(player) || PlayerControls.Left(player); }
    private static bool Next(int player) { return PlayerControls.Down(player) || PlayerControls.Right(player); }

    private void UpdateTimer()
    {
        int seconds = Mathf.CeilToInt(remainingTime);
        if (timerText != null) timerText.text = seconds.ToString();
    }

    private void EndRound(bool timedOut)
    {
        finished = true;
        if (timedOut)
        {
            player1.DefeatForTimeout();
            player2.DefeatForTimeout();
        }
        tied = timedOut || (player1.IsDead && player2.IsDead);
        player1.RoundOver = player2.RoundOver = true;
        LockPlayer(player1);
        LockPlayer(player2);
        float delay = 0.8f;
        foreach (PlayerHealth player in new[] { player1, player2 })
        {
            FighterVisual visual = player.GetComponent<FighterVisual>();
            if (player.IsDead && visual != null) delay = Mathf.Max(delay, visual.DeathDuration);
        }
        showAt = Time.time + delay;
        if (winnerImage != null) winnerImage.gameObject.SetActive(!tied);
        if (tied)
        {
            winnerPlayer = -1;
            if (winnerText != null) winnerText.text = timedOut ? "TIE!\nTIME'S UP!" : "TIE!";
            return;
        }
        bool firstWon = !player1.IsDead;
        winnerPlayer = firstWon ? 0 : 1;
        winnerCharacter = firstWon ? CharacterSelection.Player1Character : CharacterSelection.Player2Character;
        CharacterRoster.Character character = roster != null ? roster.Get(winnerCharacter) : null;
        if (winnerText != null) winnerText.text = (firstWon ? "P1 WINS!" : "P2 WINS!") +
            (character != null ? "\n" + character.displayName : "");
    }

    private static void LockPlayer(PlayerHealth player)
    {
        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        if (movement != null) movement.ControlsLocked = true;
    }

    private void Highlight()
    {
        Color active = winnerPlayer == 0 ? new Color(0.85f, 0.12f, 0.18f) : new Color(0.12f, 0.35f, 0.95f);
        Color inactive = winnerPlayer == 0 ? new Color(0.4f, 0.06f, 0.09f) : new Color(0.06f, 0.15f, 0.4f);
        if (tied) { active = new Color(0.55f, 0.3f, 0.85f); inactive = new Color(0.24f, 0.16f, 0.35f); }
        for (int i = 0; i < buttons.Length; i++)
            if (buttons[i] != null && buttons[i].image != null)
                buttons[i].image.color = i == selected ? active : inactive;
    }

    private void AnimateWinner()
    {
        if (tied || winnerImage == null || roster == null) return;
        CharacterRoster.Character character = roster.Get(winnerCharacter);
        if (character == null) return;
        winnerImage.sprite = character.previewIdle != null && character.previewIdle.Length > 0
            ? character.previewIdle[Mathf.FloorToInt(Time.time * character.framesPerSecond) % character.previewIdle.Length]
            : character.fullBodyPreview;
        winnerImage.preserveAspect = true;
    }

    public void PlayAgain() { Load(SceneManager.GetActiveScene().name); }
    public void CharacterMenu() { Load("CharacterSelection"); }
    public void Intro() { Load("IntroScene"); }
    private void Load(string scene)
    {
        if (loading || !shown || !winnerChoosing || !Application.CanStreamedLevelBeLoaded(scene)) return;
        loading = true;
        SceneManager.LoadScene(scene);
    }
}
