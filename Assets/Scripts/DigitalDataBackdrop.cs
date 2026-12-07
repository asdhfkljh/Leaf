using UnityEngine;

/// <summary>Camera-anchored, procedural data-particle field for Test 5.</summary>
[DisallowMultipleComponent]
public sealed class DigitalDataBackdrop : MonoBehaviour
{
    [SerializeField, Min(100)] private int distantPixels = 1100;
    [SerializeField, Min(50)] private int foregroundPixels = 380;
    [SerializeField] private Color backgroundColor = new Color(.006f, .011f, .025f, 1f);
    [SerializeField] private Vector2 horizontalRange = new Vector2(9f, 13f);
    [SerializeField] private Vector2 verticalRange = new Vector2(-6f, 8f);
    [SerializeField] private Vector2 depthRange = new Vector2(9f, 30f);

    private ParticleSystem distant, foreground;
    private ParticleSystem.Particle[] distantParticles, foregroundParticles;
    private Material distantMaterial, foregroundMaterial;
    private readonly Color[] palette =
    {
        new Color(.30f, .92f, 1f, .62f), new Color(.16f, .48f, 1f, .55f),
        new Color(.95f, .26f, .66f, .58f), new Color(.26f, 1f, .60f, .54f),
        new Color(1f, .34f, .26f, .48f), new Color(.72f, .42f, 1f, .52f)
    };

    private void OnEnable()
    {
        Camera camera = Camera.main;
        if (camera == null) { Debug.LogWarning("Digital data backdrop needs a Main Camera.", this); enabled = false; return; }
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = backgroundColor;
        distant = CreateField("Distant data dust", camera.transform, distantPixels, .020f, .075f, .10f, .36f, out distantMaterial);
        foreground = CreateField("Foreground data blocks", camera.transform, foregroundPixels, .035f, .16f, .22f, .85f, out foregroundMaterial);
        distantParticles = Seed(distant, distantPixels, false);
        foregroundParticles = Seed(foreground, foregroundPixels, true);
    }

    private ParticleSystem CreateField(string name, Transform parent, int count, float minSize, float maxSize, float minSpeed, float maxSpeed, out Material material)
    {
        var host = new GameObject(name);
        host.transform.SetParent(parent, false);
        var system = host.AddComponent<ParticleSystem>();
        var main = system.main;
        main.loop = false; main.playOnAwake = false; main.maxParticles = count;
        main.startLifetime = 10000f; main.startSpeed = 0f; main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var emission = system.emission; emission.enabled = false;
        var renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        material = new Material(Shader.Find("Legacy Shaders/Particles/Alpha Blended") ?? Shader.Find("Sprites/Default"));
        material.mainTexture = BuildWhiteTexture();
        renderer.material = material;
        system.Emit(count);
        return system;
    }

    private ParticleSystem.Particle[] Seed(ParticleSystem system, int count, bool foregroundLayer)
    {
        var particles = new ParticleSystem.Particle[count];
        for (int i = 0; i < count; i++)
        {
            particles[i].position = RandomPosition(foregroundLayer);
            particles[i].startColor = palette[Random.Range(0, palette.Length)];
            particles[i].startSize = foregroundLayer ? Random.Range(.035f, .16f) : Random.Range(.020f, .075f);
            particles[i].velocity = new Vector3(0f, -Random.Range(foregroundLayer ? .22f : .10f, foregroundLayer ? .85f : .36f), 0f);
            particles[i].remainingLifetime = particles[i].startLifetime = 10000f;
        }
        system.SetParticles(particles, particles.Length);
        return particles;
    }

    private Vector3 RandomPosition(bool foregroundLayer)
    {
        float x = Random.Range(-horizontalRange.x, horizontalRange.x);
        float y = Random.Range(verticalRange.x, verticalRange.y);
        float z = Random.Range(foregroundLayer ? depthRange.x : depthRange.x + 5f, foregroundLayer ? depthRange.y - 6f : depthRange.y);
        // Keep the central portrait lane comparatively clear.
        if (Mathf.Abs(x) < 1.2f && y > -1.2f && y < 3.6f) x += x < 0 ? -1.5f : 1.5f;
        return new Vector3(x, y, z);
    }

    private void LateUpdate()
    {
        Animate(distant, distantParticles, false);
        Animate(foreground, foregroundParticles, true);
    }

    private void Animate(ParticleSystem system, ParticleSystem.Particle[] particles, bool foregroundLayer)
    {
        if (system == null || particles == null) return;
        for (int i = 0; i < particles.Length; i++)
        {
            if (particles[i].position.y < verticalRange.x)
            {
                particles[i].position = RandomPosition(foregroundLayer);
                particles[i].startColor = palette[Random.Range(0, palette.Length)];
            }
            float flicker = .72f + Mathf.Sin(Time.time * (foregroundLayer ? 4.5f : 2.2f) + i * .73f) * .28f;
            Color c = particles[i].startColor; c.a = (foregroundLayer ? .52f : .36f) * flicker; particles[i].startColor = c;
        }
        system.SetParticles(particles, particles.Length);
    }

    private static Texture2D BuildWhiteTexture()
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        texture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white }); texture.Apply();
        return texture;
    }

    private void OnDisable()
    {
        if (distantMaterial != null) Destroy(distantMaterial);
        if (foregroundMaterial != null) Destroy(foregroundMaterial);
        if (distant != null) Destroy(distant.gameObject);
        if (foreground != null) Destroy(foreground.gameObject);
    }
}
