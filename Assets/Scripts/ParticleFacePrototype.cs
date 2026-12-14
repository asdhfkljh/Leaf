using UnityEngine;

/// <summary>
/// Test 3's self-contained particle-face visual. It listens to the existing
/// authority controller: High forms a procedural 3D face, Low disturbs the
/// cloud, and Idle returns it to a breathing cloud. Camera/MediaPipe targets
/// can later replace the generated face through SetFaceTargets.
/// </summary>
[DisallowMultipleComponent]
public sealed class ParticleFacePrototype : MonoBehaviour
{
    public enum FaceState { Idle, Low, High }

    [Header("Scene placement")]
    [SerializeField] private Vector3 worldCenter = new Vector3(0f, 2.12f, 0f);
    [SerializeField, Min(100)] private int particleCount = 2400;
    [SerializeField, Min(0.001f)] private float particleSize = 0.022f;

    [Header("Digital cloud")]
    [SerializeField] private bool digitalCloud = false;
    [SerializeField] private bool purpleDigitalFace = false;
    [SerializeField] private bool silverOrb = false;
    [SerializeField, Min(0.001f)] private float digitalDotSize = 0.009f;

    [Header("Motion")]
    [SerializeField, Min(0.01f)] private float cloudRadius = 0.48f;
    [Tooltip("How deep particles extend inward/outward from the loose cloud shell.")]
    [SerializeField, Range(0f, 0.8f)] private float cloudShellThickness = 0.32f;
    [Tooltip("Slow radial movement that keeps the Idle cloud surface alive.")]
    [SerializeField, Range(0f, 0.3f)] private float cloudSurfaceWaveAmplitude = 0.055f;
    [SerializeField, Range(0.05f, 4f)] private float cloudSurfaceWaveSpeed = 0.75f;
    [SerializeField, Min(0.01f)] private float transitionSpeed = 3.2f;
    [SerializeField, Range(0f, 0.5f)] private float lowJitter = 0.16f;
    [SerializeField, Min(0f)] private float lowRecoverySeconds = 1.4f;
    [Tooltip("Keep the tracked face that was available when High began, so later tracking frames cannot thin or wobble the reveal.")]
    [SerializeField] private bool lockFaceTargetDuringHigh = true;
    [SerializeField] private bool enableKeyboardPreview = true;
    [SerializeField] private KeyCode idleKey = KeyCode.I;

    [Header("Colour")]
    [SerializeField] private Color cloudColor = new Color(0.08f, 0.72f, 1f, 0.9f);
    [SerializeField] private Color shadowColor = new Color(0.20f, 0.07f, 0.10f, 0.95f);
    [SerializeField] private Color skinColor = new Color(1f, 0.55f, 0.36f, 0.95f);
    [SerializeField] private Color highlightColor = new Color(1f, 0.88f, 0.67f, 0.95f);

    private ParticleSystem particleSystem;
    private ParticleSystem.Particle[] particles;
    private Vector3[] cloudTargets;
    private Vector3[] faceTargets;
    private Color[] faceColors;
    private Vector3[] lockedFaceTargets;
    private Color[] lockedFaceColors;
    private FaceState state = FaceState.Idle;
    private bool hasTrackedFaceTargets;
    private bool hasLockedHighTarget;
    private float lowStartedAt;
    private Material runtimeMaterial;
    private float faceEffectBlend;
    private Texture2D digitalDotTexture;
    private GameObject orbitRoot;
    private Material orbitMaterial;
    private GameObject silverCore;
    private Material silverCoreMaterial;
    private const int DigitalRows = 48;
    private const int DigitalColumns = 64;

    public int ParticleCount => particleCount;

    private void Awake()
    {
        CreateParticleSystem();
        BuildTargets();
        SubscribeToAuthorityEvents();
    }

    private void OnDestroy()
    {
        var authority = GetComponent<AuthorityVisualController>();
        if (authority != null)
        {
            authority.HighStarted -= OnHighStarted;
            authority.LowStarted -= OnLowStarted;
            authority.SequenceCancelled -= OnSequenceCancelled;
        }
        if (runtimeMaterial != null) Destroy(runtimeMaterial);
        if (digitalDotTexture != null) Destroy(digitalDotTexture);
        if (orbitRoot != null) Destroy(orbitRoot);
        if (orbitMaterial != null) Destroy(orbitMaterial);
        if (silverCore != null) Destroy(silverCore);
        if (silverCoreMaterial != null) Destroy(silverCoreMaterial);
    }

    private void Update()
    {
        if (!enableKeyboardPreview) return;
        if (Input.GetKeyDown(idleKey)) SetState(FaceState.Idle);
    }

