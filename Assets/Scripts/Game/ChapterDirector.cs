using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// 剧情导演：五章流程（标题卡 → 台词 → 收集光屑 → 光门开启 → 进入下一章），
/// 结尾字幕 + 按 R 重开。所有章节数据来自 WorldPlan，与场景里摆放的物件一一对应。
/// </summary>
public class ChapterDirector : MonoBehaviour
{
    public FishPlayer player;
    public HudController hud;
    public AudioDirector audioDirector;
    public MemoryShard[] shards = new MemoryShard[0];
    public GateRing[] gates = new GateRing[0];
    public SecretFind[] secrets = new SecretFind[0];
    public NpcTalk[] npcs = new NpcTalk[0];

    int chapterIndex = -1;
    int collectedInChapter;
    int secretsCollected;
    int totalShards;
    int maxChapterPassed;
    bool finished;

    void Start()
    {
        for (int i = 0; i < shards.Length; i++)
        {
            if (shards[i] == null) continue;
            shards[i].CollectedEvent += OnShardCollected;
            shards[i].SetArmed(false);
        }
        for (int i = 0; i < gates.Length; i++)
        {
            if (gates[i] != null) gates[i].SetOpen(false);
        }
        for (int i = 0; i < secrets.Length; i++)
        {
            if (secrets[i] == null) continue;
            secrets[i].CollectedEvent += OnSecret;
        }
        for (int i = 0; i < npcs.Length; i++)
        {
            if (npcs[i] == null) continue;
            npcs[i].TalkedEvent += OnNpcTalk;
            npcs[i].NpcPromptChanged += OnNpcPrompt;
        }
        StartCoroutine(RunGame());
    }

    IEnumerator RunGame()
    {
        yield return new WaitForSeconds(0.2f);
        yield return hud.FadeTo(0f, 1.4f);

        for (int i = 0; i < WorldPlan.Chapters.Length; i++)
        {
            yield return PlayChapter(i);
        }

        yield return Ending();
    }

    IEnumerator PlayChapter(int index)
    {
        chapterIndex = index;
        collectedInChapter = 0;
        var ch = WorldPlan.Chapters[index];

        // 只激活当前章节的光屑，关闭尚未开启的光门
        for (int i = 0; i < shards.Length; i++)
        {
            if (shards[i] == null) continue;
            shards[i].SetArmed(shards[i].chapter == index && !shards[i].Collected);
        }
        for (int i = 0; i < gates.Length; i++)
        {
            if (gates[i] == null) continue;
            if (gates[i].chapter < index) gates[i].SetOpen(true);
            else if (gates[i].chapter == index) gates[i].SetOpen(false);
        }

        hud.SetChapter(index, ch.title, ch.subtitle);
        hud.SetShards(0, ch.shards);
        hud.SetObjective("");
        hud.HideEnding();

        yield return hud.ShowTitleCard(ch.title, ch.subtitle, 2.2f);

        for (int i = 0; i < ch.lines.Length; i++)
        {
            yield return hud.Say(ch.lines[i]);
        }

        hud.SetObjective(ch.objective);
        yield return hud.Hint("靠近发光的「光屑」即可收集　·　Tab 查看记忆", 3.2f);

        // 等待收集完成
        float timeout = 300f;
        while (collectedInChapter < ch.shards && timeout > 0f)
        {
            timeout -= Time.deltaTime;
            yield return null;
        }

        hud.SetObjective("光门已开启，向光游去");
        hud.SetShards(ch.shards, ch.shards);
        if (audioDirector != null) audioDirector.PlayGate();
        for (int i = 0; i < gates.Length; i++)
        {
            if (gates[i] != null && gates[i].chapter == index) gates[i].SetOpen(true);
        }
        yield return hud.Hint("穿过前方在水中的光环", 2.6f);

        // 等待玩家穿过光门
        float gateZ = ch.gateZ;
        while (player != null && player.transform.position.z < gateZ - 1.5f)
        {
            yield return null;
        }

        maxChapterPassed = index + 1;
        CheckAchievements();
        yield return hud.FadeTo(1f, 0.9f);
        yield return new WaitForSeconds(0.5f);
    }

