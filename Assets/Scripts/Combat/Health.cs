using System.Collections;
using UnityEngine;

public class Health : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private float maxHealth = 10f;

    [Header("Invulnerability")]
    [SerializeField] private bool useInvulnerability = false;
    [SerializeField] private float invulnerabilityDuration = 0.4f;

    [Header("Damage Flash")]
    [SerializeField] private SpriteRenderer flashTarget;
    [SerializeField] private float flashInterval = 0.08f;

    public System.Action onDeathOverride;
    public System.Action<float> onDamageTaken;
    public System.Action onDied;

    private float currentHealth;
    private bool isDead = false;
    private bool isInvulnerable = false;
    private float invulnerabilityTimer = 0f;
    private Coroutine flashCoroutine;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public bool IsInvulnerable => isInvulnerable;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    private void Update()
    {
        if (!useInvulnerability || !isInvulnerable)
            return;

        invulnerabilityTimer -= Time.deltaTime;

        if (invulnerabilityTimer <= 0f)
        {
            isInvulnerable = false;

            if (flashCoroutine != null)
            {
                StopCoroutine(flashCoroutine);
                flashCoroutine = null;
            }

            if (flashTarget != null)
                flashTarget.enabled = true;
        }
    }

    public bool TakeDamage(float amount)
    {
        if (isDead)
            return false;

        if (useInvulnerability && isInvulnerable)
            return false;

        currentHealth -= amount;

        if (onDamageTaken != null)
            onDamageTaken.Invoke(amount);

        if (useInvulnerability)
        {
            isInvulnerable = true;
            invulnerabilityTimer = invulnerabilityDuration;

            if (flashTarget != null)
            {
                if (flashCoroutine != null)
                    StopCoroutine(flashCoroutine);

                flashCoroutine = StartCoroutine(FlashRoutine());
            }
        }

        if (currentHealth <= 0f)
            Die();

        return true;
    }

    public void ScaleForWave(int wave)
    {
        float multiplier = 1f + (wave - 1) * 0.07f;
        maxHealth *= multiplier;
        currentHealth = maxHealth;
    }

    public void AddMaxHealth(float amount)
    {
        maxHealth += amount;
        currentHealth += amount;
    }

    public void RestoreHealth()
    {
        isDead = false;
        currentHealth = maxHealth;
        isInvulnerable = false;

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }

        if (flashTarget != null)
            flashTarget.enabled = true;
    }

    private IEnumerator FlashRoutine()
    {
        while (isInvulnerable)
        {
            flashTarget.enabled = !flashTarget.enabled;
            yield return new WaitForSeconds(flashInterval);
        }

        flashTarget.enabled = true;
    }

    // Handles death — fires events, notifies WaveManager if this is an enemy,
    // then either runs a custom override or destroys the object
    private void Die()
    {
        isDead = true;

        if (onDied != null)
            onDied.Invoke();

        if (gameObject.CompareTag("Enemy") && WaveManager.Instance != null)
            WaveManager.Instance.OnEnemyDied();

        if (onDeathOverride != null)
            onDeathOverride.Invoke();
        else
            Destroy(gameObject);
    }
}
