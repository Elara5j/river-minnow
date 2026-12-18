using UnityEngine;

/// <summary>
/// 河道几何与水流的唯一真相来源：地形网格、玩家边界、水流推动都从这里取数据。
/// 水面固定在 y = 0，河床在 -2.6 ~ -4.6 之间，河岸向上抬到 +6。
/// </summary>
public static class RiverProfile
{
    public const float WaterY = 0f;
    public const float StartZ = -22f;
    public const float EndZ = 250f;
    public const float SpawnZ = -14f;

    public static float HalfWidth(float z)
    {
        float t = Mathf.InverseLerp(StartZ, EndZ, z);
        return Mathf.Lerp(9.5f, 25f, Mathf.SmoothStep(0f, 1f, t));
    }

    public static float BedLevel(float z)
    {
        float t = Mathf.InverseLerp(StartZ, EndZ, z);
        float bed = Mathf.Lerp(-2.6f, -3.5f, t);
        // 第三章深潭
        float pool = Mathf.Exp(-Mathf.Pow((z - 90f) / 16f, 2f)) * -1.5f;
        // 第二章乱石滩略浅
        float rapids = Mathf.Exp(-Mathf.Pow((z - 50f) / 11f, 2f)) * 0.55f;
        return bed + pool + rapids;
    }

    public static float Height(float x, float z)
    {
        float hw = HalfWidth(z);
        float d = Mathf.Abs(x) / hw;
        float bed = BedLevel(z);
        float h;

        if (d <= 1f)
        {
            h = Mathf.Lerp(bed, -0.45f, Mathf.Pow(d, 2.4f));
        }
        else
        {
            float t = Mathf.Clamp01((d - 1f) / 0.6f);
            h = -0.45f + Mathf.Pow(t, 1.65f) * 6.4f;
        }

        // 河床细碎起伏
        float ripple = (Mathf.PerlinNoise(x * 0.19f + 7.3f, z * 0.10f + 3.1f) - 0.5f) * 0.5f;
        float channelMask = 1f - Mathf.Clamp01(Mathf.Abs(x) / hw);
        h += ripple * channelMask;

        // 河岸横向起伏
        if (d > 1f)
        {
            h += (Mathf.PerlinNoise(x * 0.07f, z * 0.07f) - 0.5f) * 1.4f * Mathf.Clamp01(d - 1f);
        }
        return h;
    }

    /// <summary>水流：整体向 +Z，第二章有湍流加速，靠近岸边会被推回河心。</summary>
    public static Vector3 Current(Vector3 p)
    {
        float t = Mathf.InverseLerp(StartZ, EndZ, p.z);
        float baseFlow = Mathf.Lerp(0.45f, 1.15f, t);
        float rapids = Mathf.Exp(-Mathf.Pow((p.z - 50f) / 11f, 2f)) * 1.5f;
        float swirl = Mathf.Sin(p.z * 0.28f + p.x * 0.4f) * 0.28f;
        return new Vector3(swirl, 0f, baseFlow + rapids);
    }

    public static float ClampedX(float x, float z, float margin = 1.1f)
    {
        float limit = Mathf.Max(1.2f, HalfWidth(z) - margin);
        return Mathf.Clamp(x, -limit, limit);
    }

    /// <summary>检查一个位置是否在可游动的河道内。</summary>
    public static bool InChannel(Vector3 p, float margin = 1.3f)
    {
        return Mathf.Abs(p.x) < HalfWidth(p.z) - margin && p.z > StartZ + 2f && p.z < EndZ - 6f;
    }
}
