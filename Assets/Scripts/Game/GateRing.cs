using UnityEngine;

/// <summary>
/// 光门：未开启时有一道看不见的水墙拦住去路，开启后光环变亮、水墙消失。
/// </summary>
public class GateRing : MonoBehaviour
{
    public int chapter = 0;
    public Renderer ringRenderer;
    public Renderer auraRenderer;
    public Light gateLight;
    public Collider barrier;

    public bool IsOpen { get; private set; }

    float openAmount;
    MaterialPropertyBlock mpb;
    float phase;

    void Awake()
    {
        mpb = new MaterialPropertyBlock();
        phase = Random.value * 5f;
        ApplyVisual(0f);
    }

    public void SetOpen(bool open)
    {
        IsOpen = open;
        if (barrier != null) barrier.enabled = !open;
        if (gateLight != null) gateLight.enabled = true;
    }

    void Update()
    {
        float target = IsOpen ? 1f : 0f;
        openAmount = Mathf.MoveTowards(openAmount, target, Time.deltaTime * 1.4f);

        float t = Time.time + phase;
        if (ringRenderer != null)
        {
            ringRenderer.GetPropertyBlock(mpb);
            mpb.SetFloat("_Intensity", Mathf.Lerp(0.25f, 2.6f, openAmount) + Mathf.Sin(t * 2f) * 0.2f);
            ringRenderer.SetPropertyBlock(mpb);
            ringRenderer.transform.Rotate(Vector3.forward, (IsOpen ? 26f : 7f) * Time.deltaTime, Space.Self);
        }

        ApplyVisual(openAmount);

        if (gateLight != null)
        {
            gateLight.intensity = Mathf.Lerp(0.35f, 2.6f, openAmount) + Mathf.Sin(t * 1.7f) * 0.15f;
        }
    }

    void ApplyVisual(float amount)
    {
        if (auraRenderer != null)
        {
            Color c = Color.Lerp(new Color(0.25f, 0.45f, 0.55f), new Color(0.75f, 1f, 1f), amount);
            auraRenderer.GetPropertyBlock(mpb);
            mpb.SetColor("_Color", c);
            mpb.SetFloat("_Intensity", Mathf.Lerp(0.25f, 1.1f, amount));
            auraRenderer.SetPropertyBlock(mpb);
        }
    }

    public void ResetGate()
    {
        IsOpen = false;
        openAmount = 0f;
        if (barrier != null) barrier.enabled = true;
    }
}
