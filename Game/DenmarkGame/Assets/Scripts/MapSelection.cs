using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MapSelection : MonoBehaviour
{
    // Order: Map 1, Map 2, Map 3, Map 4, Random.
    public Button[] mapButtons = new Button[5];
    public RawImage mapPreview;
    public TMP_Text selectionTitle;
    public Texture[] mapPictures = new Texture[4];
    public string fightingScene = "FIghtingScene";

    public GameObject selectedPanel;
    public Button backButton;

    public static int SelectedMap { get; private set; }

    private readonly int[] choices = { 0, 0 };
    private readonly int[] votes = { -1, -1 };
    private readonly Outline[] borders = new Outline[5];
    private int activePlayer;
    private int readyFrame;
    private bool bothReady;
    private bool loading;

    private void Start()
    {
        if (mapButtons == null || mapButtons.Length != 5 || mapPreview == null || selectionTitle == null)
        {
            SetupError();
            return;
        }

        for (int i = 0; i < mapButtons.Length; i++)
        {
            if (mapButtons[i] == null || (borders[i] = mapButtons[i].GetComponent<Outline>()) == null)
            {
                SetupError();
                return;
            }
            mapButtons[i].navigation = new Navigation { mode = Navigation.Mode.None };
            mapButtons[i].transition = Selectable.Transition.None;
        }
        if (selectedPanel != null) selectedPanel.SetActive(false);
        if (backButton != null) backButton.onClick.AddListener(GoBack);
        RefreshUI();
    }

    private void SetupError()
    {
        Debug.LogError("MapSelection: assign the five buttons (each with an Outline), MapPreview and selection title on Canvas.", this);
        enabled = false;
    }

    private void Update()
    {
        Keyboard keys = Keyboard.current;
        if (keys == null || loading) return;

        if (keys.escapeKey.wasPressedThisFrame) { GoBack(); return; }
        bool cancelled = false;
        if (keys.wKey.wasPressedThisFrame && votes[0] >= 0) { votes[0] = -1; cancelled = true; }
        if (keys.upArrowKey.wasPressedThisFrame && votes[1] >= 0) { votes[1] = -1; cancelled = true; }
        if (cancelled)
        {
            bothReady = false;
            activePlayer = votes[0] < 0 ? 0 : 1;
            RefreshUI();
            return;
        }

        if (bothReady)
        {
            if (Time.frameCount > readyFrame &&
                (keys.digit1Key.wasPressedThisFrame || keys.digit2Key.wasPressedThisFrame))
                StartFight();
            return;
        }

        bool left = activePlayer == 0 ? keys.aKey.wasPressedThisFrame : keys.leftArrowKey.wasPressedThisFrame;
        bool right = activePlayer == 0 ? keys.dKey.wasPressedThisFrame : keys.rightArrowKey.wasPressedThisFrame;
        bool confirm = activePlayer == 0 ? keys.digit1Key.wasPressedThisFrame : keys.digit2Key.wasPressedThisFrame;

        // Cycle through Map 1, Map 2, Map 3, Map 4, Random, then wrap around.
        int choice = choices[activePlayer];
        if (left) choice = (choice + mapButtons.Length - 1) % mapButtons.Length;
        if (right) choice = (choice + 1) % mapButtons.Length;
        choices[activePlayer] = choice;

        if (confirm)
        {
            votes[activePlayer] = choice == 4 ? Random.Range(0, 4) : choice;
            if (votes[1 - activePlayer] < 0)
                activePlayer = 1 - activePlayer;
            else
            {
                SelectedMap = votes[0] == votes[1] ? votes[0] : votes[Random.Range(0, 2)];
                bothReady = true;
                readyFrame = Time.frameCount;
            }
        }
        RefreshUI();
    }

    private void RefreshUI()
    {
        if (selectedPanel != null) selectedPanel.SetActive(bothReady);
        int previewIndex = bothReady ? SelectedMap : choices[activePlayer];
        selectionTitle.text = bothReady ? "MAP " + (SelectedMap + 1) + " SELECTED" : "P" + (activePlayer + 1) + " SELECT MAP";

        Texture picture = mapPictures != null && previewIndex < 4 && previewIndex < mapPictures.Length
            ? mapPictures[previewIndex] : null;
        mapPreview.texture = picture;
        mapPreview.color = previewIndex == 4 ? Color.gray : Color.white;
        for (int i = 0; i < borders.Length; i++)
        {
            // P1's confirmed border remains visible while P2 browses.
            bool first = votes[0] >= 0 && choices[0] == i;
            bool second = activePlayer == 1 && choices[1] == i;
            borders[i].enabled = bothReady ? SelectedMap == i : activePlayer == 0 ? choices[0] == i : first || second;
            borders[i].effectColor = bothReady ? Color.green : first && second ? Color.magenta : second ? Color.cyan : Color.yellow;
        }
    }

    public void GoBack()
    {
        if (loading) return;
        if (!Application.CanStreamedLevelBeLoaded("CharacterSelection")) return;
        loading = true;
        SceneManager.LoadScene("CharacterSelection");
    }

    private void StartFight()
    {
        if (!Application.CanStreamedLevelBeLoaded(fightingScene))
        {
            enabled = false;
            Debug.LogWarning("Add " + fightingScene + " to File > Build Profiles > Scene List.", this);
            return;
        }
        loading = true;
        SceneManager.LoadScene(fightingScene);
    }
}
