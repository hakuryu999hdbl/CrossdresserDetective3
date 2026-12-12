using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class ShallowWaterSplashes : MonoBehaviour
{
    private static readonly int WaterLevel = Shader.PropertyToID("_WaterLevel");
    private const float SampleInterval = 0.05f;

    [SerializeField] private Shader splashShader;
    [SerializeField] private Texture2D burstTexture;
    [SerializeField, Min(0.05f)] private float stepDistance = 0.48f;
    [SerializeField] private LayerMask capsuleLayers = ~0;

    private readonly List<Collider2D> overlaps = new List<Collider2D>(16);
    private readonly System.Random particleRandom = new System.Random();
    private Dictionary<CapsuleCollider2D, Contact> previous = new Dictionary<CapsuleCollider2D, Contact>(16);
    private Dictionary<CapsuleCollider2D, Contact> current = new Dictionary<CapsuleCollider2D, Contact>(16);
    private SpriteRenderer water;
    private ParticleSystem burstSpray;
    private Material burstMaterial;
    private float nextSample;

    private struct Contact
    {
        public PhysicsCheck GroundCheck;
        public float X;
        public float Travel;
        public float NextSpray;
        public float NextSpraySide;
        public bool Grounded;
    }

    private void Awake()
    {
        water = GetComponent<SpriteRenderer>();
        if (splashShader == null || burstTexture == null)
        {
            enabled = false;
            return;
        }

        burstMaterial = new Material(splashShader);
        burstMaterial.SetTexture("_SplashTex", burstTexture);

        GameObject emitter = new GameObject("Water Texture Spray");
        emitter.transform.SetParent(transform, false);
        // Water_Test stretches a sprite into a strip. Keep particle sizes in world units.
        burstSpray = emitter.AddComponent<ParticleSystem>();
        burstSpray.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = burstSpray.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Local;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.maxParticles = 24;
        main.startSize3D = true;

        var emission = burstSpray.emission;
        emission.enabled = false;
        var shape = burstSpray.shape;
        shape.enabled = false;
        var lifetimeColor = burstSpray.colorOverLifetime;
        lifetimeColor.enabled = true;
        lifetimeColor.color = new Gradient
        {
            colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            alphaKeys = new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }
        };

        var particleRenderer = emitter.GetComponent<ParticleSystemRenderer>();
        particleRenderer.sharedMaterial = burstMaterial;
        particleRenderer.sortingLayerID = water.sortingLayerID;
        particleRenderer.sortingOrder = water.sortingOrder + 1;
    }

    private void OnEnable()
    {
        nextSample = 0;
        if (burstSpray != null)
            burstSpray.Play(false);
    }

    private void OnDisable()
    {
        previous.Clear();
        current.Clear();
        overlaps.Clear();
        if (burstSpray != null)
            burstSpray.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void OnDestroy()
    {
        if (burstSpray != null)
            Destroy(burstSpray.gameObject);
        if (burstMaterial != null)
            Destroy(burstMaterial);
    }

    private void LateUpdate()
    {
        float now = Time.time;
        if (now < nextSample)
            return;
        nextSample = now + SampleInterval;

        if (!water.enabled || water.sprite == null)
        {
            previous.Clear();
            return;
        }

        Bounds bounds = water.bounds;
        Material material = water.sharedMaterial;
        float level = material != null && material.HasProperty(WaterLevel) ? material.GetFloat(WaterLevel) : 1f;
        float surface = Mathf.Lerp(bounds.min.y, bounds.max.y, level);
        float depth = surface - bounds.min.y;
        if (depth <= 0f || bounds.size.x <= 0f)
        {
            previous.Clear();
            return;
        }

        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(capsuleLayers);
        Vector2 center = new Vector2(bounds.center.x, bounds.min.y + depth * 0.5f);
        Physics2D.OverlapBox(center, new Vector2(bounds.size.x, depth), 0f, filter, overlaps);
        foreach (Collider2D overlap in overlaps)
        {
            if (overlap is CapsuleCollider2D capsule)
                UpdateContact(capsule, bounds, surface, now);
        }

        Dictionary<CapsuleCollider2D, Contact> old = previous;
        previous = current;
        current = old;
        current.Clear();
    }

    private void UpdateContact(CapsuleCollider2D capsule, Bounds waterBounds, float surface, float now)
    {
        Bounds bounds = capsule.bounds;
        bool entered = !previous.TryGetValue(capsule, out Contact contact);
        if (entered)
        {
            capsule.TryGetComponent(out contact.GroundCheck);
            contact.X = bounds.center.x;
            contact.NextSpraySide = particleRandom.Next(2) == 0 ? -1f : 1f;
        }

        PhysicsCheck ground = contact.GroundCheck;
        Rigidbody2D body = capsule.attachedRigidbody;
        bool grounded = ground != null
            ? ground.isGround || ground.isOnStair
            : body == null || Mathf.Abs(body.velocity.y) < 0.15f;
        float deltaX = bounds.center.x - contact.X;
        bool landed = !entered && !contact.Grounded && grounded;
        contact.Travel = grounded && contact.Grounded ? contact.Travel + Mathf.Abs(deltaX) : 0f;
        bool stepped = contact.Travel >= stepDistance;

        bool burst = entered || landed || stepped;
        if (burst)
            contact.Travel = 0f;

        if (burstSpray != null && (burst || now >= contact.NextSpray))
        {
            EmitSpray(bounds, waterBounds, surface, deltaX, contact.NextSpraySide, burst);
            if (!burst)
                contact.NextSpraySide = -contact.NextSpraySide;
            contact.NextSpray = now + Mathf.Lerp(0.10f, 0.22f, (float)particleRandom.NextDouble());
        }

        contact.X = bounds.center.x;
        contact.Grounded = grounded;
        current[capsule] = contact;
    }

    private void EmitSpray(Bounds capsule, Bounds waterBounds, float surface, float deltaX, float side, bool burst)
    {
        float sizeVariation = (float)particleRandom.NextDouble();
        float width = Mathf.Clamp(capsule.size.x * 1.9f, 1.1f, 1.9f)
            * (burst ? Mathf.Lerp(1.15f, 1.3f, sizeVariation) : Mathf.Lerp(0.55f, 0.85f, sizeVariation));
        float height = width * 0.5f;
        float offset = Mathf.Lerp(0.45f, 0.95f, (float)particleRandom.NextDouble()) * capsule.extents.x;
        float x = Mathf.Clamp(capsule.center.x + side * offset, waterBounds.min.x, waterBounds.max.x);
        float tilt = Mathf.Lerp(4f, 15f, (float)particleRandom.NextDouble());
        float drift = Mathf.Clamp(deltaX * 0.75f, -0.33f, 0.33f);
        Color tint = water.color;
        // Lift dark tints so spray stays visible against the water.
        float highlight = 2f - Mathf.Clamp01(tint.maxColorComponent);
        Color splash = new Color32(205, 234, 239, (byte)(burst ? 185 : 145));
        splash *= new Color(tint.r * highlight, tint.g * highlight, tint.b * highlight, tint.a);
        var spray = new ParticleSystem.EmitParams
        {
            position = new Vector3(x, surface + height * 0.42f, waterBounds.center.z),
            velocity = new Vector3(drift + side * 0.32f, burst ? 0.36f : 0.22f, 0),
            startColor = splash,
            startSize3D = new Vector3(width, height, 1),
            rotation = -side * tilt,
            startLifetime = burst ? 0.30f : 0.27f
        };
        burstSpray.Emit(spray, 1);
    }
}
