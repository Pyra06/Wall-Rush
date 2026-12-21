using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Only the active route owns scenery meshes. Replaying the same theme keeps its scroll phase.</summary>
public sealed class SideWorld
{
    private readonly Transform root, horizon;
    private readonly Material horizonMat, particleMat;
    private readonly Mesh horizonMesh;
    private readonly ParticleSystem ambient;
    private MoonlitCauseway causeway;
    private ThemeFx fx;

    public SideWorld(Transform parent, Shader fxShader, Texture2D dot)
    {
        root = new GameObject("SideWorld").transform;
        root.SetParent(parent, false);
        horizonMat = new Material(fxShader) { mainTexture = dot };
        particleMat = new Material(fxShader) { mainTexture = dot };
        horizonMesh = GameJuice.QuadMesh(Vector3.right * 0.5f, Vector3.up * 0.5f);
        horizon = GameJuice.NewMesh("HorizonGlow", root, horizonMesh, horizonMat, 5).transform;
        horizon.position = new Vector3(0f, 0.38f, 13f);
        horizon.localScale = new Vector3(32f, 6.5f, 1f);
        ambient = GameJuice.NewParticles("Ambient", root, particleMat, 9, 120, 6f, 1f, 0.15f);
        GameJuice.FadeInOut(ambient);
    }

    public void Dispose()
    {
        causeway?.Dispose();
        Object.Destroy(horizonMesh);
        Object.Destroy(horizonMat);
        Object.Destroy(particleMat);
    }

    public void ResetAir() => causeway?.ResetAir();
    public void GatePulse() => causeway?.GatePulse();

    public void SetTheme(ThemeFx theme, bool light)
    {
        if (theme != fx)
        {
            causeway?.Dispose();
            fx = theme;
            causeway = new MoonlitCauseway(root, horizonMat.mainTexture, fx);
        }
        ResetAir();
        Color tint = fx.world == World.Citadel ? ThemeFx.RGB(0xb071dd) : fx.lamp;
        tint.a = fx.world == World.Citadel ? 0.091f : fx.world == World.Bloom ? 0.042f : light ? 0.036f : 0.105f;
        horizonMat.color = tint;
        particleMat.SetFloat("_DstBlend", (float)(light ? BlendMode.OneMinusSrcAlpha : BlendMode.One));
        ambient.Clear();
        var main = ambient.main;
        var emission = ambient.emission;
        var noise = ambient.noise;
        noise.enabled = true;
        noise.frequency = 0.35f;
        Color c = fx.ambientColor;
        c.a = light ? 0.85f : 0.75f;
        GameJuice.SetColor(ambient, c);

        void Setup(float rate, Vector3 pos, Vector3 box, Vector3 direction, float speedMin, float speedMax, float sizeMin, float sizeMax, float life, float wobble)
        {
            emission.rateOverTime = rate;
            ambient.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(direction, Mathf.Abs(direction.y) > 0.9f ? Vector3.forward : Vector3.up));
            GameJuice.SetBox(ambient, box);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startLifetime = life;
            noise.strength = wobble;
        }

        switch (fx.ambient)
        {
            case Ambient.Snow: Setup(24, new(0, 9, -12), new(22, 44, 1), new(0.1f, -1, -0.5f), 2.5f, 4.5f, 0.08f, 0.24f, 4, 0.6f); break;
            case Ambient.Embers: Setup(13, new(0, -1, -12), new(22, 40, 1), new(0, 1, -0.4f), 1.2f, 3, 0.06f, 0.17f, 4, 0.8f); break;
            case Ambient.Bubbles: Setup(9, new(0, -1.2f, -12), new(22, 40, 1), new(0, 1, -0.25f), 1.2f, 2.8f, 0.1f, 0.28f, 4.5f, 0.5f); break;
            case Ambient.Petals: Setup(14, new(0, 8, -10), new(20, 40, 1), new(0.45f, -1, -0.5f), 1.6f, 3, 0.14f, 0.3f, 5, 1.1f); break;
            case Ambient.Spores: Setup(14, new(0, -0.6f, -12), new(24, 44, 1), new(0, 1, -0.3f), 0.4f, 1.4f, 0.1f, 0.28f, 5.5f, 0.9f); break;
            case Ambient.Sand: Setup(22, new(-9, 0.6f, -10), new(40, 4, 1), new(1, 0.08f, -0.5f), 6, 10, 0.05f, 0.13f, 2.6f, 0.8f); break;
            default: emission.rateOverTime = 0; break;
        }
    }

    public void Tick(float speed, bool rush, bool running)
    {
        if (causeway == null) return;
        causeway.Scroll(speed * Time.deltaTime);
        causeway.Airflow(Mathf.InverseLerp(15f, 50f, speed), running, rush);
    }
}
