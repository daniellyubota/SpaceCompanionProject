using UnityEngine;

public class EnemyShooter : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 2.5f;

    [Header("Contact Damage")]
    [SerializeField] private float contactDamage = 1f;
    [SerializeField] private float knockbackForce = 5f;

    [Header("Shooting")]
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private float fireRate = 1.5f;
    [SerializeField] private Transform firePoint;

    private Rigidbody2D rb;
    private Transform player;
    private float fireTimer = 0f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
            player = playerObject.transform;
    }

    private void FixedUpdate()
    {
        if (player == null)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 direction = ((Vector2)player.position - rb.position).normalized;
        rb.linearVelocity = direction * moveSpeed;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 90f;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void Update()
    {
        if (player == null)
            return;

        fireTimer -= Time.deltaTime;

        if (fireTimer <= 0f)
        {
            Shoot();
            fireTimer = fireRate;
        }
    }

    private void Shoot()
    {
        if (projectilePrefab == null)
            return;

        Transform spawnPoint = firePoint != null ? firePoint : transform;
        Vector2 direction = ((Vector2)player.position - (Vector2)spawnPoint.position).normalized;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;

        GameObject projectile = Instantiate(projectilePrefab, spawnPoint.position, Quaternion.Euler(0f, 0f, angle));
        Projectile proj = projectile.GetComponent<Projectile>();

        if (proj != null)
            proj.SetOwner(Projectile.ProjectileOwner.Enemy);
    }

    public void ScaleForWave(int wave)
    {
        moveSpeed = Mathf.Min(moveSpeed * (1f + (wave - 1) * 0.06f), moveSpeed * 1.5f);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("Player") && !collision.gameObject.CompareTag("Companion"))
            return;

        Health targetHealth = collision.gameObject.GetComponent<Health>();

        if (targetHealth == null)
            return;

        bool damageApplied = targetHealth.TakeDamage(contactDamage);

        if (!damageApplied)
            return;

        Vector2 knockDirection = ((Vector2)collision.transform.position - rb.position).normalized;

        PlayerController playerController = collision.gameObject.GetComponent<PlayerController>();
        if (playerController != null)
        {
            playerController.ApplyKnockback(knockDirection * knockbackForce);
            return;
        }

        Rigidbody2D targetRb = collision.gameObject.GetComponent<Rigidbody2D>();
        if (targetRb != null)
            targetRb.linearVelocity = knockDirection * knockbackForce;
    }
}
