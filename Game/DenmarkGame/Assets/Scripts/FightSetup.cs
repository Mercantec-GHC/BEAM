using UnityEngine;

public class FightSetup : MonoBehaviour
{
    public SpriteRenderer player1;
    public SpriteRenderer player2;
    public SpriteRenderer mapBackground;
    public Sprite[] mapPictures = new Sprite[4];
    public Sprite[] characterSprites = new Sprite[2];

    private readonly Color[] characterColors = { Color.green, Color.red };

    private void Start()
    {
        int first = Mathf.Clamp(CharacterSelection.Player1Character, 0, 1);
        int second = Mathf.Clamp(CharacterSelection.Player2Character, 0, 1);
        ApplyCharacter(player1, first, false);
        ApplyCharacter(player2, second, first == second);

        int map = MapSelection.SelectedMap;
        if (mapBackground == null || mapPictures == null || map < 0 || map >= mapPictures.Length || mapPictures[map] == null)
        {
            Debug.LogWarning("FightSetup: assign the selected map's sprite and background renderer.", this);
            return;
        }

        mapBackground.sprite = mapPictures[map];
        mapBackground.color = Color.white;
        mapBackground.sortingOrder = -100;
        FitBackground();
    }

    private void ApplyCharacter(SpriteRenderer player, int character, bool alternate)
    {
        if (player == null) return;
        // Keep the existing player shape until character artwork is assigned.
        bool hasArtwork = characterSprites != null && character < characterSprites.Length && characterSprites[character] != null;
        if (hasArtwork) player.sprite = characterSprites[character];
        Color color = hasArtwork ? Color.white : characterColors[character];
        player.color = alternate ? (hasArtwork ? new Color(0.55f, 0.8f, 1f) : Color.Lerp(color, Color.white, 0.6f)) : color;
    }

    private int lastScreenWidth;
    private int lastScreenHeight;
    private float lastCameraSize;
    private float lastCameraAspect;

    private void LateUpdate()
    {
        Camera camera = GetComponent<Camera>();
        if (camera == null || mapBackground == null || mapBackground.sprite == null) return;
        if (lastScreenWidth != Screen.width || lastScreenHeight != Screen.height ||
            lastCameraSize != camera.orthographicSize || lastCameraAspect != camera.aspect)
        {
            FitBackground();
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            lastCameraSize = camera.orthographicSize;
            lastCameraAspect = camera.aspect;
        }
    }

    private void FitBackground()
    {
        Camera camera = GetComponent<Camera>();
        if (camera == null || !camera.orthographic) return;
        Vector3 size = mapBackground.sprite.bounds.size;
        if (size.x <= 0 || size.y <= 0) return;
        float height = camera.orthographicSize * 2f;
        float scale = Mathf.Max(height * camera.aspect / size.x, height / size.y);
        mapBackground.transform.localScale = new Vector3(scale, scale, 1);
        Vector3 center = mapBackground.sprite.bounds.center * scale;
        mapBackground.transform.position = new Vector3(camera.transform.position.x - center.x, camera.transform.position.y - center.y, 1);
    }
}
