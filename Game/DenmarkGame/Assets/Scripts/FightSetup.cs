using UnityEngine;
using UnityEngine.UI;

public class FightSetup : MonoBehaviour
{
    public CharacterRoster roster;
    public Image player1Icon;
    public Image player2Icon;
    public SpriteRenderer player1;
    public SpriteRenderer player2;
    public SpriteRenderer mapBackground;
    public Sprite[] mapPictures = new Sprite[4];
    public Sprite[] characterSprites = new Sprite[CharacterRoster.CharacterCount];
    [Header("Arena framing")]
    public Vector2 arenaCenter = new Vector2(0, -0.5f);
    public Vector2 arenaSize = new Vector2(23, 12);
    public SpriteRenderer arenaGround;
    [Min(0.1f)] public float fighterScale = 1.2f;
    private float groundTop;

    private readonly Color[] characterColors = { Color.green, Color.red, Color.magenta, Color.cyan };

    private void Start()
    {
        if (arenaGround != null)
        {
            Collider2D floor = arenaGround.GetComponent<Collider2D>();
            groundTop = floor != null ? floor.bounds.max.y : arenaGround.bounds.max.y;
        }
        FitArena();
        CharacterSelection.ResolveCharactersForFight();
        int first = Mathf.Clamp(CharacterSelection.Player1Character, 0, CharacterRoster.CharacterCount - 1);
        int second = Mathf.Clamp(CharacterSelection.Player2Character, 0, CharacterRoster.CharacterCount - 1);
        ApplyCharacter(player1, first);
        ApplyIcon(player1Icon, first);
        ApplyCharacter(player2, second);
        ApplyIcon(player2Icon, second);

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

    private void ApplyCharacter(SpriteRenderer player, int character)
    {
        if (player == null) return;
        CharacterRoster.Character definition = roster != null ? roster.Get(character) : null;
        Sprite artwork = definition != null ? definition.idleSprite : null;
        if (artwork == null && characterSprites != null && character < characterSprites.Length)
            artwork = characterSprites[character];
        if (artwork != null) player.sprite = artwork;
        player.color = artwork != null ? Color.white : characterColors[character];
        FighterVisual visual = player.GetComponentInParent<FighterVisual>();
        if (visual != null) visual.Configure(definition);
        PlayerMovement movement = player.GetComponentInParent<PlayerMovement>();
        if (movement != null && definition != null)
        {
            movement.ConfigureBody(definition.bodySize);
            movement.transform.localScale = new Vector3(fighterScale, fighterScale, 1);
            PlayerHealth health = movement.GetComponent<PlayerHealth>();
            if (health != null) health.ConfigureCombat(definition);
        }
    }

    private void ApplyIcon(Image image, int character)
    {
        if (image == null) return;
        CharacterRoster.Character definition = roster != null ? roster.Get(character) : null;
        image.sprite = definition != null ? definition.icon : null;
        image.color = Color.white;
        image.preserveAspect = true;
    }
    private int lastScreenWidth;
    private int lastScreenHeight;
    private float lastCameraSize;
    private float lastCameraAspect;

    private void LateUpdate()
    {
        FitArena();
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

    private void FitArena()
    {
        Camera camera = GetComponent<Camera>();
        if (camera == null || !camera.orthographic || camera.aspect <= 0) return;
        camera.orthographicSize = Mathf.Max(arenaSize.y * 0.5f, arenaSize.x * 0.5f / camera.aspect);
        Vector3 position = camera.transform.position;
        camera.transform.position = new Vector3(arenaCenter.x, arenaCenter.y, position.z);
        if (arenaGround != null && arenaGround.sprite != null)
        {
            // Keep the walkable surface fixed; extend only sideways and below it.
            float bottom = Mathf.Min(arenaCenter.y - camera.orthographicSize - 2, groundTop - 1);
            float width = Mathf.Max(arenaSize.x, camera.orthographicSize * 2 * camera.aspect) + 2;
            float height = groundTop - bottom;
            Vector3 spriteSize = arenaGround.sprite.bounds.size;
            arenaGround.transform.localScale = new Vector3(width / spriteSize.x, height / spriteSize.y, 1);
            arenaGround.transform.position = new Vector3(arenaCenter.x, (groundTop + bottom) * 0.5f, 0);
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
