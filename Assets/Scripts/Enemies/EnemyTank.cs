using UnityEngine;

public class EnemyTank : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 1.5f;

    [Header("Contact Damage")]
    [SerializeField] private float contactDamage = 3f;
    [SerializeField] private float knockbackForce = 12f;

    private Rigidbody2D rb;
    private Transform player;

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
