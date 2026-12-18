using UnityEngine;

/// <summary>
/// 溪声（支线旁白气泡）：不阻塞章节推进、不计入光屑计数。
/// 玩家游近时触发一句旁白并收入相册，引导玩家在章节区域内来回探索，拉长一局的节奏。
/// </summary>
public class StreamWhisper : MonoBehaviour
{
    public int chapter = 0;
    public string albumName = "溪声";
    public string line = "";
    public float triggerRadius = 2.4f;
    public Transform visual;

    public bool Triggered { get; private set; }

    ChapterDirector director;
    FishPlayer player;
    Vector3 basePos;
    Vector3 baseScale;
    float phase;
    float phaseSpeed;

    void Awake()
    {
        if (visual == null) visual = transform;
        basePos = visual.localPosition;
        baseScale = visual.localScale;
        phase = Random.value * 6.28f;
        phaseSpeed = Random.Range(0.8f, 1.3f);
    }

    void Start()
    {
        director = FindObjectOfType<ChapterDirector>();
        player = FindObjectOfType<FishPlayer>();
    }

    void Update()
    {
        if (Triggered) return;

        float t = Time.time + phase;
        if (visual != null)
        {
            visual.localPosition = basePos + new Vector3(0f, Mathf.Sin(t * phaseSpeed) * 0.14f, 0f);
            visual.Rotate(Vector3.up, 30f * Time.deltaTime, Space.Self);
            float pulse = 0.8f + Mathf.Sin(t * 2.0f) * 0.2f;
            visual.localScale = baseScale * pulse;
        }

        if (player == null)
        {
            player = FindObjectOfType<FishPlayer>();
            if (player == null) return;
        }
        if (Vector3.Distance(player.transform.position, transform.position) <= triggerRadius)
        {
            Trigger();
        }
    }

    void Trigger()
    {
        if (Triggered) return;
        Triggered = true;
        if (visual != null) visual.gameObject.SetActive(false);
        if (director != null) director.OnWhisper(albumName, line);
    }
}
