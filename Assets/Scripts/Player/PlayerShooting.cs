using UnityEngine;

[RequireComponent(typeof(GravityEnergy))]
public class PlayerShooting : MonoBehaviour
{
    [Header("References")]

    [Tooltip("Projectile prefab spawned when firing.")]
    [SerializeField]
    private BasicProjectile projectilePrefab;

    [Tooltip("Camera used for mouse aiming.")]
    [SerializeField]
    private Camera aimCamera;


    [Header("Attack Settings")]

    [Tooltip("Damage dealt by each projectile.")]
    [SerializeField, Min(1)]
    private int attackDamage = 20;

    [Tooltip("Number of projectiles fired per second.")]
    [SerializeField, Min(0.1f)]
    private float fireRate = 4f;

    [Tooltip("Projectile movement speed.")]
    [SerializeField, Min(0.1f)]
    private float bulletSpeed = 15f;

    [Tooltip("Projectile lifetime in seconds.")]
    [SerializeField, Min(0.1f)]
    private float bulletLifetime = 1f;

    [Tooltip("Gravity energy consumed per projectile.")]
    [SerializeField, Min(0f)]
    private float energyCost = 1f;


    [Header("Accuracy Settings")]

    [Tooltip("Maximum bullet deviation in degrees at zero energy.")]
    [SerializeField, Range(0f, 89f)]
    private float zeroEnergySpread = 35f;

    [Tooltip("Maximum bullet deviation in degrees at full energy.")]
    [SerializeField, Range(0f, 89f)]
    private float fullEnergySpread = 0f;


    [Header("Projectile Position")]

    [Tooltip("Fixed world height of the projectile above the test ground.")]
    [SerializeField]
    private float bulletHeight = 0.5f;


    private GravityEnergy gravityEnergy;
    private float nextFireTime;


    private void Awake()
    {
        gravityEnergy = GetComponent<GravityEnergy>();

        if (aimCamera == null)
        {
            aimCamera = Camera.main;
        }

        if (projectilePrefab == null || aimCamera == null)
        {
            Debug.LogError("Shooting references are missing.");
            enabled = false;
        }
    }


    private void Update()
    {
        if (Input.GetMouseButton(0) &&
            Time.time >= nextFireTime)
        {
            Shoot();
        }
    }


    private void Shoot()
    {
        Vector3 spawnPosition = new Vector3(
            transform.position.x,
            bulletHeight,
            transform.position.z
        );

        Ray mouseRay = aimCamera.ScreenPointToRay(
            Input.mousePosition
        );

        Plane aimPlane = new Plane(
            Vector3.up,
            spawnPosition
        );

        if (!aimPlane.Raycast(mouseRay, out float enter))
            return;

        Vector3 mousePoint = mouseRay.GetPoint(enter);

        Vector3 shootDirection = mousePoint - spawnPosition;

        shootDirection.y = 0f;

        if (shootDirection.sqrMagnitude < 0.0001f)
            return;

        shootDirection.Normalize();


        // Calculate accuracy based on current gravity energy.

        float currentSpread = Mathf.Lerp(
            zeroEnergySpread,
            fullEnergySpread,
            gravityEnergy.NormalizedEnergy
        );

        float randomAngle = Random.Range(
            -currentSpread,
            currentSpread
        );

        Vector3 finalDirection =
            Quaternion.Euler(0f, randomAngle, 0f)
            * shootDirection;


        // Spawn and initialize the projectile.

        BasicProjectile bullet = Instantiate(
            projectilePrefab,
            spawnPosition,
            Quaternion.identity
        );

        bullet.Initialize(
            finalDirection,
            gameObject,
            attackDamage,
            bulletSpeed,
            bulletLifetime
        );


        // Consume energy without restricting shooting.

        gravityEnergy.ChangeEnergy(-energyCost);


        // Apply firing interval.

        nextFireTime = Time.time + 1f / fireRate;
    }
}