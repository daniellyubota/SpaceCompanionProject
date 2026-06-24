using UnityEngine;

public class XPPellet : MonoBehaviour
{
    [SerializeField] private int xpValue = 5;
    [SerializeField] private float attractRadius = 5f;
    [SerializeField] private float attractSpeed = 8f;
    [SerializeField] private float bobAmplitude = 0.08f;
    [SerializeField] private float bobFrequency = 2f;
    [SerializeField] private float lifetime = 15f;

    private Transform player;
    private Rigidbody2D rb;
    private bool attracting = false;
    private Vector3 spawnPosition;
    private float spawnTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            player = playerObj.transform;

        spawnPosition = transform.position;
        spawnTime = Time.time;
    }

    private void Update()
    {
        if (Time.time - spawnTime > lifetime)
        {
            Destroy(gameObject);
            return;
        }

        if (player == null)
            return;

        float dist = Vector2.Distance(transform.position, player.position);

        if (!attracting && dist <= attractRadius)
            attracting = true;

        if (attracting)
        {
            Vector3 target = player.position;

            if (rb != null)
                rb.MovePosition(Vector2.MoveTowards(rb.position, target, attractSpeed * Time.deltaTime));
            else
                transform.position = Vector3.MoveTowards(transform.position, target, attractSpeed * Time.deltaTime);
        }
        else
        {
            float bob = Mathf.Sin((Time.time - spawnTime) * bobFrequency * Mathf.PI * 2f) * bobAmplitude;
            transform.position = spawnPosition + new Vector3(0f, bob, 0f);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        PlayerXP xp = other.GetComponent<PlayerXP>();
        if (xp != null)
            xp.AddXP(xpValue);

        Destroy(gameObject);
    }
}
