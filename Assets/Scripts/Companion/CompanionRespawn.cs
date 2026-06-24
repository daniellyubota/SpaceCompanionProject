using UnityEngine;

public class CompanionRespawn : MonoBehaviour
{
    [SerializeField] private float respawnDelay = 8f;
    [SerializeField] private float respawnDistanceFromPlayer = 2f;
    [SerializeField] private GameObject visualRoot;

    private Health health;
    private CompanionController controller;
    private Rigidbody2D rb;
    private Collider2D[] colliders;
    private Transform player;

    private bool isRespawning = false;
    private float respawnTimer = 0f;
    private int deathCount = 0;

    private void Awake()
    {
        health = GetComponent<Health>();
        controller = GetComponent<CompanionController>();
        rb = GetComponent<Rigidbody2D>();
        colliders = GetComponents<Collider2D>();

        health.onDeathOverride = OnCompanionDied;
    }

    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
            player = playerObject.transform;
    }

    private void Update()
    {
        if (!isRespawning)
            return;

        respawnTimer -= Time.deltaTime;

        if (respawnTimer <= 0f)
            Respawn();
    }

    private void OnCompanionDied()
    {
        isRespawning = true;
        respawnTimer = respawnDelay;
        deathCount++;

        rb.linearVelocity = Vector2.zero;

        if (controller != null)
            controller.enabled = false;

        foreach (Collider2D col in colliders)
            col.enabled = false;

        if (visualRoot != null)
            visualRoot.SetActive(false);
    }

    public void FullReset()
    {
        CancelInvoke();

        isRespawning = false;
        respawnTimer = 0f;
        deathCount = 0;

        rb.linearVelocity = Vector2.zero;

        foreach (Collider2D col in colliders)
            col.enabled = true;

        if (visualRoot != null)
            visualRoot.SetActive(true);

        if (controller != null)
            controller.enabled = true;

        health.RestoreHealth();
    }

    public bool IsRespawning() => isRespawning;
    public float GetRespawnTimeRemaining() => Mathf.Max(0f, respawnTimer);
    public int GetDeathCount() => deathCount;

    private void Respawn()
    {
        isRespawning = false;

        Vector2 spawnPosition = player != null
            ? (Vector2)player.position + Random.insideUnitCircle.normalized * respawnDistanceFromPlayer
            : (Vector2)transform.position;

        transform.position = spawnPosition;

        health.RestoreHealth();

        foreach (Collider2D col in colliders)
            col.enabled = true;

        if (visualRoot != null)
            visualRoot.SetActive(true);

        if (controller != null)
            controller.enabled = true;
    }
}
