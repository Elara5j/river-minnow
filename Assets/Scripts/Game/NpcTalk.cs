using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 沿途可对话的 NPC 小鱼：靠近后按 E（手柄西键）与其交谈，台词由 Director 推送到 HUD。
/// 可重复对话，但带短冷却避免同一句话刷屏。外观与普通鱼群的差异由场景生成器负责。
/// </summary>
public class NpcTalk : MonoBehaviour
{
    public string npcName = "小鱼";
    public string line = "";
    public float triggerRadius = 2.6f;
    public Transform visual;

    /// <summary>是否为支线迷途小鱼；用于 Director 统计支线进度、解锁支线成就。</summary>
    public bool sideQuest = false;
    public int sideIndex = -1;

    public System.Action<NpcTalk> TalkedEvent;

    FishPlayer player;
    float cooldown;
    bool inRange;

    void Start()
    {
        player = FindObjectOfType<FishPlayer>();
    }

    void Update()
    {
        if (player == null)
        {
            player = FindObjectOfType<FishPlayer>();
            if (player == null) return;
        }

        if (cooldown > 0f) cooldown -= Time.deltaTime;

        float dist = Vector3.Distance(player.transform.position, transform.position);
        bool nowInRange = dist <= triggerRadius;

        if (nowInRange != inRange)
        {
            inRange = nowInRange;
            NpcPromptChanged?.Invoke(this, inRange);
        }

        if (inRange && cooldown <= 0f && TalkPressed())
        {
            cooldown = 2.5f;
            TalkedEvent?.Invoke(this);
        }
    }

    bool TalkPressed()
    {
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) return true;
        if (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame) return true;
        return false;
    }

    /// <summary>靠近/离开提示变更回调（HUD 用来刷新交互提示）。</summary>
    public System.Action<NpcTalk, bool> NpcPromptChanged;
}
