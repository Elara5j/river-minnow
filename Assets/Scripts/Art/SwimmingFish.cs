using UnityEngine;

/// <summary>
/// 无骨骼的鱼体摆动：直接在顶点上叠加正弦波，越靠尾部振幅越大。
/// 每条鱼在运行时克隆一份网格，互不影响。摆尾节奏与幅度会跟随游速：
/// 游得越快，尾巴摇得越快、摆幅略大；静止时是轻柔的呼吸式摆动。
/// </summary>
public class SwimmingFish : MonoBehaviour
{
    public float tailAmplitude = 0.16f;
    public float frequency = 2.4f;
    public float waveNumber = 2.1f;
    public bool deform = true;

    MeshFilter mf;
    Mesh mesh;
    Vector3[] baseVerts;
    Vector3[] work;
    float[] tailWeight;
    float phase;
    int frame;

    FishPlayer player;

    void Awake()
    {
        mf = GetComponentInChildren<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return;

        mesh = Instantiate(mf.sharedMesh);
        mesh.MarkDynamic();
        mesh.name = mf.sharedMesh.name + "_swim";
        mf.sharedMesh = mesh;

        baseVerts = mesh.vertices;
        work = new Vector3[baseVerts.Length];
        tailWeight = new float[baseVerts.Length];

        float minZ = float.MaxValue, maxZ = float.MinValue;
        for (int i = 0; i < baseVerts.Length; i++)
        {
            minZ = Mathf.Min(minZ, baseVerts[i].z);
            maxZ = Mathf.Max(maxZ, baseVerts[i].z);
        }
        float len = Mathf.Max(0.001f, maxZ - minZ);
        for (int i = 0; i < baseVerts.Length; i++)
        {
            float t = (baseVerts[i].z - minZ) / len; // 0 尾 1 头
            tailWeight[i] = Mathf.Pow(1f - t, 1.7f);
        }

        phase = Random.value * 12f;
        frequency *= Random.Range(0.85f, 1.2f);
        player = GetComponentInParent<FishPlayer>();
    }

    void Update()
    {
        if (!deform || mesh == null) return;

        // 游速系数：0 静止 ~ 1 全速冲刺
        float speed01 = 0.25f;
        if (player != null)
            speed01 = Mathf.Clamp01(player.Velocity.magnitude / 6f);

        float beat = frequency * (1f + speed01 * 1.4f);
        float ampScale = 1f + speed01 * 0.55f;
        float t = Time.time * beat + phase;

        for (int i = 0; i < baseVerts.Length; i++)
        {
            float w = tailWeight[i];
            float amp = tailAmplitude * ampScale * w * transform.lossyScale.z;
            float wave = Mathf.Sin(t + w * waveNumber * Mathf.PI);
            work[i] = baseVerts[i] + new Vector3(
                amp * wave,
                amp * 0.18f * Mathf.Sin(t * 0.7f + 1.3f),
                -Mathf.Abs(wave) * amp * 0.12f);
        }
        mesh.vertices = work;
        frame++;
        if ((frame & 1) == 0) mesh.RecalculateNormals();
    }
}