    private void LateUpdate()
    {
        if (particles == null) return;
        if (orbitRoot != null)
        {
            orbitRoot.SetActive(state != FaceState.High);
            orbitRoot.transform.localRotation = Quaternion.Euler(0f, Time.time * 12f, Time.time * 8f);
        }

        if (silverCore != null)
        {
            silverCore.SetActive(state != FaceState.High);
            float pulse = 1f + Mathf.Sin(Time.time * 0.8f) * 0.04f;
            silverCore.transform.localScale = Vector3.one * (cloudRadius * 1.55f * pulse);
            silverCore.transform.localRotation = Quaternion.Euler(0f, Time.time * 9f, 0f);
        }

        float blend = 1f - Mathf.Exp(-transitionSpeed * Time.deltaTime);
        if (purpleDigitalFace && runtimeMaterial != null)
        {
            faceEffectBlend = Mathf.Lerp(faceEffectBlend, state == FaceState.High ? 1f : 0f, blend);
            runtimeMaterial.SetFloat("_FaceEffect", faceEffectBlend);
            runtimeMaterial.SetColor("_Tint", cloudColor);
        }
        float breathing = 1f + Mathf.Sin(Time.time * 0.8f) * 0.075f;
        float lowEnvelope = state == FaceState.Low
            ? Mathf.Exp(-(Time.time - lowStartedAt) / Mathf.Max(0.01f, lowRecoverySeconds))
            : 0f;

        for (int i = 0; i < particles.Length; i++)
        {
            Vector3 target;
            Color targetColor;
            if (state == FaceState.High)
            {
                target = hasLockedHighTarget ? lockedFaceTargets[i] : faceTargets[i];
                targetColor = hasLockedHighTarget ? lockedFaceColors[i] : faceColors[i];
                if (purpleDigitalFace && i % 7 == 0 && (Mathf.Abs(target.x) > 0.35f || Mathf.Abs(target.y) > 0.55f))
                {
                    // A small, stable subset drifts away from the portrait and fades,
                    // leaving the central facial landmarks intact.
                    Vector2 outward = new Vector2(target.x, target.y * 0.65f).normalized;
                    float phase = Mathf.Repeat(Time.time * 0.16f + (i * 0.6180339f), 1f);
                    float distance = 0.08f + phase * 0.42f;
                    target += new Vector3(outward.x, outward.y, 0f) * distance;
                    targetColor.a *= (1f - phase) * 0.8f;
                }
            }
            else
            {
                Vector3 direction = cloudTargets[i].sqrMagnitude > 0.0001f
                    ? cloudTargets[i].normalized : Vector3.up;
                float phase = digitalCloud
                    ? direction.y * 5f + Mathf.Atan2(direction.z, direction.x) * 3f
                    : i * 0.6180339f;
                float surfaceWave = (Mathf.Sin(Time.time * cloudSurfaceWaveSpeed + phase) +
                                     Mathf.Sin(Time.time * cloudSurfaceWaveSpeed * 0.53f + phase * 1.7f) * 0.5f)
                                    * cloudSurfaceWaveAmplitude;
                target = cloudTargets[i] * breathing + direction * surfaceWave;
                targetColor = cloudColor;
                if (silverOrb)
                {
                    float shimmer = 0.5f + 0.5f * Mathf.Sin(i * 17.13f + Time.time * 1.7f);
                    float light = Mathf.Lerp(0.25f, 1f, shimmer) * Mathf.Lerp(0.55f, 1f, Mathf.Abs(direction.z));
                    targetColor = new Color(light, light, light, i < 6000 ? 0.75f : 0f);
                }
                else if (digitalCloud)
                {
                    float gradient = Mathf.Clamp01((direction.y + 1f) * 0.5f);
                    targetColor = Color.Lerp(new Color(0.65f, 0.16f, 1f, 0.9f), cloudColor, gradient);
                    if (i >= DigitalRows * DigitalColumns) targetColor.a = 0f;
                }
                if (lowEnvelope > 0f)
                {
                    float lowPhase = Time.time * 9f + i * 0.6180339f;
                    target += new Vector3(Mathf.Sin(lowPhase), Mathf.Cos(lowPhase * 1.31f), Mathf.Sin(lowPhase * 0.73f))
                        * lowJitter * lowEnvelope;
                }
            }

            if (digitalCloud || silverOrb)
                particles[i].startSize = Mathf.Lerp(particles[i].startSize, state == FaceState.High ? particleSize : digitalDotSize, blend);
            particles[i].position = Vector3.Lerp(particles[i].position, target, blend);
            particles[i].startColor = Color.Lerp((Color)particles[i].startColor, targetColor, blend);
        }
        particleSystem.SetParticles(particles, particles.Length);
    }

