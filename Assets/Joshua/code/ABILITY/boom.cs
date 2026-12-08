using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CircleCollider2D))]
public class boom : MonoBehaviour
{
    [SerializeField, Range(1f, 10f)] private float explosionSizeMultiplier = 3f;
    [SerializeField] private ParticleSystem explosionParticlesPrefab;
    [SerializeField] private AudioClip explosionSound;
    [SerializeField, Range(0f, 1f)] private float explosionVolume = 1f;

    private CircleCollider2D explosionCollider;
    private float originalColliderRadius;
    private int destructibleLayer;
    private bool hasDetonated;
    private SpriteRenderer sr;

    private void Awake()
    {
        explosionCollider = GetComponent<CircleCollider2D>();
        originalColliderRadius = explosionCollider.radius;
        destructibleLayer = LayerMask.NameToLayer("Destructible");
        sr = GetComponent<SpriteRenderer>();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        sr.enabled = false;
        if (hasDetonated) return;
        hasDetonated = true;

        explosionCollider.radius = originalColliderRadius * explosionSizeMultiplier;
        Vector2 explosionCenter = transform.TransformPoint(explosionCollider.offset);
        float scale = Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
        float explosionRadius = originalColliderRadius * explosionSizeMultiplier * scale;

        DestroyDestructibles(explosionCenter, explosionRadius);
        CreateExplosionParticles(explosionCenter);

        if (explosionSound != null)
        {
            AudioSource.PlayClipAtPoint(explosionSound, explosionCenter, explosionVolume);
        }

        Destroy(gameObject);
        Destroy(this.gameObject, 0.5f);
    }

    private void DestroyDestructibles(Vector2 center, float radius)
    {
        HashSet<GameObject> destroyedObjects = new HashSet<GameObject>();
        Collider2D[] hitColliders = Physics2D.OverlapCircleAll(center, radius);

        foreach (Collider2D hitCollider in hitColliders)
        {
            if (hitCollider == null || hitCollider == explosionCollider) continue;

            Transform current = hitCollider.transform;
            while (current != null)
            {
                GameObject target = current.gameObject;
                bool hasDestructibleTag = target.CompareTag("Destructible");
                bool isOnDestructibleLayer = destructibleLayer >= 0 && target.layer == destructibleLayer;

                if (hasDestructibleTag || isOnDestructibleLayer)
                {
                    if (destroyedObjects.Add(target))
                    {
                        Destroy(target);
                    }
                    break;
                }

                current = current.parent;
            }
        }
    }

    private void CreateExplosionParticles(Vector2 position)
    {
        if (explosionParticlesPrefab != null)
        {
            ParticleSystem customParticles = Instantiate(explosionParticlesPrefab, position, Quaternion.identity);
            customParticles.Play(true);
            return;
        }

        GameObject effect = new GameObject("Explosion Particles");
        effect.transform.position = position;

        ParticleSystem particles = effect.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particles.main;
        main.duration = 0.3f;
        main.loop = false;
        main.startLifetime = 0.6f;
        main.startSpeed = 4f;
        main.startSize = 0.2f;
        main.startColor = new Color(1f, 0.55f, 0.1f);
        main.maxParticles = 24;
        main.stopAction = ParticleSystemStopAction.Destroy;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 24) });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.1f;
        shape.radiusThickness = 0f;

        particles.Play();
    }
}
