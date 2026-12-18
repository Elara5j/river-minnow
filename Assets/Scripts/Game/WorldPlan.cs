using UnityEngine;

/// <summary>
/// 章节与关卡布局：场景生成器（编辑器）和剧情导演（运行时）共用同一份数据，
/// 保证场景里摆的光屑、光门与剧情推进完全对得上。
/// </summary>
public static class WorldPlan
{
    public class ChapterPlan
    {
        public string title;
        public string subtitle;
        public string objective;
        public string[] lines;
        public int shards;
        public float startZ;
        public float gateZ;
        public Color accent;
        public string[] memoryNames;
        public string[] whisperNames;
        public string[] whisperLines;
        public string[] secretNames;
        public string[] secretLines;
    }

    public static readonly ChapterPlan[] Chapters =
    {
        new ChapterPlan
        {
            title = "溪源 · 初醒",
            subtitle = "第一章",
            objective = "收集溪源的五片光屑",
            lines = new[]
            {
                "雨后的山溪涨了一点点水，光从水面落下来，碎成一片一片。",
                "我叫阿橙，是一条刚学会逆流的小鱼。",
                "水从山的那边流下来，带着青草和落叶的味道。",
                "顺着水走吧——去看看山下的世界。"
            },
            shards = 7,
            startZ = RiverProfile.SpawnZ,
            gateZ = 32f,
            accent = new Color(0.95f, 0.86f, 0.55f),
            memoryNames = new[]
            {
                "光屑 · 溪底的第一块卵石", "光屑 · 苔藓上的水珠", "光屑 · 山风的味道",
                "光屑 · 落叶打了个旋", "光屑 · 刚学会摆动的尾鳍",
                "光屑 · 石缝里的光斑", "光屑 · 浅水的回音"
            },
            whisperNames = new[] { "溪声 · 浅水", "溪声 · 倒影", "溪声 · 薄雾", "溪声 · 草叶" },
            whisperLines = new[]
            {
                "水很浅，阳光把卵石一颗一颗照得发亮。",
                "影子在水里晃了晃，像另一条小小的鱼。",
                "水面的薄雾很轻，吸一口气都是凉的。",
                "草叶擦过脊背，留下一点痒丝丝的痒。"
            },
            secretNames = new[] { "秘密 · 半埋的螺壳", "秘密 · 石下的小窝", "秘密 · 草根的记号" },
            secretLines = new[]
            {
                "一只旧螺壳半埋在沙里，里面还住着一只更小的螺。",
                "石头底下藏着小鱼过冬的小窝，暖乎乎的。",
                "草根上系着一根断线，不知是哪条鱼留下的记号。"
            }
        },
        new ChapterPlan
        {
            title = "石涧 · 逆流",
            subtitle = "第二章",
            objective = "穿过乱石，收集五片光屑",
            lines = new[]
            {
                "石头把水挤成一条窄窄的带子，声音在这里变得很响。",
                "逆流的时候别硬顶，顺着水流的缝走。",
                "石头缝里藏着上次涨水留下的叶子。",
                "慢一点也没关系，水会等你。"
            },
            shards = 7,
            startZ = 32f,
            gateZ = 70f,
            accent = new Color(0.70f, 0.90f, 0.95f),
            memoryNames = new[]
            {
                "光屑 · 石缝里的旧水声", "光屑 · 一片被冲走的叶子", "光屑 · 第一次赢过激流",
                "光屑 · 蹭过背鳍的青苔", "光屑 · 溅起来的小水花",
                "光屑 · 夹缝的缓流", "光屑 · 翻起的卵石"
            },
            whisperNames = new[] { "石涧 · 水沫", "石涧 · 回声", "石涧 · 缓缝", "石涧 · 苔痕" },
            whisperLines = new[]
            {
                "翻起的白沫贴在石头上，又慢慢被带走。",
                "水声在石壁之间来回，像有人轻轻答应。",
                "靠里一点的缝里，水流慢得能歇口气。",
                "青苔沾在石面，湿滑滑的一片深绿。"
            },
            secretNames = new[] { "秘密 · 夹缝的卵石眼", "秘密 · 激流后的深窝", "秘密 · 卡住的旧钩" },
            secretLines = new[]
            {
                "两块石头夹出一只圆圆的卵石眼，水从里面悄悄流过。",
                "激流背后有个深窝，是鱼攒力气的地方。",
                "一枚旧鱼钩卡在石缝里，早就没有了鱼线。"
            }
        },
        new ChapterPlan
        {
            title = "深潭 · 微光",
            subtitle = "第三章",
            objective = "在深潭里找回五片光屑",
            lines = new[]
            {
                "水忽然变得很深，阳光到不了这里。",
                "四周静下来，只听得见自己心跳的声音。",
                "水母提着小小的灯，一盏一盏，像有人在黑暗里替我数着心跳。",
                "潭底的石头上，也落着一些不会灭的光。",
                "安静下来，才能听见自己。"
            },
            shards = 7,
            startZ = 70f,
            gateZ = 110f,
            accent = new Color(0.62f, 0.95f, 0.88f),
            memoryNames = new[]
            {
                "光屑 · 水母的灯", "光屑 · 潭底的星", "光屑 · 屏住呼吸的那一刻",
                "光屑 · 轻轻飘过的气泡", "光屑 · 暗里的一抹蓝",
                "光屑 · 沉落的细沙", "光屑 · 暗处的微光"
            },
            whisperNames = new[] { "深潭 · 暗流", "深潭 · 浮尘", "深潭 · 微光", "深潭 · 静水深" },
            whisperLines = new[]
            {
                "深处的水自己有方向，顺着它就不会太累。",
                "细尘在光里慢慢浮着，像落不下来的雪。",
                "再暗一点的地方，也总有一点亮陪着。",
                "水面的热闹到了这里，都沉成了安静。"
            },
            secretNames = new[] { "秘密 · 潭底的瓷片", "秘密 · 水母歇脚处", "秘密 · 暗礁后的空腔" },
            secretLines = new[]
            {
                "一片褪色的瓷片躺在潭底，花纹已经看不清了。",
                "水母偶尔停在这里歇一歇，伞盖轻轻一张一合。",
                "暗礁后面有个空腔，黑水在里面打了个小旋。"
            }
        },
        new ChapterPlan
        {
            title = "沉木 · 旧梦",
            subtitle = "第四章",
            objective = "在沉木周围收集五片光屑",
            lines = new[]
            {
                "一截老木头躺在河底，身上长满了青苔和名字。",
                "每一道年轮，都是一场没说完的话。",
                "断枝之间，还缠着多年前的水草。",
                "我绕着它游了三圈，算是替谁道了别。"
            },
            shards = 7,
            startZ = 110f,
            gateZ = 155f,
            accent = new Color(0.95f, 0.78f, 0.58f),
            memoryNames = new[]
            {
                "光屑 · 年轮里的夏天", "光屑 · 有人刻下的名字", "光屑 · 放手也是一种游法",
                "光屑 · 木头上的青苔", "光屑 · 沉住气的一刻",
                "光屑 · 断枝间的网", "光屑 · 木纹的缝隙"
            },
            whisperNames = new[] { "沉木 · 苔痕", "沉木 · 旧纹", "沉木 · 水波", "沉木 · 腐殖土" },
            whisperLines = new[]
            {
                "青苔顺着木纹爬上去，又在湿处停下来。",
                "一圈一圈的纹路，记着很多个不下雨的日子。",
                "水波从木头两侧分开，绕过去又合到一起。",
                "木根下的泥土发黑发软，是水慢慢养出来的。"
            },
            secretNames = new[] { "秘密 · 木心的小洞", "秘密 · 缠在枝上的丝", "秘密 · 根下的空穴" },
            secretLines = new[]
            {
                "木头中心有个小洞，藏着一粒没漂走的种子。",
                "一根旧丝缠在断枝上，随水波一下一下地晃。",
                "树根下面有个空穴，是小虾们躲雨的地方。"
            }
        },
        new ChapterPlan
        {
            title = "汇流 · 归海",
            subtitle = "第五章",
            objective = "游向河口的光",
            lines = new[]
            {
                "河面忽然宽了，风把光铺成一条路。",
                "远处的水和天连成一片，白得发亮。",
                "原来所有的溪流，最后都会见面。",
                "往前游吧，别回头——水会把故事带回去。"
            },
            shards = 7,
            startZ = 155f,
            gateZ = 240f,
            accent = new Color(1f, 0.92f, 0.78f),
            memoryNames = new[]
            {
                "光屑 · 宽阔的河面", "光屑 · 远方的一点白", "光屑 · 汇入大水的温柔",
                "光屑 · 属于自己的方向", "光屑 · 迎着光的鳍",
                "光屑 · 开阔的水纹", "光屑 · 远处的潮声"
            },
            whisperNames = new[] { "汇流 · 阔水", "汇流 · 远光", "汇流 · 归途", "汇流 · 风过水面" },
            whisperLines = new[]
            {
                "水忽然放开了，左右都望不到岸。",
                "远处那点白越来越近，是光，也是出口。",
                "来时候的弯弯曲曲，都变成了身后的水声。",
                "风贴着水面走，吹出一层细细的皱。"
            },
            secretNames = new[] { "秘密 · 河口的旧网角", "秘密 · 浅滩的沙纹", "秘密 · 汇入前的回流" },
            secretLines = new[]
            {
                "一张旧网的角挂在浅水里，网眼都被水草缠满了。",
                "退水后的浅滩上，沙纹一圈一圈，像谁写的字。",
                "汇入大水前有一道回流，把落叶轻轻送了回来。"
            }
        }
    };

