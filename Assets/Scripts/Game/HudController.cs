using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

/// <summary>
/// 全部 UI 在运行时用 UGUI 搭建，不依赖预制体：章节标题、目标、光屑计数、字幕、
/// 体力条、记忆相册、片尾字幕、转场黑幕。
/// </summary>
public class HudController : MonoBehaviour
{
    public FishPlayer player;

    Font font;
    Canvas canvas;
    Image fadeImage;
    CanvasGroup fadeGroup;
    CanvasGroup titleGroup;
    CanvasGroup dialogueGroup;
    CanvasGroup hintGroup;
    CanvasGroup endingGroup;

    Text chapterLabel;
    Text titleText;
    Text subtitleText;
    Text objectiveText;
    Text shardText;
    Text secretText;
    Text sideQuestText;
    Text dialogueText;
    Text hintText;
    Text npcPromptText;
    CanvasGroup npcPromptGroup;
    Text perspectiveText;
    Text endingText;
    RectTransform staminaFill;
    GameObject albumPanel;
    Text albumText;
    GameObject achievementPanel;
    Text achievementText;
    CanvasGroup toastGroup;
    Text toastText;

    readonly List<string> albumEntries = new List<string>();
    readonly List<string> unlockedAchievements = new List<string>();
    bool albumVisible;
    bool achievementVisible;
    Coroutine hintCo;
    Coroutine dialogueCo;
    Coroutine toastCo;

    void Awake()
    {
        font = LoadFont();
        BuildUI();
        SetShards(0, 0);
        SetObjective("");
        fadeGroup.alpha = 1f;
        hintGroup.alpha = 0f;
        dialogueGroup.alpha = 0f;
        titleGroup.alpha = 0f;
        endingGroup.alpha = 0f;
        albumPanel.SetActive(false);
        achievementPanel.SetActive(false);
    }

    static Font LoadFont()
    {
        Font f = Resources.Load<Font>("GameFont");
        if (f != null) return f;
        f = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei", "微软雅黑", "SimHei", "Noto Sans CJK SC", "Source Han Sans SC", "Droid Sans Fallback", "Arial" }, 32);
        if (f != null) return f;
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    // ==================== 构建 ====================

    RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    Text MakeText(Transform parent, string name, int size, TextAnchor anchor, Color color)
    {
        var rt = NewRect(name, parent);
        var txt = rt.gameObject.AddComponent<Text>();
        txt.font = font;
        txt.fontSize = size;
        txt.alignment = anchor;
        txt.color = color;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        txt.raycastTarget = false;
        var outline = rt.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0.05f, 0.08f, 0.75f);
        outline.effectDistance = new Vector2(1.6f, -1.6f);
        return txt;
    }

