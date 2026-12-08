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

    public int CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth == 0;

    private void Awake()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        visual = GetComponent<FighterVisual>();
        body = GetComponent<Collider2D>();
        ResetHealth();
    }

    public void TakeDamage(int amount)
    {
        if (amount <= 0 || IsDead) return;
        CurrentHealth = Mathf.Max(0, CurrentHealth - Mathf.Clamp(amount, 0, maxHealth));
        attackActive = false;
        if (visual != null) visual.PlayHurt();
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
    }

    private void Update()
    {
        if (PlayerControls.Attack(isPlayer2 ? 1 : 0))
            Attack();
    }

    public void Attack()
    {
        if (IsDead || otherPlayer == null || otherPlayer.IsDead || Time.time < nextAttackTime)
            return;

        attackDuration = visual != null ? visual.AttackDuration : 0.5f;
        nextAttackTime = Time.time + Mathf.Max(attackDuration, attackCooldown);
        attackStarted = Time.time;
        hitThisAttack = false;
        attackActive = true;
        if (visual != null) visual.PlayAttack();
    }

    private void UpdateAttack()
    {
        if (!attackActive) return;
        float progress = (Time.time - attackStarted) / attackDuration;
        if (IsDead || progress >= 1) { attackActive = false; return; }
        if (hitThisAttack || otherPlayer == null || otherPlayer.IsDead) return;
        Collider2D target = otherPlayer.body;
        if (body == null || target == null) return;
        if (visual != null && visual.AttackTouches(target))
        {
            hitThisAttack = true;
            otherPlayer.TakeDamage(attackDamage);
        }
    }

    // FighterVisual updates the displayed frame first, then collision tests that frame.
    private void LateUpdate() { UpdateAttack(); }
}
