using UnityEngine;

public class Projectile : MonoBehaviour
{
    public enum ProjectileOwner
    {
        Player,
        Enemy,
        Companion
    }

    [Header("Projectile Settings")]
    [SerializeField] private float speed = 14f;
    [SerializeField] private float lifetime = 2f;
    [SerializeField] private float damage = 2f;

    private float lifetimeTimer;
    private ProjectileOwner owner;

    private void OnEnable()
    {
        lifetimeTimer = lifetime;
    }

    private void Update()
    {
        transform.position += transform.up * speed * Time.deltaTime;

        lifetimeTimer -= Time.deltaTime;

        if (lifetimeTimer <= 0f)
            Destroy(gameObject);
    }

    public void SetOwner(ProjectileOwner newOwner)
    {
        owner = newOwner;
    }

    public void SetDamage(float newDamage)
    {
        damage = newDamage;
    }

    public ProjectileOwner Owner => owner;

    // Skips friendly fire based on owner, then applies damage and notifies the
    // appropriate tracker (PlayerBehaviourTracker or CompanionController) on a hit
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (owner == ProjectileOwner.Player || owner == ProjectileOwner.Companion)
        {
            if (other.CompareTag("Player") || other.CompareTag("Companion"))
                return;
        }

        if (owner == ProjectileOwner.Enemy)
        {
            if (other.CompareTag("Enemy"))
                return;
        }

        Health health = other.GetComponent<Health>();

        if (health == null)
            return;

        bool hit = health.TakeDamage(damage);

        if (hit && owner == ProjectileOwner.Player)
        {
            PlayerBehaviourTracker tracker = FindFirstObjectByType<PlayerBehaviourTracker>();
            if (tracker != null) tracker.RegisterHit();
        }

        if (hit && owner == ProjectileOwner.Companion)
        {
            CompanionController companion = FindFirstObjectByType<CompanionController>();
            if (companion != null) companion.RegisterHit();
        }

        if (hit)
            Destroy(gameObject);
    }
}