    public void SetState(FaceState nextState)
    {
        if (nextState == FaceState.Low && state != FaceState.Low) lowStartedAt = Time.time;
        if (nextState == FaceState.High && state != FaceState.High)
        {
            AlignHighFaceToEarMidpoint();
            hasLockedHighTarget = false;
            if (lockFaceTargetDuringHigh && hasTrackedFaceTargets)
                CaptureHighTarget();
        }
        else if (nextState != FaceState.High)
        {
            if (state == FaceState.High && particleSystem != null)
                particleSystem.transform.position = worldCenter;
            hasLockedHighTarget = false;
        }
        state = nextState;
    }

    private void AlignHighFaceToEarMidpoint()
    {
        var authority = GetComponent<AuthorityVisualController>();
        if (particleSystem != null && authority != null && authority.TryGetHighEarMidpoint(out Vector3 midpoint))
            particleSystem.transform.position = midpoint;
    }

    /// <summary>Reserved for the MediaPipe bridge. Arrays must match particleCount.</summary>
    public bool SetFaceTargets(Vector3[] positions, Color[] colours)
    {
        if (positions == null || positions.Length != particleCount ||
            (colours != null && colours.Length != particleCount)) return false;

        for (int i = 0; i < particleCount; i++)
        {
            faceTargets[i] = positions[i];
            faceColors[i] = colours == null ? skinColor : colours[i];
        }
        hasTrackedFaceTargets = true;
        // If High was requested before the first valid camera frame, lock that first
        // usable target rather than allowing later tracking frames to replace it.
        if (state == FaceState.High && lockFaceTargetDuringHigh && !hasLockedHighTarget)
            CaptureHighTarget();
        return true;
    }

    private void CaptureHighTarget()
    {
        if (lockedFaceTargets == null || lockedFaceTargets.Length != particleCount)
        {
            lockedFaceTargets = new Vector3[particleCount];
            lockedFaceColors = new Color[particleCount];
        }
        System.Array.Copy(faceTargets, lockedFaceTargets, particleCount);
        System.Array.Copy(faceColors, lockedFaceColors, particleCount);
        hasLockedHighTarget = true;
    }

    private void OnHighStarted() => SetState(FaceState.High);
    private void OnLowStarted() => SetState(FaceState.Low);
    private void OnSequenceCancelled() => SetState(FaceState.Idle);

    private void SubscribeToAuthorityEvents()
    {
        var authority = GetComponent<AuthorityVisualController>();
        if (authority == null)
        {
            Debug.LogWarning("ParticleFacePrototype needs AuthorityVisualController for voice-driven state changes.", this);
            return;
        }
        authority.HighStarted += OnHighStarted;
        authority.LowStarted += OnLowStarted;
        authority.SequenceCancelled += OnSequenceCancelled;
    }

    private void CreateParticleSystem()
    {
        var host = new GameObject("ParticleFaceSystem (runtime)");
        // The post effect uses this layer as a clean face mask. The particle
        // system still renders normally through the Main Camera's full culling mask.
        host.layer = FaceSafeAnalogGrainEffect.FaceMaskLayer;
        host.transform.position = worldCenter;
        particleSystem = host.AddComponent<ParticleSystem>();
        var main = particleSystem.main;
        main.loop = false;
        main.playOnAwake = false;
        main.maxParticles = particleCount;
        main.startLifetime = 10000f;
        main.startSpeed = 0f;
        main.startSize = particleSize;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Local;
        var emission = particleSystem.emission;
        emission.enabled = false;
        var renderer = particleSystem.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        Shader shader = purpleDigitalFace ? Resources.Load<Shader>("PurpleDigitalFace") : null;
        if (shader == null) shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended") ?? Shader.Find("Sprites/Default");
        if (shader != null)
        {
            runtimeMaterial = new Material(shader) { color = Color.white };
            if (digitalCloud || silverOrb)
            {
                digitalDotTexture = BuildDigitalDotTexture();
                runtimeMaterial.mainTexture = digitalDotTexture;
            }
            renderer.material = runtimeMaterial;
        }
        particleSystem.Emit(particleCount);
        particles = new ParticleSystem.Particle[particleCount];
        particleSystem.GetParticles(particles);
        if (silverOrb)
        {
            CreateOrbits();
            CreateSilverCore();
        }
    }

