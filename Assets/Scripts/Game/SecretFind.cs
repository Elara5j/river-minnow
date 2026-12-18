using UnityEngine;

/// <summary>
/// 隐藏秘密：藏在两岸死角、靠近河床的发光小物，需要主动游过去寻找。
/// 不计入主线开门进度，拾取后收入秘密相册并播一句专属旁白。
/// </summary>
public class SecretFind : MonoBehaviour
{
    public int chapter = 0;
    public string secretName = "秘密";
    public string line = "";
    public float triggerRadius = 2.0f;
    public Transform visual;
    public Light halo;

    public bool Collected { get; private set; }

    public System.Action<SecretFind> CollectedEvent;

    FishPlayer player;
    Vector3 basePos;
    Vector3 baseScale;
    float phase;
    MaterialPropertyBlock mpb;

    void Awake()
    {
        if (visual == null) visual = transform;
        basePos = visual.localPosition;
        baseScale = visual.localScale;
        phase = Random.value * 6.28f;
        mpb = new MaterialPropertyBlock();
    }

    void Start()
    {
        player = FindObjectOfType<FishPlayer>();
    }

    void Update()
    {
        if (Collected) return;

        float t = Time.time + phase;
        if (visual != null)
        {
            visual.localPosition = basePos + new Vector3(0f, Mathf.Sin(t * 1.2f) * 0.1f, 0f);
            visual.Rotate(Vector3.up, 36f * Time.deltaTime, Space.Self);
            float pulse = 0.85f + Mathf.Sin(t * 2.4f) * 0.15f;
            visual.localScale = baseScale * pulse;
        }
        if (halo != null) halo.intensity = 0.7f + Mathf.Sin(t * 2.0f) * 0.25f;

        if (player == null)
        {
            player = FindObjectOfType<FishPlayer>();
            if (player == null) return;
        }
        if (Vector3.Distance(player.transform.position, transform.position) <= triggerRadius)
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
}
