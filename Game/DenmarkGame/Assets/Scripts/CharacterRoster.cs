using UnityEngine;

[CreateAssetMenu(menuName = "Game/Character Roster")]
public class CharacterRoster : ScriptableObject
{
    [System.Serializable]
    public class SoundCue
    {
        public AudioClip clip;
        [Min(0)] public float startTime;
        [Min(0.05f)] public float duration = 0.6f;
        [Range(0, 1)] public float volume = 0.65f;
    }
    [System.Serializable]
    public class AttackFrame
    {
        // Sprite-local rectangles traced from the visible effect pixels.
        public Rect[] regions;
    }
    public const int CharacterCount = 4;
    public const int RandomChoice = CharacterCount;

    [System.Serializable]
    public class Character
    {
        public string displayName;
        public Sprite icon;
        public Sprite fullBodyPreview;
        public Sprite[] previewIdle;
        public Sprite idleSprite;
        public Sprite[] idle;
        public Sprite[] run;
        public Sprite[] jump;
        public Sprite[] fall;
        public Sprite[] attack;
        public AttackFrame[] attackHitboxes;
        public Sprite[] hurt;
        public Sprite[] death;
        [Min(1)] public float framesPerSecond = 12;
        [Min(0.01f)] public float visualScale = 1;
        public Vector2 visualOffset;
        public Vector2 bodySize = new Vector2(0.9f, 2.4f);
        [Min(1)] public int attackDamage = 10;
        [Min(1)] public float attackFramesPerSecond = 12;
        [Min(0)] public float attackRecovery = 0.5f;
        [Min(0)] public int burnTicks;
        [Min(1)] public int burnTickDamage = 1;
        [Min(0.1f)] public float burnInterval = 0.6f;
        public SoundCue swingSound = new SoundCue();
        public SoundCue hitSound = new SoundCue();
    }

    public Character[] characters = new Character[CharacterCount];

    public Character Get(int index)
    {
        return characters != null && index >= 0 && index < characters.Length ? characters[index] : null;
    }
}
