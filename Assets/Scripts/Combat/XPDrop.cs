using UnityEngine;

public class XPDrop : MonoBehaviour
{
    [SerializeField] private GameObject xpPelletPrefab;
    [SerializeField] private int pelletCount = 3;
    [SerializeField] private float scatterRadius = 0.6f;

    private Health health;

    private void Awake()
    {
        health = GetComponent<Health>();
    }

    private void Start()
    {
        if (health != null)
            health.onDied += SpawnPellets;
    }

    private void OnDestroy()
    {
        if (health != null)
            health.onDied -= SpawnPellets;
    }

    private void SpawnPellets()
    {
        if (xpPelletPrefab == null)
            return;

        for (int i = 0; i < pelletCount; i++)
        {
            Vector2 offset = Random.insideUnitCircle * scatterRadius;
            Vector3 pos = transform.position + new Vector3(offset.x, offset.y, 0f);
            Instantiate(xpPelletPrefab, pos, Quaternion.identity);
        }
    }
}