    public static readonly string[] EndingLines =
    {
        "阿橙游到了河口。",
        "它没有回头，因为它知道——水会把故事带回去。",
        "《小溪游鱼》 完"
    };

    /// <summary>为某一章确定性地生成光屑位置（同一份数据保证场景与剧情一致）。</summary>
    public static Vector3[] ShardPositions(int chapterIndex)
    {
        var ch = Chapters[chapterIndex];
        var rnd = new System.Random(2026 + chapterIndex * 977);
        var result = new Vector3[ch.shards];
        for (int i = 0; i < ch.shards; i++)
        {
            float zMin = ch.startZ + 6f;
            float zMax = ch.gateZ - 5f;
            float z = Mathf.Lerp(zMin, zMax, (i + 0.5f) / ch.shards) + ((float)rnd.NextDouble() - 0.5f) * 4f;
            float hw = RiverProfile.HalfWidth(z);
            float x = ((float)rnd.NextDouble() * 2f - 1f) * (hw - 2.6f);
            float bed = RiverProfile.Height(x, z);
            float y = Mathf.Clamp(bed + 1.4f + (float)rnd.NextDouble() * 1.2f, bed + 0.8f, RiverProfile.WaterY - 0.9f);
            result[i] = new Vector3(x, y, z);
        }
        return result;
    }

