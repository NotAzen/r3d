using UnityEngine;
using UnityEngine.InputSystem;

public class Launcher : MonoBehaviour
{
    

    [Header("Cookie Settings")]
    public float launchForce = 20f;
    [Range(0f, 360f)] public float launchAngle = 35f;
    [Min(0f)] public float cooldown = 1f; 
public GameObject projectilePrefab;
    public Transform spawnPoint;
    private float nextFireTime = 0f;
    private PlayerMovement playerMovement;

    private void Awake()
    {
        if (playerMovement == null)
        {
            playerMovement = GetComponentInParent<PlayerMovement>();
        }

        if (playerMovement == null)
        {
            Debug.LogError("Launcher requires a PlayerMovement component on this object or a parent.", this);
        }
    }

    void Update()
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            TryFire();
        }
    }

    public void Fire(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed) return;

        TryFire();
    }

    private void TryFire()
    {
        if (playerMovement == null || !playerMovement.CanUseCookieLauncher) return;
        if (Time.time < nextFireTime) return;

        FireProjectile();
        nextFireTime = Time.time + cooldown;
    }

    void FireProjectile()
    {
        GameObject projectile = Instantiate(projectilePrefab, spawnPoint.position, Quaternion.identity);

        float angleInRadians = launchAngle * Mathf.Deg2Rad;
        Vector2 launchDirection = new Vector2(Mathf.Cos(angleInRadians), Mathf.Sin(angleInRadians));

        SpriteRenderer facingSprite = transform.parent != null
            ? transform.parent.GetComponentInChildren<SpriteRenderer>()
            : GetComponentInChildren<SpriteRenderer>();
        bool facingRight = facingSprite != null
            ? facingSprite.flipX
            : transform.parent == null || transform.parent.lossyScale.x >= 0f;
        launchDirection.x *= facingRight ? 1f : -1f;

        Rigidbody2D rb = projectile.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = launchDirection * launchForce;
        }
    }
}