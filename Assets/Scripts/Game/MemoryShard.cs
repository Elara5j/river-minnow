using UnityEngine;

/// <summary>
/// 光屑（记忆碎片）：悬浮、旋转、呼吸发光，玩家靠近即被收集。
/// 只有当前章节的光屑可被收集，其余隐藏。
/// </summary>
public class MemoryShard : MonoBehaviour
{
    public int chapter = 0;
    public int index = 0;
    public string memoryName = "光屑";
    public Transform visual;
    public Renderer glowRenderer;
    public Light halo;
    public float pickupRadius = 1.9f;

    public bool Collected { get; private set; }
    public bool Armed { get; private set; }

    public System.Action<MemoryShard> CollectedEvent;

    Vector3 basePos;
    Vector3 baseScale;
    float phase;
    MaterialPropertyBlock mpb;
    FishPlayer player;

    void Awake()
    {
        if (visual == null) visual = transform;
        basePos = visual.localPosition;
        baseScale = visual.localScale;
        phase = Random.value * 6.28f;
        mpb = new MaterialPropertyBlock();
        SetArmed(false);
    }

    void Start()
    {
        player = FindObjectOfType<FishPlayer>();
    }

    public void SetArmed(bool armed)
    {
        Armed = armed;
        if (visual != null) visual.gameObject.SetActive(armed && !Collected);
        if (halo != null) halo.enabled = armed && !Collected;
    }

    void Update()
    {
        if (Collected) return;

        float t = Time.time + phase;
        if (visual != null)
        {
            visual.localPosition = basePos + new Vector3(0f, Mathf.Sin(t * 1.4f) * 0.12f, 0f);
            visual.Rotate(Vector3.up, 42f * Time.deltaTime, Space.Self);
            float pulse = 0.85f + Mathf.Sin(t * 2.6f) * 0.15f;
            visual.localScale = baseScale * pulse;
        }

        if (glowRenderer != null)
        {
            glowRenderer.GetPropertyBlock(mpb);
            mpb.SetFloat("_Intensity", 1.6f + Mathf.Sin(t * 2.6f) * 0.6f);
            glowRenderer.SetPropertyBlock(mpb);
        }
        if (halo != null) halo.intensity = 0.9f + Mathf.Sin(t * 2.2f) * 0.3f;

        if (!Armed) return;
        if (player == null)
        {
            player = FindObjectOfType<FishPlayer>();
            if (player == null) return;
        }
        if (Vector3.Distance(player.transform.position, transform.position) <= pickupRadius)
        {
            Collect();
        }
    }

    void Collect()
    {
        if (Collected) return;
        Collected = true;
        if (halo != null) halo.enabled = false;
        if (visual != null) visual.gameObject.SetActive(false);
        CollectedEvent?.Invoke(this);
    }

    /// <summary>重新开始游戏时复位。</summary>
    public void ResetShard()
    {
        Collected = false;
        SetArmed(false);
    }
}