    Image MakePanel(Transform parent, string name, Color color)
    {
        var rt = NewRect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static void Stretch(RectTransform rt, float left, float right, float top, float bottom)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    void BuildUI()
    {
        var canvasGo = new GameObject("Canvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        RectTransform root = canvasGo.GetComponent<RectTransform>();

        // 章节标签（左上）
        chapterLabel = MakeText(root, "ChapterLabel", 20, TextAnchor.UpperLeft, new Color(0.75f, 0.92f, 1f, 0.85f));
        chapterLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
        chapterLabel.rectTransform.anchorMax = new Vector2(0f, 1f);
        chapterLabel.rectTransform.pivot = new Vector2(0f, 1f);
        chapterLabel.rectTransform.anchoredPosition = new Vector2(64f, -52f);
        chapterLabel.rectTransform.sizeDelta = new Vector2(700f, 36f);

        objectiveText = MakeText(root, "Objective", 24, TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.92f));
        objectiveText.rectTransform.anchorMin = new Vector2(0f, 1f);
        objectiveText.rectTransform.anchorMax = new Vector2(0f, 1f);
        objectiveText.rectTransform.pivot = new Vector2(0f, 1f);
        objectiveText.rectTransform.anchoredPosition = new Vector2(64f, -86f);
        objectiveText.rectTransform.sizeDelta = new Vector2(900f, 80f);

        // 光屑计数（右上）
        shardText = MakeText(root, "Shards", 26, TextAnchor.UpperRight, new Color(1f, 0.92f, 0.66f, 0.95f));
        shardText.rectTransform.anchorMin = new Vector2(1f, 1f);
        shardText.rectTransform.anchorMax = new Vector2(1f, 1f);
        shardText.rectTransform.pivot = new Vector2(1f, 1f);
        shardText.rectTransform.anchoredPosition = new Vector2(-64f, -52f);
        shardText.rectTransform.sizeDelta = new Vector2(420f, 40f);

        // 秘密计数（右上，光屑下方）
        secretText = MakeText(root, "Secrets", 22, TextAnchor.UpperRight, new Color(0.78f, 0.92f, 1f, 0.9f));
        secretText.rectTransform.anchorMin = new Vector2(1f, 1f);
        secretText.rectTransform.anchorMax = new Vector2(1f, 1f);
        secretText.rectTransform.pivot = new Vector2(1f, 1f);
        secretText.rectTransform.anchoredPosition = new Vector2(-64f, -92f);
        secretText.rectTransform.sizeDelta = new Vector2(420f, 32f);

        // 支线计数（右上，秘密下方）
        sideQuestText = MakeText(root, "SideQuest", 22, TextAnchor.UpperRight, new Color(0.86f, 1f, 0.82f, 0.9f));
        sideQuestText.rectTransform.anchorMin = new Vector2(1f, 1f);
        sideQuestText.rectTransform.anchorMax = new Vector2(1f, 1f);
        sideQuestText.rectTransform.pivot = new Vector2(1f, 1f);
        sideQuestText.rectTransform.anchoredPosition = new Vector2(-64f, -124f);
        sideQuestText.rectTransform.sizeDelta = new Vector2(420f, 32f);

        // 体力条（左下）
        var staminaBg = MakePanel(root, "StaminaBg", new Color(0f, 0.08f, 0.1f, 0.45f));
        staminaBg.rectTransform.anchorMin = new Vector2(0f, 0f);
        staminaBg.rectTransform.anchorMax = new Vector2(0f, 0f);
        staminaBg.rectTransform.pivot = new Vector2(0f, 0f);
        staminaBg.rectTransform.anchoredPosition = new Vector2(64f, 56f);
        staminaBg.rectTransform.sizeDelta = new Vector2(260f, 12f);

        var fillGo = NewRect("StaminaFill", staminaBg.transform);
        var fillImg = fillGo.gameObject.AddComponent<Image>();
        fillImg.color = new Color(0.55f, 0.92f, 1f, 0.85f);
        fillImg.raycastTarget = false;
        staminaFill = fillGo;
        staminaFill.anchorMin = new Vector2(0f, 0f);
        staminaFill.anchorMax = new Vector2(1f, 1f);
        staminaFill.offsetMin = Vector2.zero;
        staminaFill.offsetMax = Vector2.zero;
        staminaFill.pivot = new Vector2(0f, 0.5f);

        var staminaLabel = MakeText(root, "StaminaLabel", 16, TextAnchor.LowerLeft, new Color(0.8f, 0.95f, 1f, 0.7f));
        staminaLabel.rectTransform.anchorMin = new Vector2(0f, 0f);
        staminaLabel.rectTransform.anchorMax = new Vector2(0f, 0f);
        staminaLabel.rectTransform.pivot = new Vector2(0f, 0f);
        staminaLabel.rectTransform.anchoredPosition = new Vector2(64f, 74f);
        staminaLabel.rectTransform.sizeDelta = new Vector2(300f, 22f);
        staminaLabel.text = "体力（Shift 冲刺）";

        // 视角模式标识（右下）：第三人称 / 第一人称
        perspectiveText = MakeText(root, "Perspective", 18, TextAnchor.LowerRight, new Color(0.85f, 0.95f, 1f, 0.85f));
        perspectiveText.rectTransform.anchorMin = new Vector2(1f, 0f);
        perspectiveText.rectTransform.anchorMax = new Vector2(1f, 0f);
        perspectiveText.rectTransform.pivot = new Vector2(1f, 0f);
        perspectiveText.rectTransform.anchoredPosition = new Vector2(-64f, 56f);
        perspectiveText.rectTransform.sizeDelta = new Vector2(300f, 26f);
        perspectiveText.text = "第三人称（V 切换视角）";

        // 操作提示（左下偏上）
        var help = MakeText(root, "Help", 16, TextAnchor.LowerLeft, new Color(0.75f, 0.9f, 1f, 0.55f));
        help.rectTransform.anchorMin = new Vector2(0f, 0f);
        help.rectTransform.anchorMax = new Vector2(0f, 0f);
        help.rectTransform.pivot = new Vector2(0f, 0f);
        help.rectTransform.anchoredPosition = new Vector2(64f, 104f);
        help.rectTransform.sizeDelta = new Vector2(900f, 26f);
        help.text = "WASD 游动 · 鼠标转向 · 空格上浮 · C 下潜 · Shift 冲刺 · Tab 记忆 · Esc 释放鼠标";

        // 字幕（底部）
        var dialogueBg = MakePanel(root, "DialogueBg", new Color(0.02f, 0.06f, 0.08f, 0.42f));
        dialogueBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        dialogueBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        dialogueBg.rectTransform.pivot = new Vector2(0.5f, 0f);
        dialogueBg.rectTransform.anchoredPosition = new Vector2(0f, 150f);
        dialogueBg.rectTransform.sizeDelta = new Vector2(1360f, 96f);
        dialogueBg.gameObject.AddComponent<CanvasGroup>();
        dialogueGroup = dialogueBg.gameObject.GetComponent<CanvasGroup>();
        dialogueGroup.alpha = 0f;

        dialogueText = MakeText(dialogueBg.transform, "Dialogue", 26, TextAnchor.MiddleCenter, Color.white);
        Stretch(dialogueText.rectTransform, 40f, 40f, 12f, 12f);

        // 提示（屏幕中下）
        hintText = MakeText(root, "Hint", 22, TextAnchor.MiddleCenter, new Color(0.7f, 0.98f, 1f, 0.9f));
        hintText.rectTransform.anchorMin = new Vector2(0.5f, 0.32f);
        hintText.rectTransform.anchorMax = new Vector2(0.5f, 0.32f);
        hintText.rectTransform.sizeDelta = new Vector2(1200f, 60f);
        hintText.rectTransform.anchoredPosition = Vector2.zero;
        hintGroup = hintText.gameObject.AddComponent<CanvasGroup>();
        hintGroup.alpha = 0f;

        // NPC 对话交互提示（靠近小鱼时显示，屏幕中下）
        npcPromptText = MakeText(root, "NpcPrompt", 24, TextAnchor.MiddleCenter, new Color(1f, 0.95f, 0.75f, 1f));
        npcPromptText.rectTransform.anchorMin = new Vector2(0.5f, 0.24f);
        npcPromptText.rectTransform.anchorMax = new Vector2(0.5f, 0.24f);
        npcPromptText.rectTransform.sizeDelta = new Vector2(900f, 50f);
        npcPromptText.rectTransform.anchoredPosition = Vector2.zero;
        npcPromptGroup = npcPromptText.gameObject.AddComponent<CanvasGroup>();
        npcPromptGroup.alpha = 0f;

        // 准星
        var dot = MakePanel(root, "AimDot", new Color(1f, 1f, 1f, 0.25f));
        dot.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        dot.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        dot.rectTransform.sizeDelta = new Vector2(5f, 5f);

        // 章节标题卡
        var titleRoot = NewRect("TitleCard", root);
        Stretch(titleRoot, 0, 0, 0, 0);
        titleGroup = titleRoot.gameObject.AddComponent<CanvasGroup>();
        titleGroup.alpha = 0f;
        titleGroup.blocksRaycasts = false;

        titleText = MakeText(titleRoot, "Title", 64, TextAnchor.MiddleCenter, new Color(0.96f, 0.99f, 1f, 1f));
        titleText.rectTransform.anchorMin = new Vector2(0.5f, 0.55f);
        titleText.rectTransform.anchorMax = new Vector2(0.5f, 0.55f);
        titleText.rectTransform.sizeDelta = new Vector2(1400f, 100f);

        subtitleText = MakeText(titleRoot, "Subtitle", 26, TextAnchor.MiddleCenter, new Color(0.7f, 0.92f, 1f, 0.9f));
        subtitleText.rectTransform.anchorMin = new Vector2(0.5f, 0.47f);
        subtitleText.rectTransform.anchorMax = new Vector2(0.5f, 0.47f);
        subtitleText.rectTransform.sizeDelta = new Vector2(1000f, 60f);

        // 相册面板
        var panel = MakePanel(root, "AlbumPanel", new Color(0.02f, 0.08f, 0.1f, 0.86f));
        panel.rectTransform.anchorMin = new Vector2(1f, 0.5f);
        panel.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        panel.rectTransform.pivot = new Vector2(1f, 0.5f);
        panel.rectTransform.anchoredPosition = new Vector2(-48f, 0f);
        panel.rectTransform.sizeDelta = new Vector2(520f, 620f);
        albumPanel = panel.gameObject;

        var albumTitle = MakeText(panel.transform, "AlbumTitle", 28, TextAnchor.UpperLeft, new Color(1f, 0.92f, 0.7f, 1f));
        albumTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
        albumTitle.rectTransform.anchorMax = new Vector2(0f, 1f);
        albumTitle.rectTransform.pivot = new Vector2(0f, 1f);
        albumTitle.rectTransform.anchoredPosition = new Vector2(32f, -28f);
        albumTitle.rectTransform.sizeDelta = new Vector2(440f, 40f);
        albumTitle.text = "记忆 · 光屑收藏";

        albumText = MakeText(panel.transform, "AlbumBody", 21, TextAnchor.UpperLeft, new Color(0.92f, 0.98f, 1f, 0.95f));
        Stretch(albumText.rectTransform, 32f, 32f, 86f, 32f);
        albumText.text = "还没有收集到光屑。";
        albumText.lineSpacing = 1.35f;

        // 成就面板（与相册互斥，右侧同位置）
        var achPanel = MakePanel(root, "AchievementPanel", new Color(0.04f, 0.09f, 0.05f, 0.86f));
        achPanel.rectTransform.anchorMin = new Vector2(1f, 0.5f);
        achPanel.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        achPanel.rectTransform.pivot = new Vector2(1f, 0.5f);
        achPanel.rectTransform.anchoredPosition = new Vector2(-48f, 0f);
        achPanel.rectTransform.sizeDelta = new Vector2(520f, 620f);
        achievementPanel = achPanel.gameObject;

        var achTitle = MakeText(achPanel.transform, "AchTitle", 28, TextAnchor.UpperLeft, new Color(0.8f, 1f, 0.8f, 1f));
        achTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
        achTitle.rectTransform.anchorMax = new Vector2(0f, 1f);
        achTitle.rectTransform.pivot = new Vector2(0f, 1f);
        achTitle.rectTransform.anchoredPosition = new Vector2(32f, -28f);
        achTitle.rectTransform.sizeDelta = new Vector2(440f, 40f);
        achTitle.text = "成就 · 解锁记录";

        achievementText = MakeText(achPanel.transform, "AchBody", 21, TextAnchor.UpperLeft, new Color(0.95f, 1f, 0.95f, 0.95f));
        Stretch(achievementText.rectTransform, 32f, 32f, 86f, 32f);
        achievementText.text = "还没有解锁成就。";
        achievementText.lineSpacing = 1.35f;

        // 成就解锁提示条（顶部居中）
        var toast = MakePanel(root, "AchToast", new Color(0.03f, 0.12f, 0.08f, 0.92f));
        toast.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        toast.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        toast.rectTransform.pivot = new Vector2(0.5f, 1f);
        toast.rectTransform.anchoredPosition = new Vector2(0f, -120f);
        toast.rectTransform.sizeDelta = new Vector2(560f, 96f);
        toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0f;

        toastText = MakeText(toast.transform, "ToastText", 24, TextAnchor.MiddleCenter, new Color(1f, 0.96f, 0.8f, 1f));
        Stretch(toastText.rectTransform, 24f, 24f, 24f, 24f);
        toastText.text = "";

        // 片尾
        var endRoot = NewRect("Ending", root);
        Stretch(endRoot, 0, 0, 0, 0);
        var endBg = endRoot.gameObject.AddComponent<Image>();
        endBg.color = new Color(0.01f, 0.03f, 0.05f, 0.92f);
        endBg.raycastTarget = false;
        endingGroup = endRoot.gameObject.AddComponent<CanvasGroup>();
        endingGroup.alpha = 0f;

        endingText = MakeText(endRoot, "EndingText", 34, TextAnchor.MiddleCenter, new Color(0.95f, 0.99f, 1f, 1f));
        endingText.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        endingText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        endingText.rectTransform.sizeDelta = new Vector2(1400f, 600f);
        endingText.lineSpacing = 1.6f;

        // 黑幕（最上层）
        var fade = MakePanel(root, "Fade", new Color(0f, 0f, 0f, 1f));
        Stretch(fade.rectTransform, 0, 0, 0, 0);
        fadeImage = fade;
        fadeGroup = fade.gameObject.AddComponent<CanvasGroup>();
        fadeGroup.alpha = 1f;
        fade.raycastTarget = false;
    }

    // ==================== 对外接口 ====================

    public void SetChapter(int index, string title, string chapterName)
    {
        if (chapterLabel != null) chapterLabel.text = string.Format("{0}　{1}", chapterName, title);
    }

    public void SetObjective(string text)
    {
        if (objectiveText != null) objectiveText.text = string.IsNullOrEmpty(text) ? "" : "目标：" + text;
    }

    public void SetShards(int got, int total)
    {
        if (shardText == null) return;
        shardText.text = total <= 0 ? "" : string.Format("光屑  {0} / {1}", got, total);
    }

    public void SetSecrets(int got, int total)
    {
        if (secretText == null) return;
        secretText.text = total <= 0 ? "" : string.Format("秘密  {0} / {1}", got, total);
    }

    public void SetSideQuest(int got, int total)
    {
        if (sideQuestText == null) return;
        sideQuestText.text = total <= 0 ? "" : string.Format("迷途小鱼  {0} / {1}", got, total);
    }

    /// <summary>刷新视角模式标识：true 第一人称，false 第三人称。</summary>
    public void SetPerspective(bool firstPerson)
    {
        if (perspectiveText == null) return;
        perspectiveText.text = firstPerson ? "第一人称（V 切换视角）" : "第三人称（V 切换视角）";
    }

    void Update()
    {
        if (player != null && staminaFill != null)
        {
            staminaFill.anchorMax = new Vector2(Mathf.Clamp01(player.Stamina), 1f);
        }

        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
        {
            ToggleAlbum();
        }
    }

    /// <summary>Tab 循环切换：关闭 → 记忆相册 → 成就面板 → 关闭。</summary>
    public void ToggleAlbum()
    {
        if (albumVisible)
        {
            albumVisible = false;
            albumPanel.SetActive(false);
            achievementVisible = true;
            achievementPanel.SetActive(true);
            RefreshAchievements();
        }
        else if (achievementVisible)
        {
            achievementVisible = false;
            achievementPanel.SetActive(false);
        }
        else
        {
            albumVisible = true;
            albumPanel.SetActive(true);
            RefreshAlbum();
        }
    }

    public void AddAlbum(string entry)
    {
        albumEntries.Add(entry);
        if (albumVisible) RefreshAlbum();
    }

    void RefreshAlbum()
    {
        if (albumEntries.Count == 0)
        {
            albumText.text = "还没有收集到光屑。";
            return;
        }
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < albumEntries.Count; i++)
        {
            sb.Append("· ").Append(albumEntries[i]).Append('\n');
        }
        albumText.text = sb.ToString();
    }

