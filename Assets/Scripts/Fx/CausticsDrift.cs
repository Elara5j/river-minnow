using UnityEngine;

/// <summary>贴地焦散纹理滚动（水下光斑）。</summary>
public class CausticsDrift : MonoBehaviour
{
    public Vector2 speed = new Vector2(0.012f, 0.02f);
    public float pulse = 0.15f;
    Renderer rd;
    Material mat;
    float baseIntensity = 1f;

    void Awake()
    {
        rd = GetComponent<Renderer>();
        if (rd != null)
        {
            mat = rd.material; // 实例化，避免污染共享材质
            if (mat.HasProperty("_Intensity")) baseIntensity = mat.GetFloat("_Intensity");
        }
    }

    void Update()
    {
        if (mat == null) return;
        float t = Time.time;
        mat.mainTextureOffset = new Vector2(t * speed.x, t * speed.y);
        if (mat.HasProperty("_Intensity"))
            mat.SetFloat("_Intensity", baseIntensity * (1f + Mathf.Sin(t * 0.7f) * pulse));
    }
}
