using UnityEngine;

/// <summary>水下光柱：缓慢旋转 + 亮度呼吸。</summary>
public class LightShaftDrift : MonoBehaviour
{
    public float rotateSpeed = 3.5f;
    public float flicker = 0.25f;
    public float phase;
    Renderer rd;
    Material mat;
    float baseIntensity = 0.5f;

    void Awake()
    {
        rd = GetComponent<Renderer>();
        if (rd != null)
        {
            mat = rd.material;
            if (mat.HasProperty("_Intensity")) baseIntensity = mat.GetFloat("_Intensity");
        }
        phase = Random.value * 10f;
    }

    void Update()
    {
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
        if (mat != null && mat.HasProperty("_Intensity"))
        {
            float k = 1f + Mathf.Sin(Time.time * 0.9f + phase) * flicker;
            mat.SetFloat("_Intensity", baseIntensity * k);
        }
    }
}