    void OnShardCollected(MemoryShard shard)
    {
        collectedInChapter++;
        totalShards++;
        var ch = WorldPlan.Chapters[Mathf.Clamp(chapterIndex, 0, WorldPlan.Chapters.Length - 1)];
        hud.SetShards(collectedInChapter, ch.shards);
        if (audioDirector != null) audioDirector.PlayCollect();
        hud.AddAlbum(shard.memoryName);
        StartCoroutine(hud.Say("「" + shard.memoryName + "」", 0.4f));
        CheckAchievements();
    }

    /// <summary>支线旁白（溪声）触发：收入相册并播一句旁白，不影响章节收集进度。</summary>
    public void OnWhisper(string albumName, string line)
    {
        if (hud == null) return;
        hud.AddAlbum(albumName);
        if (!string.IsNullOrEmpty(line)) StartCoroutine(hud.Say(line, 0.6f));
    }

    /// <summary>隐藏秘密拾取：计入秘密相册、更新计数并播专属旁白，不影响主线开门。</summary>
    public void OnSecret(SecretFind secret)
    {
        if (hud == null) return;
        secretsCollected++;
        hud.SetSecrets(secretsCollected, secrets.Length);
        hud.AddAlbum(secret.secretName);
        if (!string.IsNullOrEmpty(secret.line)) StartCoroutine(hud.Say(secret.line, 0.5f));
        CheckAchievements();
    }

    readonly HashSet<string> chattedNpcs = new HashSet<string>();
    readonly HashSet<int> sideChatted = new HashSet<int>();
    int sideQuestCount;

    /// <summary>NPC 对话：推送带名字的台词，首次交谈收入相册；支线迷途鱼计入支线进度。</summary>
    public void OnNpcTalk(NpcTalk npc)
    {
        if (hud == null) return;
        hud.SayNamed(npc.npcName, npc.line);
        if (chattedNpcs.Add(npc.npcName)) hud.AddAlbum(npc.npcName);
        if (npc.sideQuest && sideChatted.Add(npc.sideIndex))
        {
            sideQuestCount++;
            hud.SetSideQuest(sideQuestCount, WorldPlan.SideQuestFish.Length);
            CheckAchievements();
        }
    }

    /// <summary>NPC 靠近/离开：刷新 HUD 上的交互提示。</summary>
    public void OnNpcPrompt(NpcTalk npc, bool inRange)
    {
        if (hud == null) return;
        hud.SetNpcPrompt(inRange ? "按 E 与「" + npc.npcName + "」对话" : "");
    }

    /// <summary>根据章节进度、光屑/秘密数量、结局判定并解锁成就，重复解锁由 HUD 去重。</summary>
    void CheckAchievements()
    {
        if (hud == null) return;
        foreach (var a in WorldPlan.Achievements)
        {
            bool met = false;
            switch (a.kind)
            {
                case "chapter": met = maxChapterPassed >= a.threshold; break;
                case "ending": met = finished; break;
                case "secret": met = secretsCollected >= a.threshold; break;
                case "shard": met = totalShards >= a.threshold; break;
                case "side": met = sideQuestCount >= a.threshold; break;
            }
            if (met) hud.UnlockAchievement(a.id, a.title, a.desc);
        }
    }

    IEnumerator Ending()
    {
        finished = true;
        CheckAchievements();
        hud.SetObjective("");
        hud.SetShards(0, 0);
        if (audioDirector != null) audioDirector.PlayFinale();

        yield return hud.FadeTo(1f, 1.2f);
        hud.HideEnding();
        yield return hud.FadeTo(0f, 0.8f);

        yield return hud.ShowEnding(WorldPlan.EndingLines);

        while (true)
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                yield break;
            }
            if (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                yield break;
            }
            yield return null;
        }
    }

    public bool IsFinished => finished;
}
