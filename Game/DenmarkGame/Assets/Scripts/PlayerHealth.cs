using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

[DefaultExecutionOrder(100)]
public class PlayerHealth : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxHealth = 100;
    [SerializeField] private Slider healthBar;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private bool isPlayer2;
    [SerializeField] private PlayerHealth otherPlayer;
    [SerializeField, Min(1)] private int attackDamage = 10;
    [SerializeField, Min(0f)] private float attackCooldown = 0.5f;

    private float nextAttackTime;
    private FighterVisual visual;
    private Collider2D body;
    private bool attackActive;
    private bool hitThisAttack;
    private float attackStarted;
    private float attackDuration;
    private PlayerMovement movement;
    private int burnOnHitTicks;
    private int burnOnHitDamage = 1;
    private float burnOnHitInterval = 0.6f;
    private int remainingBurnTicks;
    private int burnDamage;
    private float burnInterval;
    private float nextBurnTick;
    private FighterAudio sounds;
    private float swingDelay;
    private bool swingPending;

    public int CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth == 0;
    public bool RoundOver { get; set; }
    public void ConfigureCombat(CharacterRoster.Character character)
    {
        attackDamage = Mathf.Max(1, character.attackDamage);
        attackCooldown = Mathf.Max(0, character.attackRecovery);
        burnOnHitTicks = Mathf.Max(0, character.burnTicks);
        burnOnHitDamage = Mathf.Max(1, character.burnTickDamage);
        burnOnHitInterval = Mathf.Max(0.1f, character.burnInterval);
        sounds = GetComponent<FighterAudio>();
        if (sounds == null) sounds = gameObject.AddComponent<FighterAudio>();
        sounds.Configure(character);
        swingDelay = 0;
        if (character.attackHitboxes != null)
            for (int i = 0; i < character.attackHitboxes.Length; i++)
                if (character.attackHitboxes[i].regions != null && character.attackHitboxes[i].regions.Length > 0)
                {
                    swingDelay = Mathf.Max(0, i / character.attackFramesPerSecond - 0.04f);
                    break;
                }
    }

    private void Awake()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        visual = GetComponent<FighterVisual>();
        body = GetComponent<Collider2D>();
        movement = GetComponent<PlayerMovement>();
        ResetHealth();
    }

    public void TakeDamage(int amount)
    {
        ApplyDamage(amount, true);
    }

    public void DefeatForTimeout()
    {
        if (IsDead) return;
        CurrentHealth = 0;
        attackActive = false;
        swingPending = false;
        remainingBurnTicks = 0;
        if (visual != null) visual.PlayHurt();
        UpdateBar();
    }

    private void ApplyDamage(int amount, bool impact)
    {
        if (amount <= 0 || IsDead || RoundOver) return;
        CurrentHealth = Mathf.Max(0, CurrentHealth - Mathf.Clamp(amount, 0, maxHealth));
        if (impact || IsDead)
        {
            attackActive = false;
            if (visual != null) visual.PlayHurt();
        }
        UpdateBar();
    }

    public void Heal(int amount)
    {
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + Mathf.Clamp(amount, 0, maxHealth));
        UpdateBar();
    }

    public void ResetHealth()
    {
        CurrentHealth = maxHealth;
        attackActive = false;
        nextAttackTime = 0;
        remainingBurnTicks = 0;
        UpdateBar();
    }

    private void UpdateBar()
    {
        if (healthText != null) healthText.text = CurrentHealth + "/" + maxHealth;
        if (healthBar == null)
            return;

        healthBar.minValue = 0;
        healthBar.maxValue = maxHealth;
        healthBar.wholeNumbers = true;
        healthBar.value = CurrentHealth;
        if (healthBar.fillRect != null)
        {
            Image fill = healthBar.fillRect.GetComponent<Image>();
            float ratio = (float)CurrentHealth / maxHealth;
            if (fill != null) fill.color = ratio <= 0.25f ? Color.red : ratio <= 0.5f ? Color.yellow : Color.green;
        }
    }

    private void Update()
    {
        UpdateBurn();
        if (PlayerControls.Attack(isPlayer2 ? 1 : 0))
            Attack();
    }

    public void Attack()
    {
        if (RoundOver || IsDead || (movement != null && movement.IsKnockedBack) ||
            otherPlayer == null || otherPlayer.IsDead || Time.time < nextAttackTime)
            return;

        attackDuration = visual != null ? visual.AttackDuration : 0.5f;
        nextAttackTime = Time.time + Mathf.Max(attackDuration, attackCooldown);
        attackStarted = Time.time;
        hitThisAttack = false;
        attackActive = true;
        swingPending = true;
        if (visual != null) visual.PlayAttack();
    }

    private void UpdateAttack()
    {
        if (!attackActive) return;
        float progress = (Time.time - attackStarted) / attackDuration;
        if (RoundOver || IsDead || progress >= 1) { attackActive = false; return; }
        if (swingPending && Time.time >= attackStarted + swingDelay)
        {
            swingPending = false;
            if (sounds != null) sounds.Swing();
        }
        if (hitThisAttack || otherPlayer == null || otherPlayer.IsDead) return;
        Collider2D target = otherPlayer.body;
        if (body == null || target == null) return;
        if (visual != null && visual.AttackTouches(target))
        {
            hitThisAttack = true;
            otherPlayer.ReceiveHit(this);
        }
    }

    // FighterVisual updates the displayed frame first, then collision tests that frame.
    private void LateUpdate() { UpdateAttack(); }

    private void ReceiveHit(PlayerHealth attacker)
    {
        if (IsDead || RoundOver) return;
        if (attacker.sounds != null) attacker.sounds.Hit();
        TakeDamage(attacker.attackDamage);
        if (IsDead) return;
        float direction = transform.position.x - attacker.transform.position.x;
        if (Mathf.Abs(direction) < 0.01f) direction = attacker.isPlayer2 ? -1 : 1;
        if (movement != null) movement.ApplyKnockback(direction);
        if (attacker.burnOnHitTicks > 0)
        {
            // Refresh a single burn; never stack several timers or postpone a pending tick.
            if (remainingBurnTicks == 0) nextBurnTick = Time.time + attacker.burnOnHitInterval;
            remainingBurnTicks = attacker.burnOnHitTicks;
            burnDamage = attacker.burnOnHitDamage;
            burnInterval = attacker.burnOnHitInterval;
        }
    }

    private void UpdateBurn()
    {
        if (RoundOver || IsDead) { remainingBurnTicks = 0; return; }
        while (remainingBurnTicks > 0 && Time.time >= nextBurnTick)
        {
            remainingBurnTicks--;
            nextBurnTick += burnInterval;
            ApplyDamage(burnDamage, false);
            if (IsDead) { remainingBurnTicks = 0; break; }
        }
    }
}
