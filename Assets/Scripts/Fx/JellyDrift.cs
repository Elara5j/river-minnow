using UnityEngine;

/// <summary>水母：伞体收缩呼吸 + 缓慢漂移。</summary>
public class JellyDrift : MonoBehaviour
{
    public float pulseSpeed = 1.1f;
    public float pulseAmount = 0.10f;
    public float driftSpeed = 0.35f;
    public float driftRadius = 0.8f;

    Vector3 basePos;
    Vector3 baseScale;
    float phase;

    void Awake()
    {
        basePos = transform.position;
        baseScale = transform.localScale;
        phase = Random.value * 8f;
    }

    void Update()
    {
        float t = Time.time + phase;
        float pulse = 1f + Mathf.Sin(t * pulseSpeed) * pulseAmount;
        transform.localScale = new Vector3(baseScale.x / pulse, baseScale.y * pulse, baseScale.z / pulse);
        transform.position = basePos + new Vector3(
            Mathf.Sin(t * 0.23f) * driftRadius,
            Mathf.Sin(t * driftSpeed) * 0.5f,
            Mathf.Cos(t * 0.19f) * driftRadius);
    }
}
