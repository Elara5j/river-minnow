using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 水下浮游微粒：跟随玩家的一块粒子体积，缓慢上浮 + 噪声扰动。
/// 用代码配置 ParticleSystem，场景里只挂一个组件即可。
/// </summary>
[RequireComponent(typeof(ParticleSystem))]
public class MoteField : MonoBehaviour
{
    public Transform follow;
    public Material material;
    public Color tint = new Color(0.80f, 0.95f, 1f, 1f);
    public int count = 420;
    public Vector3 box = new Vector3(28f, 9f, 34f);
    public float lifetime = 16f;
    public float size = 0.07f;

    ParticleSystem ps;

    void Awake()
    {
        ps = GetComponent<ParticleSystem>();

        var main = ps.main;
        main.duration = 5f;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = lifetime;
        main.startSpeed = 0.05f;
        main.startSize = size;
        main.startColor = tint;
        main.maxParticles = count;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0f;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = count / lifetime;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = box;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.06f, 0.06f);
        vel.y = new ParticleSystem.MinMaxCurve(0.01f, 0.08f);
        vel.z = new ParticleSystem.MinMaxCurve(0.04f, 0.16f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.18f;
        noise.frequency = 0.25f;
        noise.scrollSpeed = 0.08f;

        var pr = GetComponent<ParticleSystemRenderer>();
        if (material != null) pr.sharedMaterial = material;
        pr.renderMode = ParticleSystemRenderMode.Billboard;
        pr.alignment = ParticleSystemRenderSpace.View;
        pr.shadowCastingMode = ShadowCastingMode.Off;
        pr.receiveShadows = false;

        ps.Play();
    }

    void LateUpdate()
    {
        if (follow != null) transform.position = follow.position;
    }
}
