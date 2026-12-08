using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxHealth = 100;
    [SerializeField] private Slider healthBar;
    [SerializeField] private bool isPlayer2;
    [SerializeField] private PlayerHealth otherPlayer;
    [SerializeField, Min(0f)] private float attackRange = 2f;
    [SerializeField, Min(1)] private int attackDamage = 10;
    [SerializeField, Min(0f)] private float attackCooldown = 0.5f;

    private float nextAttackTime;

    public int CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth == 0;

    private void Awake()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        ResetHealth();
    }

    public void TakeDamage(int amount)
    {
        CurrentHealth = Mathf.Max(0, CurrentHealth - Mathf.Clamp(amount, 0, maxHealth));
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
        UpdateBar();
    }

    private void UpdateBar()
    {
        if (healthBar == null)
            return;

        healthBar.minValue = 0;
        healthBar.maxValue = maxHealth;
        healthBar.wholeNumbers = true;
        healthBar.value = CurrentHealth;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        bool attackPressed = isPlayer2
            ? keyboard.digit2Key.wasPressedThisFrame
            : keyboard.digit1Key.wasPressedThisFrame;

        if (attackPressed)
            Attack();
    }

    public void Attack()
    {
        if (IsDead || otherPlayer == null || otherPlayer.IsDead || Time.time < nextAttackTime)
            return;

        Vector2 distance = (Vector2)otherPlayer.transform.position - (Vector2)transform.position;
        if (distance.sqrMagnitude > attackRange * attackRange)
            return;

        nextAttackTime = Time.time + attackCooldown;
        otherPlayer.TakeDamage(attackDamage);
    }
}