    public static string MemoryOf(int chapterIndex, int shardIndex)
    {
        var names = Chapters[chapterIndex].memoryNames;
        if (names == null || names.Length == 0) return "光屑";
        return names[Mathf.Clamp(shardIndex, 0, names.Length - 1)];
    }

    /// <summary>支线旁白（溪声）位置：在章节区间内两侧散布，引导玩家来回探索，不计入收集计数。</summary>
    public static Vector3[] WhisperPositions(int chapterIndex)
    {
        var ch = Chapters[chapterIndex];
        int count = ch.whisperLines == null ? 0 : ch.whisperLines.Length;
        var rnd = new System.Random(4040 + chapterIndex * 1313);
        var result = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            float zMin = ch.startZ + 9f;
            float zMax = ch.gateZ - 8f;
            float z = Mathf.Lerp(zMin, zMax, (i + 0.5f) / count) + ((float)rnd.NextDouble() - 0.5f) * 6f;
            float hw = HalfWidthSafe(z);
            // 偏向两岸，和光屑的河心位置错开，迫使玩家横向游过去
            float side = rnd.NextDouble() < 0.5 ? -1f : 1f;
            float x = side * hw * (0.55f + (float)rnd.NextDouble() * 0.32f);
            float bed = RiverProfile.Height(x, z);
            float y = Mathf.Clamp(bed + 1.1f + (float)rnd.NextDouble() * 1.4f, bed + 0.7f, RiverProfile.WaterY - 0.9f);
            result[i] = new Vector3(x, y, z);
        }
        return result;
    }

    /// <summary>隐藏秘密位置：贴两岸死角、靠近河床，需要主动绕过去找，不计入主线开门。</summary>
    public static Vector3[] SecretPositions(int chapterIndex)
    {
        var ch = Chapters[chapterIndex];
        int count = ch.secretLines == null ? 0 : ch.secretLines.Length;
        var rnd = new System.Random(7070 + chapterIndex * 919);
        var result = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            float zMin = ch.startZ + 12f;
            float zMax = ch.gateZ - 10f;
            float z = Mathf.Lerp(zMin, zMax, (i + 0.5f) / count) + ((float)rnd.NextDouble() - 0.5f) * 6f;
            float hw = HalfWidthSafe(z);
            float side = rnd.NextDouble() < 0.5 ? -1f : 1f;
            float x = side * hw * (0.62f + (float)rnd.NextDouble() * 0.30f);
            float bed = RiverProfile.Height(x, z);
            float y = Mathf.Clamp(bed + 0.8f + (float)rnd.NextDouble() * 0.8f, bed + 0.5f, RiverProfile.WaterY - 1.0f);
            result[i] = new Vector3(x, y, z);
        }
        return result;
    }

    static float HalfWidthSafe(float z) => RiverProfile.HalfWidth(z);

    public static int ChapterAtZ(float z)
    {
        for (int i = 0; i < Chapters.Length; i++)
        {
            if (z < Chapters[i].gateZ) return i;
        }
        return Chapters.Length - 1;
    }

    // ============================ 成就 ============================

    public class AchievementPlan
    {
        public string id;
        public string title;
        public string desc;
        public string kind;   // chapter / shard / secret / ending
        public int threshold;
    }

    public static readonly AchievementPlan[] Achievements =
    {
        new AchievementPlan { id = "ch1",  title = "初入溪流",   desc = "穿过第一章 · 溪源初醒",     kind = "chapter", threshold = 1 },
        new AchievementPlan { id = "ch2",  title = "石涧穿行",   desc = "穿过第二章 · 石涧逆流",     kind = "chapter", threshold = 2 },
        new AchievementPlan { id = "ch3",  title = "深潭微光",   desc = "穿过第三章 · 深潭微光",     kind = "chapter", threshold = 3 },
        new AchievementPlan { id = "ch4",  title = "沉木往事",   desc = "穿过第四章 · 沉木旧梦",     kind = "chapter", threshold = 4 },
        new AchievementPlan { id = "end",  title = "汇入大水",   desc = "游到河口，看完结局",       kind = "ending",  threshold = 1 },
        new AchievementPlan { id = "sec5", title = "拾贝者",     desc = "捡到 5 个隐藏秘密",       kind = "secret",  threshold = 5 },
        new AchievementPlan { id = "sec15",title = "秘密收藏家", desc = "捡齐全部 15 个隐藏秘密",  kind = "secret",  threshold = 15 },
        new AchievementPlan { id = "sh35",  title = "光屑集齐者", desc = "捡齐全部 35 片光屑",      kind = "shard",   threshold = 35 },
        new AchievementPlan { id = "side3", title = "迷途归队",   desc = "找到 3 只迷路的小鱼",    kind = "side",    threshold = 3 },
    };

    // ============================ 沿途 NPC 小鱼（可对话） ============================

    public class NpcPlan
    {
        public int chapter;
        public string name;
        public string line;
        public int bodyShape;   // 0 标准 / 1 修长 / 2 圆胖 / 3 扁宽
        public bool spotted;
        public int matIndex;
        public float scale;
    }

    public static readonly NpcPlan[] Npcs =
    {
        new NpcPlan { chapter = 0, name = "青尾",   bodyShape = 1, spotted = false, matIndex = 1, scale = 1.35f,
            line = "我是青尾，一直在这段浅水打转。风从哪边来，水就往哪边去。" },
        new NpcPlan { chapter = 1, name = "小石斑", bodyShape = 2, spotted = true,  matIndex = 3, scale = 1.30f,
            line = "乱石堆后面有个深窝，累了就躲进去。逆流虽累，溪水也不会让人白游。" },
        new NpcPlan { chapter = 2, name = "小尾鳊", bodyShape = 3, spotted = false, matIndex = 4, scale = 1.40f,
            line = "深潭里静得能听见浮尘落下来。别怕暗，潭底的微光一直都在。" },
        new NpcPlan { chapter = 3, name = "旧鲤",   bodyShape = 0, spotted = false, matIndex = 2, scale = 1.50f,
            line = "这根沉木我见过好多年了。水流换了一拨又一拨，木头还在。" },
        new NpcPlan { chapter = 4, name = "亮鳞",   bodyShape = 1, spotted = false, matIndex = 5, scale = 1.45f,
            line = "前面水就宽了，河要去见更大的水。游到这里，你已经很勇敢啦。" },
    };

    /// <summary>NPC 位置：落在章节中段、河心略偏一侧，方便玩家沿途偶遇。</summary>
    public static Vector3 NpcPosition(int npcIndex)
    {
        var npc = Npcs[npcIndex];
        var ch = Chapters[npc.chapter];
        float z = Mathf.Lerp(ch.startZ, ch.gateZ, 0.55f);
        float hw = HalfWidthSafe(z);
        float side = (npcIndex % 2 == 0) ? -1f : 1f;
        float x = side * hw * 0.35f;
        float bed = RiverProfile.Height(x, z);
        float y = Mathf.Clamp(bed + 1.6f, bed + 1.0f, RiverProfile.WaterY - 1.2f);
        return new Vector3(x, y, z);
    }

    // ============================ 支线：迷途小鱼归队 ============================

    /// <summary>3 只与鱼群走散的小鱼，分布在第 2~4 章，找齐解锁支线成就。</summary>
    public static readonly NpcPlan[] SideQuestFish =
    {
        new NpcPlan { chapter = 1, name = "迷路的小鲫", bodyShape = 0, spotted = false, matIndex = 0, scale = 1.15f,
            line = "我跟家里的鱼群走散了，顺着水漂到这里……你能陪我找找吗？" },
        new NpcPlan { chapter = 2, name = "迷路的小鲦", bodyShape = 1, spotted = false, matIndex = 3, scale = 1.12f,
            line = "前面水太急，我不敢过去。要是也有别的小鱼在找回家的路就好了。" },
        new NpcPlan { chapter = 3, name = "迷路的小鳑鲏", bodyShape = 3, spotted = true, matIndex = 4, scale = 1.18f,
            line = "原来还有别的同伴在。等回到鱼群里，我一定记得这段路。" },
    };

    /// <summary>支线迷途鱼位置：贴两岸偏下，比剧情 NPC 更隐蔽，鼓励绕路寻找。</summary>
    public static Vector3 SideQuestPosition(int sideIndex)
    {
        var npc = SideQuestFish[sideIndex];
        var ch = Chapters[npc.chapter];
        float z = Mathf.Lerp(ch.startZ, ch.gateZ, 0.4f + sideIndex * 0.2f);
        float hw = HalfWidthSafe(z);
        float side = (sideIndex % 2 == 0) ? 1f : -1f;
        float x = side * hw * 0.55f;
        float bed = RiverProfile.Height(x, z);
        float y = Mathf.Clamp(bed + 1.2f, bed + 0.8f, RiverProfile.WaterY - 1.4f);
        return new Vector3(x, y, z);
    }
}
