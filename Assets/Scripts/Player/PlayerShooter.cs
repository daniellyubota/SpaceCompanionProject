using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerShooter : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private PlayerController playerController;

    [Header("Shooting")]
    [SerializeField] private float fireRate = 2.5f;
    [SerializeField] private float baseDamage = 2f;

    [Header("Ammo")]
    [SerializeField] private int maxAmmo = 12;
    [SerializeField] private float reloadTime = 2f;

    private PlayerInputActions inputActions;
    private bool isShooting = false;
    private bool shootButtonHeld = false;
    private float fireCooldownTimer = 0f;

    private int currentAmmo;
    private float reloadTimer = 0f;
    private bool isReloading = false;

    private float baseFireRate;
    private int baseMaxAmmo;
    private float currentDamage;

    private void Awake()
    {
        inputActions = new PlayerInputActions();
        baseFireRate = fireRate;
        baseMaxAmmo = maxAmmo;
        currentAmmo = maxAmmo;
        currentDamage = baseDamage;

        if (playerController == null)
            playerController = GetComponent<PlayerController>();
    }

    private void OnEnable()
    {
        if (inputActions == null)
            inputActions = new PlayerInputActions();

        inputActions.Enable();
        inputActions.Player.Shoot.performed += OnShootStarted;
        inputActions.Player.Shoot.canceled += OnShootStopped;
    }

    private void OnDisable()
    {
        inputActions.Player.Shoot.performed -= OnShootStarted;
        inputActions.Player.Shoot.canceled -= OnShootStopped;
        inputActions.Disable();
    }

    private void Update()
    {
        playerController.SetMouseAim(shootButtonHeld);

        if (isReloading)
        {
            reloadTimer -= Time.deltaTime;

            if (reloadTimer <= 0f)
            {
                isReloading = false;
                currentAmmo = maxAmmo;

                if (shootButtonHeld)
                {
                    isShooting = true;
                    fireCooldownTimer = 0f;
                }
            }

            return;
        }

        if (isShooting)
        {
            fireCooldownTimer -= Time.deltaTime;

            if (fireCooldownTimer <= 0f)
            {
                Fire();
                fireCooldownTimer = 1f / fireRate;
            }
        }
    }

    private void OnShootStarted(InputAction.CallbackContext context)
    {
        shootButtonHeld = true;
        isShooting = true;
        fireCooldownTimer = 0f;
    }

    private void OnShootStopped(InputAction.CallbackContext context)
    {
        shootButtonHeld = false;
        isShooting = false;
    }

    // Fires a bullet and notifies the behaviour tracker so aggression tracking stays accurate
    private void Fire()
    {
        if (bulletPrefab == null || firePoint == null)
            return;

        if (currentAmmo <= 0)
        {
            StartReload();
            return;
        }

        currentAmmo--;

        GameObject bullet = Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);

        Projectile projectile = bullet.GetComponent<Projectile>();
        if (projectile != null)
        {
            projectile.SetOwner(Projectile.ProjectileOwner.Player);
            projectile.SetDamage(currentDamage);
        }

        PlayerBehaviourTracker tracker = FindFirstObjectByType<PlayerBehaviourTracker>();
        if (tracker != null) tracker.RegisterShot();

        if (currentAmmo <= 0)
            StartReload();
    }

    private void StartReload()
    {
        isReloading = true;
        reloadTimer = reloadTime;
        isShooting = false;
    }

    public int GetCurrentAmmo() => currentAmmo;
    public int GetMaxAmmo() => maxAmmo;
    public bool IsReloading() => isReloading;
    public float GetReloadProgress() => reloadTime > 0f ? Mathf.Clamp01(1f - reloadTimer / reloadTime) : 1f;
    public float GetFireRate() => fireRate;
    public float GetCurrentDamage() => currentDamage;

    public void ApplyFireRateUpgrade(float bonusMultiplier)
    {
        fireRate = Mathf.Min(fireRate * (1f + bonusMultiplier), 20f);
    }

    public void ApplyDamageUpgrade(float flatBonus)
    {
        currentDamage += flatBonus;
    }

    public void ApplyAmmoUpgrade(int extra)
    {
        maxAmmo += extra;
        currentAmmo = Mathf.Min(currentAmmo + extra, maxAmmo);
    }

    public void ResetUpgrades()
    {
        fireRate = baseFireRate;
        maxAmmo = baseMaxAmmo;
        currentAmmo = baseMaxAmmo;
        currentDamage = baseDamage;
        isReloading = false;
        reloadTimer = 0f;
        fireCooldownTimer = 0f;
        isShooting = false;
        shootButtonHeld = false;
    }
}