    private void BuildTargets()
    {
        cloudTargets = new Vector3[particleCount];
        faceTargets = new Vector3[particleCount];
        faceColors = new Color[particleCount];
        Random.InitState(1103);
        for (int i = 0; i < particleCount; i++)
        {
            // Keep the centre open: a loose shell reads as particles, rather than a solid blue disc.
            float radius = cloudRadius * (1f + Random.Range(-cloudShellThickness, cloudShellThickness));
            if (silverOrb)
            {
                cloudTargets[i] = Random.onUnitSphere * cloudRadius * Random.Range(0.86f, 1.04f);
            }
            else if (digitalCloud)
            {
                int dot = i % (DigitalRows * DigitalColumns);
                float latitude = ((dot / DigitalColumns + 0.5f) / DigitalRows - 0.5f) * Mathf.PI;
                float longitude = (dot % DigitalColumns) * (2f * Mathf.PI / DigitalColumns);
                float ring = Mathf.Cos(latitude);
                cloudTargets[i] = new Vector3(ring * Mathf.Cos(longitude), Mathf.Sin(latitude), ring * Mathf.Sin(longitude)) * cloudRadius;
            }
            else cloudTargets[i] = Random.onUnitSphere * radius;
            faceTargets[i] = MakeProceduralFacePoint();
            faceColors[i] = MakeProceduralFaceColour(faceTargets[i]);
            particles[i].position = cloudTargets[i];
            particles[i].startColor = digitalCloud && i >= DigitalRows * DigitalColumns ? Color.clear : cloudColor;
            if (digitalCloud || silverOrb) particles[i].startSize = digitalDotSize;
            particles[i].remainingLifetime = 9999f;
        }
        particleSystem.SetParticles(particles, particleCount);
        FaceSafeAnalogGrainEffect.EnsureOn(Camera.main);
    }

    private void CreateSilverCore()
    {
        Shader shader = Shader.Find("Standard");
        if (shader == null) return;
        silverCore = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        silverCore.name = "Silver orb core";
        silverCore.transform.SetParent(particleSystem.transform, false);
        silverCore.transform.localScale = Vector3.one * (cloudRadius * 1.55f);
        Destroy(silverCore.GetComponent<Collider>());
        silverCoreMaterial = new Material(shader);
        silverCoreMaterial.color = new Color(0.58f, 0.62f, 0.68f, 1f);
        silverCoreMaterial.SetFloat("_Metallic", 0.55f);
        silverCoreMaterial.SetFloat("_Glossiness", 0.8f);
        silverCore.GetComponent<MeshRenderer>().sharedMaterial = silverCoreMaterial;
    }

    private void CreateOrbits()
    {
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) return;
        orbitMaterial = new Material(shader);
        orbitRoot = new GameObject("Silver orb orbital trails");
        orbitRoot.transform.SetParent(particleSystem.transform, false);
        for (int ring = 0; ring < 3; ring++)
        {
            var host = new GameObject("Orbit " + (ring + 1));
            host.transform.SetParent(orbitRoot.transform, false);
            host.transform.localRotation = Quaternion.Euler(55f + ring * 29f, ring * 63f, ring * 47f);
            var line = host.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 128;
            line.widthMultiplier = 0.025f;
            line.sharedMaterial = orbitMaterial;
            line.startColor = line.endColor = new Color(0.75f, 0.84f, 1f, 0.55f);
            float radius = cloudRadius * (1.45f + ring * 0.18f);
            for (int i = 0; i < line.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2f / line.positionCount;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
            }
        }
    }

    private static Texture2D BuildDigitalDotTexture()
    {
        const int size = 32;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x + 0.5f) / size * 2f - 1f;
            float dy = (y + 0.5f) / size * 2f - 1f;
            float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.65f, 1f, Mathf.Sqrt(dx * dx + dy * dy)));
            pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    private Vector3 MakeProceduralFacePoint()
    {
        float latitude = Mathf.Lerp(-1.2f, 1.2f, Random.value);
        float longitude = Mathf.Lerp(-1.25f, 1.25f, Random.value);
        float y = Mathf.Sin(latitude) * 0.92f;
        float side = Mathf.Cos(latitude);
        float x = Mathf.Sin(longitude) * side * 0.68f;
        float z = Mathf.Cos(longitude) * side * 0.34f - 0.05f;

        // Facial relief: nose bridge/tip protrude, eye sockets recede, mouth is subtle.
        float nose = Mathf.Exp(-(x * x * 22f + (y - 0.02f) * (y - 0.02f) * 9f));
        float leftEye = Mathf.Exp(-((x + 0.25f) * (x + 0.25f) * 80f + (y - 0.24f) * (y - 0.24f) * 95f));
        float rightEye = Mathf.Exp(-((x - 0.25f) * (x - 0.25f) * 80f + (y - 0.24f) * (y - 0.24f) * 95f));
        float mouth = Mathf.Exp(-(x * x * 30f + (y + 0.35f) * (y + 0.35f) * 150f));
        z += nose * 0.26f - (leftEye + rightEye) * 0.065f + mouth * 0.025f;
        return new Vector3(x, y, z);
    }

    private Color MakeProceduralFaceColour(Vector3 point)
    {
        float lighting = Mathf.Clamp01(0.55f + point.x * -0.35f + point.y * 0.18f + point.z * 0.55f);
        Color baseColour = Color.Lerp(shadowColor, skinColor, lighting);
        float highlight = Mathf.Clamp01((point.z - 0.1f) * 2.4f);
        return Color.Lerp(baseColour, highlightColor, highlight * 0.45f);
    }
}
