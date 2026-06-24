using UnityEngine;

public class Asteroid : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float rotationSpeed = 30f;
    [SerializeField] private float contactDamage = 1f;

    private Rigidbody2D rb;
    private Vector2 arenaCenter;
    private Vector2 arenaHalfSize;
    private bool hasEnteredArena = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void Launch(Vector2 direction, Vector2 center, Vector2 halfSize)
    {
        arenaCenter = center;
        arenaHalfSize = halfSize;
        rb.linearVelocity = direction.normalized * moveSpeed;
    }

    private void Update()
    {
        transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);

        bool insideArena = IsInsideArena();

        if (insideArena)
            hasEnteredArena = true;
        else if (hasEnteredArena)
            Destroy(gameObject);
    }

    private bool IsInsideArena()
    {
        Vector2 pos = rb.position;
        return pos.x > arenaCenter.x - arenaHalfSize.x &&
               pos.x < arenaCenter.x + arenaHalfSize.x &&
               pos.y > arenaCenter.y - arenaHalfSize.y &&
               pos.y < arenaCenter.y + arenaHalfSize.y;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") && !other.CompareTag("Companion"))
            return;

        Health health = other.GetComponent<Health>();
        if (health == null)
            return;

        bool hit = health.TakeDamage(contactDamage);

        if (hit)
        {
            PlayerController playerController = other.GetComponent<PlayerController>();
            if (playerController != null)
            {
                Vector2 knockDirection = ((Vector2)other.transform.position - rb.position).normalized;
                playerController.ApplyKnockback(knockDirection * 5f);
            }
        }
    }
}