    // ==================== 成就 ====================

    public void UnlockAchievement(string id, string title, string desc)
    {
        if (unlockedAchievements.Contains(id)) return;
        unlockedAchievements.Add(id);
        if (achievementVisible) RefreshAchievements();
        ShowToast(title, desc);
    }

    void RefreshAchievements()
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (var a in WorldPlan.Achievements)
        {
            bool got = unlockedAchievements.Contains(a.id);
            sb.Append(got ? "★ " : "☆ ").Append(a.title).Append('\n');
            sb.Append("    ").Append(got ? a.desc : "未解锁").Append('\n');
        }
        achievementText.text = sb.ToString();
    }

    void ShowToast(string title, string desc)
    {
        toastText.text = "成就解锁 · " + title + "\n" + desc;
        if (toastCo != null) StopCoroutine(toastCo);
        toastCo = StartCoroutine(ToastRoutine());
    }

    IEnumerator ToastRoutine()
    {
        toastGroup.alpha = 1f;
        yield return new WaitForSeconds(3.0f);
        for (float t = 0f; t < 0.4f; t += Time.deltaTime)
        {
            toastGroup.alpha = 1f - t / 0.4f;
            yield return null;
        }
        toastGroup.alpha = 0f;
    }

    public IEnumerator FadeTo(float target, float duration)
    {
        float start = fadeGroup.alpha;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            fadeGroup.alpha = Mathf.Lerp(start, target, t / duration);
            yield return null;
        }
        fadeGroup.alpha = target;
    }

    public IEnumerator ShowTitleCard(string title, string sub, float hold = 2.6f)
    {
        titleText.text = title;
        subtitleText.text = sub;
        yield return FadeGroup(titleGroup, 0f, 1f, 0.7f);
        yield return new WaitForSeconds(hold);
        yield return FadeGroup(titleGroup, 1f, 0f, 0.9f);
    }

    public IEnumerator Say(string line, float extraHold = 0.9f)
    {
        if (dialogueCo != null) StopCoroutine(dialogueCo);
        dialogueText.text = "";
        dialogueGroup.alpha = 1f;

        float typeTime = Mathf.Clamp(line.Length * 0.045f, 0.6f, 3.2f);
        float t = 0f;
        while (t < typeTime)
        {
            t += Time.deltaTime;
            int count = Mathf.Clamp(Mathf.FloorToInt(line.Length * (t / typeTime)), 0, line.Length);
            dialogueText.text = line.Substring(0, count);
            yield return null;
        }
        dialogueText.text = line;
        yield return new WaitForSeconds(Mathf.Max(1.2f, line.Length * 0.10f) + extraHold);
        yield return FadeGroup(dialogueGroup, 1f, 0f, 0.45f);
    }

    /// <summary>带名字的 NPC 台词：气泡里显示「名字」台词。</summary>
    public void SayNamed(string name, string line)
    {
        if (dialogueCo != null) StopCoroutine(dialogueCo);
        dialogueCo = StartCoroutine(Say("「" + name + "」 " + line, 0.6f));
    }

    public void SetNpcPrompt(string text)
    {
        if (npcPromptText == null) return;
        npcPromptText.text = text;
        if (npcPromptGroup != null) npcPromptGroup.alpha = string.IsNullOrEmpty(text) ? 0f : 1f;
    }

    public IEnumerator Hint(string text, float hold = 3f)
    {
        hintText.text = text;
        yield return FadeGroup(hintGroup, hintGroup.alpha, 1f, 0.3f);
        yield return new WaitForSeconds(hold);
        yield return FadeGroup(hintGroup, 1f, 0f, 0.6f);
    }

    IEnumerator FadeGroup(CanvasGroup g, float from, float to, float dur)
    {
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            g.alpha = Mathf.Lerp(from, to, t / dur);
            yield return null;
        }
        g.alpha = to;
    }

    public IEnumerator ShowEnding(string[] lines)
    {
        endingGroup.alpha = 1f;
        endingText.text = "";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < lines.Length; i++)
        {
            sb.Append(lines[i]).Append("\n\n");
            endingText.text = sb.ToString();
            yield return new WaitForSeconds(1.8f);
        }
        yield return new WaitForSeconds(2.2f);
        endingText.text += "按 R 重新游一次";
    }

    public void HideEnding()
    {
        endingGroup.alpha = 0f;
        endingText.text = "";
    }
}
