using UnityEngine;

// Plays the imported sprite frames without the demo packs' movement scripts.
public class FighterVisual : MonoBehaviour
{
    public SpriteRenderer artwork;
    private CharacterRoster.Character character;
    private PlayerMovement movement;
    private PlayerHealth health;
    private Sprite[] currentFrames;
    private float stateStarted;
    private float attackUntil;
    private float hurtUntil;
    private float attackStarted;
    private int attackFacing;
    private int displayedAttackFrame = -1;
    private readonly Collider2D[] contacts = new Collider2D[8];

    public float AttackDuration => character != null && character.attack != null && character.attack.Length > 0
        ? character.attack.Length / character.attackFramesPerSecond : 0.5f;
    public float DeathDuration => character != null && character.death != null
        ? character.death.Length / character.framesPerSecond : 0.8f;

    public void Configure(CharacterRoster.Character definition)
    {
        character = definition;
        movement = GetComponent<PlayerMovement>();
        health = GetComponent<PlayerHealth>();
        if (character == null || artwork == null) return;
        artwork.color = Color.white;
        artwork.sprite = character.idleSprite;
        artwork.transform.localPosition = character.visualOffset;
        artwork.transform.localScale = Vector3.one * character.visualScale;
    }

    public void PlayAttack()
    {
        attackStarted = Time.time;
        attackUntil = Time.time + AttackDuration;
        attackFacing = movement != null ? movement.Facing : 1;
        currentFrames = null;
    }
    public void PlayHurt() { hurtUntil = Time.time + 0.2f; attackUntil = 0; currentFrames = null; }

    private void LateUpdate()
    {
        if (character == null || artwork == null || movement == null || health == null) return;
        Sprite[] frames = character.idle;
        displayedAttackFrame = -1;
        bool loop = true;
        if (health.IsDead) { frames = character.death; loop = false; }
        else if (Time.time < hurtUntil) { frames = character.hurt; loop = false; }
        else if (Time.time < attackUntil)
        {
            frames = character.attack;
            displayedAttackFrame = Mathf.FloorToInt((Time.time - attackStarted) * character.attackFramesPerSecond);
            loop = false;
        }
        else if (!movement.IsGrounded)
            frames = movement.VerticalSpeed > 0 ? character.jump : character.fall;
        else if (!movement.IsCrouching && Mathf.Abs(movement.HorizontalInput) > 0.01f)
            frames = character.run;
        if (frames == null || frames.Length == 0) frames = character.idle;
        if (frames == null || frames.Length == 0) return;
        if (currentFrames != frames) { currentFrames = frames; stateStarted = Time.time; }
        int frame = Mathf.FloorToInt((Time.time - stateStarted) * character.framesPerSecond);
        if (displayedAttackFrame >= 0) frame = displayedAttackFrame;
        artwork.sprite = frames[loop ? frame % frames.Length : Mathf.Min(frame, frames.Length - 1)];
        int facing = displayedAttackFrame >= 0 ? attackFacing : movement.Facing;
        artwork.flipX = facing < 0;

        // These packs have no crouch clip: use a lowered pose with a smaller body collider.
        float crouchScale = movement.IsCrouching && !health.IsDead ? 0.55f : 1f;
        artwork.transform.localScale = new Vector3(character.visualScale, character.visualScale * crouchScale, 1);
        Vector2 offset = character.visualOffset;
        offset.x *= facing;
        offset.y = offset.y * crouchScale - character.bodySize.y * 0.5f * (1f - crouchScale);
        artwork.transform.localPosition = new Vector3(offset.x, offset.y, 0);
    }

    public bool AttackTouches(Collider2D target)
    {
        if (target == null || character == null || displayedAttackFrame < 0 ||
            character.attackHitboxes == null || displayedAttackFrame >= character.attackHitboxes.Length) return false;
        Rect[] regions = character.attackHitboxes[displayedAttackFrame].regions;
        if (regions == null) return false;
        if (!artwork.bounds.Intersects(target.bounds)) return false;
        ContactFilter2D filter = ContactFilter2D.noFilter;
        foreach (Rect region in regions)
        {
            GetWorldRegion(region, out Vector2 center, out Vector2 size);
            int count = Physics2D.OverlapBox(center, size, 0, filter, contacts);
            for (int i = 0; i < count; i++)
                if (contacts[i] == target) return true;
        }
        return false;
    }

    private void GetWorldRegion(Rect region, out Vector2 center, out Vector2 size)
    {
        Vector2 localCenter = region.center;
        if (artwork.flipX) localCenter.x = -localCenter.x;
        center = artwork.transform.TransformPoint(localCenter);
        Vector3 scale = artwork.transform.lossyScale;
        size = new Vector2(region.width * Mathf.Abs(scale.x), region.height * Mathf.Abs(scale.y));
    }

    private void OnDrawGizmosSelected()
    {
        if (character == null || artwork == null || displayedAttackFrame < 0 ||
            character.attackHitboxes == null || displayedAttackFrame >= character.attackHitboxes.Length) return;
        Rect[] regions = character.attackHitboxes[displayedAttackFrame].regions;
        if (regions == null) return;
        Gizmos.color = Color.yellow;
        foreach (Rect region in regions)
        {
            GetWorldRegion(region, out Vector2 center, out Vector2 size);
            Gizmos.DrawWireCube(center, size);
        }
    }
}
