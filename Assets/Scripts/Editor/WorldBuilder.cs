using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// 世界构建器：在编辑器里一键把《小溪游鱼》的完整场景「造」出来。
/// 不依赖任何外部模型 / 贴图文件——几何来自 MeshForge，贴图来自代码生成，
/// 全部落成 Assets/Generated 下的真实资源，场景保存后打包不会丢。
///
/// 菜单：Fish / ① 生成完整世界场景
/// 命令行：Unity.exe -batchmode -quit -projectPath E:\fish -executeMethod AutoBuild.GenerateAndSave
/// </summary>
public static class WorldBuilder
{
    public const string ScenePath = "Assets/Scenes/Main.unity";

    // ============================ 资源集合 ============================

    class Kit
    {
        public Texture2D caustics, glow, ring, streak;
        public Material terrain, water, rockA, rockB, rockC, pebbleA, pebbleB;
        public Material kelpA, kelpB, kelpC, kelpD, kelpE, kelpF, reed, coralA, coralB, coralC;
        public Material shell, star, log, fishMat, playerMat, jellyA, jellyB;
        public Material[] fishMats;
        public Material gate, gateAura, shard, shaft, causticDecal, sky, post, mote;
        public Mesh terrainMesh, waterMesh, quadMesh, sphereMesh, skyMesh;
        public Mesh[] rocks, pebbles, kelps, bushes, roundWeeds, reeds, corals, shells, stars, fish, jellies;
        public Mesh logMesh, gateMesh, shardMesh, shaftMesh, decalMesh, playerMesh;
    }

    // ============================ 入口 ============================

    [MenuItem("Fish/① 生成完整世界场景", false, 1)]
    public static void BuildWorldMenu() { BuildWorld(); }

    [MenuItem("Fish/② 打开主场景", false, 2)]
    public static void OpenMain() { EditorSceneManager.OpenScene(ScenePath); }

    public static void BuildWorld()
    {
        var kit = BuildAssets();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        SetupEnvironment(kit);

        var world = new GameObject("World").transform;

        // 天空穹顶：不依赖 skybox 渲染路径，任何设备上都不会出现"黑天"
        var skyGo = new GameObject("SkyDome");
        skyGo.transform.SetParent(world, false);
        skyGo.transform.localPosition = new Vector3(0f, 0f, 70f);
        skyGo.transform.localScale = Vector3.one * 220f;
        var skyMf = skyGo.AddComponent<MeshFilter>();
        skyMf.sharedMesh = kit.skyMesh;
        var skyMr = skyGo.AddComponent<MeshRenderer>();
        skyMr.sharedMaterial = kit.sky;
        skyMr.shadowCastingMode = ShadowCastingMode.Off;
        skyMr.receiveShadows = false;
        skyMr.lightProbeUsage = LightProbeUsage.Off;
        skyMr.reflectionProbeUsage = ReflectionProbeUsage.Off;

        var riverbed = BuildTerrain(kit, world);
        var waterSurface = BuildWater(kit, world);

        var props = new GameObject("Props").transform;
        props.SetParent(world, false);
        BuildRocks(kit, props);
        BuildVegetation(kit, props);
        BuildDetail(kit, props);
        BuildCreatures(kit, props);
        BuildAtmosphere(kit, props);

        var gates = BuildGates(kit, world);
        var shards = BuildShards(kit, world);
        var secrets = BuildSecrets(kit, world);
        var npcList = new List<NpcTalk>(BuildNpcs(kit, world));
        npcList.AddRange(BuildSideQuestFish(kit, world));
        var npcs = npcList.ToArray();
        BuildWhispers(kit, world);

        FishPlayer player;
        Camera cam;
        var backgroundObjects = new GameObject[] { skyGo, riverbed, waterSurface };
        BuildPlayerAndCamera(kit, world, backgroundObjects, out player, out cam, out CameraRig cameraRig);
        var hud = BuildHud(player);
        cameraRig.OnPerspectiveChanged += hud.SetPerspective;
        hud.SetPerspective(false);
        var audio = BuildAudio();
        BuildDirector(player, hud, audio, gates, shards, secrets, npcs);

        ApplyQualityAndPlayerSettings();

        System.IO.Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[WorldBuilder] 世界已生成：" + ScenePath +
                  " | 光屑 " + shards.Length + " 个，光门 " + gates.Length + " 道，鱼群 " + props.childCount + " 件道具");
    }

    // ============================ 贴图 ============================

    static Kit BuildAssets()
    {
        SceneKit.PrepareFolders();
        var kit = new Kit();

        kit.caustics = BuildCaustics();
        kit.glow = BuildRadial("TEX_Glow", 256, false);
        kit.ring = BuildRadial("TEX_Ring", 256, true);
        kit.streak = BuildStreak("TEX_Streak", 128);

        BuildMaterials(kit);
        BuildMeshes(kit);
        return kit;
    }

    /// <summary>水下焦散：三组整数频率的正弦叠加，天然可平铺，滚动时无接缝。</summary>
    static Texture2D BuildCaustics()
    {
        const int S = 512;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var px = new Color[S * S];
        for (int y = 0; y < S; y++)
        {
            float v = y / (float)S;
            for (int x = 0; x < S; x++)
            {
                float u = x / (float)S;
                float w = Mathf.Sin((u * 3f + v * 2f) * Mathf.PI * 2f)
                        + Mathf.Sin((u * -2f + v * 4f) * Mathf.PI * 2f + 1.1f)
                        + Mathf.Sin((u * 5f + v * -3f) * Mathf.PI * 2f + 2.3f)
                        + Mathf.Sin((u * -4f + v * -5f) * Mathf.PI * 2f + 0.7f);
                // 光斑而不是细线：能量集中在波峰，形成柔和的网状亮斑
                float c = Mathf.Pow(Mathf.Clamp01(w * 0.25f + 0.5f), 5f);
                // 叠一层高频，打散大团块，出细碎波光
                float fine = Mathf.Sin((u * 11f + v * 7f) * Mathf.PI * 2f)
                           * Mathf.Sin((u * -9f + v * 13f) * Mathf.PI * 2f);
                c *= 0.62f + 0.38f * (fine * 0.5f + 0.5f);
                c = Mathf.Clamp01(c * 1.35f);
                px[y * S + x] = new Color(c, c, c, 1f);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return SceneKit.SaveTexture("TEX_Caustics", tex, TextureWrapMode.Repeat);
    }

    static Texture2D BuildRadial(string key, int size, bool ring)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var px = new Color[size * size];
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a;
                if (ring)
                {
                    // 光环：一圈柔边亮环
                    a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.62f) / 0.34f);
                    a = Mathf.Pow(a, 1.6f);
                }
                else
                {
                    a = Mathf.Clamp01(1f - d);
                    a = Mathf.Pow(a, 2.4f);
                }
                px[y * size + x] = new Color(a, a, a, 1f);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return SceneKit.SaveTexture(key, tex, TextureWrapMode.Clamp);
    }

    static Texture2D BuildStreak(string key, int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = y / (float)(size - 1);
            // 顶端亮、往下渐隐，横向中亮边暗
            float vert = Mathf.Pow(1f - v, 1.2f);
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)(size - 1);
                float horiz = Mathf.Sin(u * Mathf.PI);
                float a = Mathf.Clamp01(vert * Mathf.Pow(horiz, 1.6f));
                px[y * size + x] = new Color(a, a, a, 1f);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return SceneKit.SaveTexture(key, tex, TextureWrapMode.Clamp);
    }

    // ============================ 材质 ============================

    static Material NewLit(string key, Color tint)
    {
        var mat = SceneKit.NewMat(key, SceneKit.FindShader("Fish/StylizedLit"));
        mat.SetColor("_Color", tint);
        return mat;
    }

    static Material Save(Material mat, string key) { return SceneKit.SaveMaterial(key, mat); }

    static void BuildMaterials(Kit k)
    {
        var lit = SceneKit.FindShader("Fish/StylizedLit");
        var glow = SceneKit.FindShader("Fish/Glow");
        var water = SceneKit.FindShader("Fish/Water");

        // 河床：带焦散、暗部补冷色
        var m = NewLit("M_Terrain", new Color(0.86f, 0.86f, 0.80f));
        m.SetFloat("_Smoothness", 0.18f);
        m.SetFloat("_SpecStrength", 0.18f);
        m.SetFloat("_Wrap", 0.58f);
        m.SetFloat("_RimStrength", 0.05f);
        m.SetColor("_Tint2", new Color(0.40f, 0.52f, 0.58f, 1f));
        m.SetColor("_EmissionColor", new Color(0.02f, 0.05f, 0.06f));
        m.SetFloat("_Emission", 1f);
        m.SetTexture("_CausticTex", k.caustics);
        m.SetFloat("_CausticStrength", 0.09f);
        m.SetFloat("_CausticTiling", 3.2f);
        k.terrain = Save(m, "M_Terrain");

        // 石头三色
        k.rockA = Save(RockMat("M_Rock_A", new Color(0.46f, 0.49f, 0.47f), 0.20f), "M_Rock_A");
        k.rockB = Save(RockMat("M_Rock_B", new Color(0.39f, 0.42f, 0.45f), 0.28f), "M_Rock_B");
        k.rockC = Save(RockMat("M_Rock_C", new Color(0.31f, 0.35f, 0.34f), 0.14f), "M_Rock_C");

        k.pebbleA = Save(RockMat("M_Pebble_A", new Color(0.62f, 0.59f, 0.50f), 0.42f), "M_Pebble_A");
        k.pebbleB = Save(RockMat("M_Pebble_B", new Color(0.50f, 0.52f, 0.47f), 0.36f), "M_Pebble_B");

        // 水草：顶点风摆，根部更暗由顶点色负责
        k.kelpA = Save(SwayMat("M_Kelp_A", new Color(0.86f, 1f, 0.84f), 0.18f), "M_Kelp_A");
        k.kelpB = Save(SwayMat("M_Kelp_B", new Color(0.72f, 0.94f, 0.66f), 0.26f), "M_Kelp_B");
        k.kelpC = Save(SwayMat("M_Kelp_C", new Color(1f, 0.96f, 0.62f), 0.33f), "M_Kelp_C");
        k.kelpD = Save(SwayMat("M_Kelp_D", new Color(0.55f, 0.78f, 0.52f), 0.22f), "M_Kelp_D");
        k.kelpE = Save(SwayMat("M_Kelp_E", new Color(0.92f, 0.62f, 0.58f), 0.30f), "M_Kelp_E");
        k.kelpF = Save(SwayMat("M_Kelp_F", new Color(0.58f, 0.90f, 0.86f), 0.26f), "M_Kelp_F");
        k.reed = Save(SwayMat("M_Reed", new Color(0.95f, 0.90f, 0.62f), 0.40f), "M_Reed");

        // 珊瑚
        k.coralA = Save(CoralMat("M_Coral_A", new Color(1f, 0.66f, 0.72f)), "M_Coral_A");
        k.coralB = Save(CoralMat("M_Coral_B", new Color(0.55f, 0.92f, 0.95f)), "M_Coral_B");
        k.coralC = Save(CoralMat("M_Coral_C", new Color(1f, 0.84f, 0.52f)), "M_Coral_C");

        k.shell = Save(RockMat("M_Shell", new Color(1f, 0.88f, 0.82f), 0.62f), "M_Shell");
        k.star = Save(RockMat("M_Starfish", new Color(1f, 0.72f, 0.55f), 0.42f), "M_Starfish");
        k.log = Save(RockMat("M_Log", new Color(0.88f, 0.82f, 0.72f), 0.14f), "M_Log");

        // 鱼
        var fishMat = NewLit("M_Fish", Color.white);
        fishMat.SetFloat("_Smoothness", 0.55f);
        fishMat.SetFloat("_SpecStrength", 0.55f);
        fishMat.SetFloat("_Wrap", 0.55f);
        fishMat.SetColor("_RimColor", new Color(0.70f, 0.95f, 1f));
        fishMat.SetFloat("_RimStrength", 0.35f);
        fishMat.SetFloat("_RimPower", 3f);
        k.fishMat = Save(fishMat, "M_Fish");

        k.fishMats = new Material[]
        {
            Save(FishTint("M_Fish_T0", new Color(0.82f, 0.90f, 0.98f)), "M_Fish_T0"),
            Save(FishTint("M_Fish_T1", new Color(0.62f, 0.86f, 0.88f)), "M_Fish_T1"),
            Save(FishTint("M_Fish_T2", new Color(1f, 0.78f, 0.60f)), "M_Fish_T2"),
            Save(FishTint("M_Fish_T3", new Color(0.86f, 0.90f, 0.62f)), "M_Fish_T3"),
            Save(FishTint("M_Fish_T4", new Color(0.92f, 0.72f, 0.86f)), "M_Fish_T4"),
            Save(FishTint("M_Fish_T5", new Color(0.78f, 0.82f, 0.66f)), "M_Fish_T5"),
        };

        var playerMat = NewLit("M_PlayerFish", new Color(1f, 1f, 1f));
        playerMat.SetFloat("_Smoothness", 0.62f);
        playerMat.SetFloat("_SpecStrength", 0.7f);
        playerMat.SetFloat("_Wrap", 0.6f);
        playerMat.SetColor("_RimColor", new Color(1f, 0.86f, 0.6f));
        playerMat.SetFloat("_RimStrength", 0.5f);
        playerMat.SetColor("_EmissionColor", new Color(0.20f, 0.09f, 0.03f));
        playerMat.SetFloat("_Emission", 1f);
        k.playerMat = Save(playerMat, "M_PlayerFish");

        // 水母（加色发光）
        k.jellyA = Save(GlowMat("M_Jelly_A", glow, k.glow, new Color(0.55f, 0.92f, 1f), 0.9f), "M_Jelly_A");
        k.jellyB = Save(GlowMat("M_Jelly_B", glow, k.glow, new Color(1f, 0.62f, 0.85f), 0.85f), "M_Jelly_B");

        // 水面
        var w = SceneKit.NewMat("M_Water", water);
        w.SetColor("_Shallow", new Color(0.55f, 0.90f, 0.94f));
        w.SetColor("_Deep", new Color(0.05f, 0.30f, 0.40f));
        w.SetColor("_FresnelColor", new Color(0.80f, 1f, 1f));
        w.SetFloat("_Alpha", 0.24f);
        w.SetTexture("_RippleTex", k.caustics);
        w.SetFloat("_RippleTiling", 0.5f);
        w.SetFloat("_RippleStrength", 0.35f);
        w.SetFloat("_FresnelPower", 3.2f);
        w.SetFloat("_WaveHeight", 0.22f);
        w.SetFloat("_WaveScale", 0.55f);
        w.SetFloat("_WaveSpeed", 1.05f);
        w.SetFloat("_Smoothness", 0.85f);
        k.water = Save(w, "M_Water");

        // 光门 / 光屑 / 光柱 / 焦散贴花
        k.gate = Save(GlowMat("M_Gate", glow, k.ring, new Color(0.50f, 0.90f, 1f), 1.15f), "M_Gate");
        k.gateAura = Save(GlowMat("M_GateAura", glow, k.ring, new Color(0.32f, 0.66f, 0.82f), 0.28f), "M_GateAura");
        k.shard = Save(GlowMat("M_Shard", glow, k.glow, new Color(1f, 0.92f, 0.68f), 1.5f), "M_Shard");
        var shaft = GlowMat("M_LightShaft", glow, k.streak, new Color(0.62f, 0.92f, 1f), 0.42f);
        shaft.SetFloat("_SoftFade", 0.55f);
        shaft.SetFloat("_ScrollY", -0.06f);
        shaft.SetFloat("_NearFade", 3.2f);
        k.shaft = Save(shaft, "M_LightShaft");
        var decal = GlowMat("M_CausticDecal", glow, k.caustics, new Color(0.42f, 0.68f, 0.76f), 0.05f);
        decal.SetFloat("_SoftFade", 0f);
        k.causticDecal = Save(decal, "M_CausticDecal");

        // 天幕与后期
        var skyMat = SceneKit.NewMat("M_Sky", SceneKit.FindShader("Fish/SkyGradient"));
        skyMat.SetColor("_TopColor", new Color(0.42f, 0.78f, 0.88f));
        skyMat.SetColor("_MidColor", new Color(0.09f, 0.36f, 0.46f));
        skyMat.SetColor("_BottomColor", new Color(0.36f, 0.60f, 0.64f));
        k.sky = Save(skyMat, "M_Sky");

        var post = SceneKit.NewMat("M_PostFX", SceneKit.FindShader("Fish/PostFX"));
        post.SetColor("_Tint", new Color(0.84f, 0.97f, 1f));
        post.SetFloat("_Saturation", 1.06f);
        post.SetFloat("_Vignette", 0.55f);
        post.SetFloat("_Wave", 0.0016f);
        post.SetFloat("_Grain", 0.014f);
        post.SetFloat("_DepthTint", 0.22f);
        k.post = Save(post, "M_PostFX");

        k.mote = Save(GlowMat("M_Mote", glow, k.glow, new Color(0.78f, 0.95f, 1f), 0.55f), "M_Mote");

        if (lit == null) Debug.LogError("[WorldBuilder] Fish/StylizedLit 着色器缺失");
    }

    static Material FishTint(string key, Color tint)
    {
        var m = NewLit(key, tint);
        m.SetFloat("_Smoothness", 0.55f);
        m.SetFloat("_SpecStrength", 0.55f);
        m.SetFloat("_Wrap", 0.55f);
        m.SetColor("_RimColor", new Color(0.70f, 0.95f, 1f));
        m.SetFloat("_RimStrength", 0.35f);
        m.SetFloat("_RimPower", 3f);
        return m;
    }

    static Material RockMat(string key, Color tint, float smooth)
    {
        var m = NewLit(key, tint);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_SpecStrength", 0.28f);
        m.SetFloat("_Wrap", 0.42f);
        m.SetColor("_RimColor", new Color(0.55f, 0.85f, 0.95f));
        m.SetFloat("_RimStrength", 0.14f);
        m.SetColor("_Tint2", new Color(0.38f, 0.52f, 0.58f));
        return m;
    }

    static Material SwayMat(string key, Color tint, float sway)
    {
        var m = NewLit(key, tint);
        m.SetFloat("_Smoothness", 0.22f);
        m.SetFloat("_SpecStrength", 0.22f);
        m.SetFloat("_Wrap", 0.7f);
        m.SetColor("_RimColor", new Color(0.75f, 1f, 0.85f));
        m.SetFloat("_RimStrength", 0.3f);
        m.SetFloat("_Sway", sway);
        m.SetFloat("_SwaySpeed", 1.1f);
        m.SetFloat("_AmbientBoost", 1.25f);
        return m;
    }

    static Material CoralMat(string key, Color tint)
    {
        var m = NewLit(key, tint);
        m.SetFloat("_Smoothness", 0.35f);
        m.SetFloat("_Wrap", 0.8f);
        m.SetColor("_RimColor", new Color(1f, 0.9f, 1f));
        m.SetFloat("_RimStrength", 0.45f);
        m.SetColor("_EmissionColor", new Color(tint.r * 0.18f, tint.g * 0.18f, tint.b * 0.18f));
        m.SetFloat("_Emission", 1f);
        return m;
    }

    static Material GlowMat(string key, Shader glow, Texture2D tex, Color color, float intensity)
    {
        var m = SceneKit.NewMat(key, glow);
        m.SetTexture("_MainTex", tex);
        m.SetColor("_Color", color);
        m.SetFloat("_Intensity", intensity);
        return m;
    }

    // ============================ 网格 ============================

    static void BuildMeshes(Kit k)
    {
        k.terrainMesh = SceneKit.SaveMesh("MESH_Terrain",
            MeshForge.Terrain("RiverTerrain", 110f, RiverProfile.StartZ - 8f, RiverProfile.EndZ + 8f, 120, 300));

        k.waterMesh = SceneKit.SaveMesh("MESH_Water", BuildRiverSurface(300, 30, 1.0f));

        k.quadMesh = SceneKit.SaveMesh("MESH_QuadXY", QuadXY(1f));
        k.sphereMesh = SceneKit.SaveMesh("MESH_Sphere", MeshForge.Sphere("GlowSphere", 1f, 2));
        k.skyMesh = SceneKit.SaveMesh("MESH_SkyDome", MeshForge.Sphere("SkyDome", 1f, 3));
        k.decalMesh = SceneKit.SaveMesh("MESH_Decal", MeshForge.Plane("Decal", 1f, 1f, 4, 4));
        k.shaftMesh = SceneKit.SaveMesh("MESH_Shaft", MeshForge.VerticalQuad("LightShaft", 1f, 1f, 6));
        k.gateMesh = SceneKit.SaveMesh("MESH_Gate", MeshForge.Torus("GateRing", 1f, 0.045f, 48, 8));
        k.shardMesh = SceneKit.SaveMesh("MESH_Shard", Crystal("ShardCrystal"));

        // 岩石 6 种、鹅卵石 4 种、水草 5 种、芦苇 3 种、珊瑚 4 种、贝壳 / 海星各 2 种、鱼 4 种、水母 2 种
        k.rocks = new Mesh[6];
        for (int i = 0; i < 6; i++) k.rocks[i] = SceneKit.SaveMesh("MESH_Rock_" + i, MeshForge.Rock(11 + i * 37, 1f, 2));

        k.pebbles = new Mesh[4];
        for (int i = 0; i < 4; i++) k.pebbles[i] = SceneKit.SaveMesh("MESH_Pebble_" + i, MeshForge.Pebble(3 + i * 13, 1f));

        k.kelps = new Mesh[5];
        for (int i = 0; i < 5; i++) k.kelps[i] = SceneKit.SaveMesh("MESH_Kelp_" + i, MeshForge.KelpBlade(5 + i * 23, 1f, 0.34f));

        k.bushes = new Mesh[4];
        k.bushes[0] = SceneKit.SaveMesh("MESH_Bush_0", MeshForge.KelpBush(41, 1f,
            new Color(0.20f, 0.37f, 0.20f), new Color(0.30f, 0.62f, 0.30f), new Color(0.66f, 0.88f, 0.42f)));
        k.bushes[1] = SceneKit.SaveMesh("MESH_Bush_1", MeshForge.KelpBush(57, 1f,
            new Color(0.24f, 0.34f, 0.20f), new Color(0.55f, 0.66f, 0.30f), new Color(0.90f, 0.86f, 0.46f)));
        k.bushes[2] = SceneKit.SaveMesh("MESH_Bush_2", MeshForge.KelpBush(73, 1f,
            new Color(0.18f, 0.36f, 0.34f), new Color(0.30f, 0.62f, 0.58f), new Color(0.60f, 0.88f, 0.80f)));
        k.bushes[3] = SceneKit.SaveMesh("MESH_Bush_3", MeshForge.KelpBush(89, 1f,
            new Color(0.30f, 0.22f, 0.20f), new Color(0.62f, 0.38f, 0.34f), new Color(0.90f, 0.60f, 0.55f)));

        k.roundWeeds = new Mesh[3];
        k.roundWeeds[0] = SceneKit.SaveMesh("MESH_RoundWeed_0", MeshForge.RoundLeafWeed(31, 1f,
            new Color(0.22f, 0.36f, 0.22f), new Color(0.70f, 0.88f, 0.50f)));
        k.roundWeeds[1] = SceneKit.SaveMesh("MESH_RoundWeed_1", MeshForge.RoundLeafWeed(47, 1f,
            new Color(0.24f, 0.30f, 0.18f), new Color(0.88f, 0.82f, 0.46f)));
        k.roundWeeds[2] = SceneKit.SaveMesh("MESH_RoundWeed_2", MeshForge.RoundLeafWeed(63, 1f,
            new Color(0.20f, 0.32f, 0.30f), new Color(0.60f, 0.86f, 0.78f)));

        k.reeds = new Mesh[3];
        for (int i = 0; i < 3; i++) k.reeds[i] = SceneKit.SaveMesh("MESH_Reed_" + i, MeshForge.Reed(7 + i * 19, 1f));

        k.corals = new Mesh[4];
        for (int i = 0; i < 4; i++) k.corals[i] = SceneKit.SaveMesh("MESH_Coral_" + i, MeshForge.Coral(17 + i * 29, 1f, Color.white));

        k.shells = new Mesh[2];
        for (int i = 0; i < 2; i++) k.shells[i] = SceneKit.SaveMesh("MESH_Shell_" + i, MeshForge.Shell(13 + i * 7, 1f));

        k.stars = new Mesh[2];
        for (int i = 0; i < 2; i++) k.stars[i] = SceneKit.SaveMesh("MESH_Star_" + i, MeshForge.Starfish(19 + i * 5, 1f));

        k.jellies = new Mesh[2];
        k.jellies[0] = SceneKit.SaveMesh("MESH_Jelly_0", MeshForge.Jellyfish(23, 1f, new Color(0.62f, 0.94f, 1f), new Color(0.82f, 0.98f, 1f)));
        k.jellies[1] = SceneKit.SaveMesh("MESH_Jelly_1", MeshForge.Jellyfish(31, 1f, new Color(1f, 0.72f, 0.92f), new Color(1f, 0.86f, 0.96f)));

        k.logMesh = SceneKit.SaveMesh("MESH_Log", MeshForge.Log(41, 1f, 0.5f));

        k.fish = new Mesh[8];
        k.fish[0] = SceneKit.SaveMesh("MESH_Fish_0", MeshForge.Fish(51, 1f,
            new Color(0.55f, 0.62f, 0.70f), new Color(0.95f, 0.97f, 1f), new Color(0.78f, 0.88f, 0.96f), true));
        k.fish[1] = SceneKit.SaveMesh("MESH_Fish_1", MeshForge.Fish(63, 1f,
            new Color(0.32f, 0.45f, 0.50f), new Color(0.85f, 0.92f, 0.92f), new Color(0.55f, 0.75f, 0.80f), false));
        k.fish[2] = SceneKit.SaveMesh("MESH_Fish_2", MeshForge.Fish(77, 1f,
            new Color(0.88f, 0.46f, 0.28f), new Color(1f, 0.87f, 0.68f), new Color(1f, 0.72f, 0.46f), true));
        k.fish[3] = SceneKit.SaveMesh("MESH_Fish_3", MeshForge.Fish(89, 1f,
            new Color(0.62f, 0.68f, 0.34f), new Color(0.96f, 0.96f, 0.76f), new Color(0.82f, 0.86f, 0.5f), true));
        k.fish[4] = SceneKit.SaveMesh("MESH_Fish_4", MeshForge.Fish(101, 1f,
            new Color(0.85f, 0.88f, 0.92f), new Color(1f, 1f, 1f), new Color(0.80f, 0.86f, 0.90f), false, false, 1));
        k.fish[5] = SceneKit.SaveMesh("MESH_Fish_5", MeshForge.Fish(113, 1f,
            new Color(0.90f, 0.42f, 0.22f), new Color(1f, 0.82f, 0.60f), new Color(1f, 0.66f, 0.40f), true, false, 2));
        k.fish[6] = SceneKit.SaveMesh("MESH_Fish_6", MeshForge.Fish(127, 1f,
            new Color(0.28f, 0.55f, 0.62f), new Color(0.78f, 0.92f, 0.92f), new Color(0.50f, 0.78f, 0.82f), false, false, 3, true));
        k.fish[7] = SceneKit.SaveMesh("MESH_Fish_7", MeshForge.Fish(139, 1f,
            new Color(0.72f, 0.52f, 0.72f), new Color(0.96f, 0.86f, 0.94f), new Color(0.86f, 0.66f, 0.86f), false, false, 0, true));

        k.playerMesh = SceneKit.SaveMesh("MESH_PlayerFish", MeshForge.Fish(2026, 1f,
            new Color(0.95f, 0.52f, 0.26f), new Color(1f, 0.90f, 0.74f), new Color(1f, 0.74f, 0.46f), true, true));
    }

    /// <summary>水面：沿河道半宽放样的带状网格，边缘藏进岸坡，不会漫到岸上。</summary>
    static Mesh BuildRiverSurface(int resZ, int resX, float widthScale)
    {
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        float z0 = RiverProfile.StartZ - 6f, z1 = RiverProfile.EndZ + 6f;

        for (int zi = 0; zi <= resZ; zi++)
        {
            float tz = zi / (float)resZ;
            float z = Mathf.Lerp(z0, z1, tz);
            float hw = RiverProfile.HalfWidth(z) * widthScale;
            for (int xi = 0; xi <= resX; xi++)
            {
                float tx = xi / (float)resX;
                float x = Mathf.Lerp(-hw, hw, tx);
                verts.Add(new Vector3(x, RiverProfile.WaterY, z));
                uvs.Add(new Vector2(tx, z * 0.25f));
            }
        }

        int stride = resX + 1;
        for (int zi = 0; zi < resZ; zi++)
        {
            for (int xi = 0; xi < resX; xi++)
            {
                int i0 = zi * stride + xi;
                int i1 = i0 + 1;
                int i2 = i0 + stride;
                int i3 = i2 + 1;
                tris.Add(i0); tris.Add(i2); tris.Add(i1);
                tris.Add(i1); tris.Add(i2); tris.Add(i3);
            }
        }

        var mesh = new Mesh();
        mesh.name = "RiverSurface";
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh QuadXY(float size)
    {
        var b = new MeshForge.Buf();
        float h = size * 0.5f;
        b.Add(new Vector3(-h, -h, 0f), new Vector2(0f, 0f));
        b.Add(new Vector3(h, -h, 0f), new Vector2(1f, 0f));
        b.Add(new Vector3(h, h, 0f), new Vector2(1f, 1f));
        b.Add(new Vector3(-h, h, 0f), new Vector2(0f, 1f));
        b.Quad(0, 1, 2, 3);
        b.MakeDoubleSided();
        return b.ToMesh("QuadXY");
    }

    /// <summary>光屑晶体：上下两个锥体，切面感强，配合加色发光。</summary>
    static Mesh Crystal(string name)
    {
        var b = new MeshForge.Buf();
        const int sides = 5;
        float r = 0.5f, top = 0.95f, bot = -0.75f, mid = 0.1f;
        int t = b.Add(new Vector3(0f, top, 0f), new Vector2(0.5f, 1f));
        int bt = b.Add(new Vector3(0f, bot, 0f), new Vector2(0.5f, 0f));
        var ring = new int[sides];
        for (int i = 0; i < sides; i++)
        {
            float a = i / (float)sides * Mathf.PI * 2f;
            ring[i] = b.Add(new Vector3(Mathf.Cos(a) * r, mid + Mathf.Sin(a * 2.3f) * 0.06f, Mathf.Sin(a) * r),
                            new Vector2(i / (float)sides, 0.5f));
        }
        for (int i = 0; i < sides; i++)
        {
            int n = (i + 1) % sides;
            b.Tri(t, ring[i], ring[n]);
            b.Tri(bt, ring[n], ring[i]);
        }
        b.MakeDoubleSided();
        return b.ToMesh(name, true);
    }

    // ============================ 环境 ============================

    static void SetupEnvironment(Kit k)
    {
        RenderSettings.skybox = k.sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.20f, 0.36f, 0.42f);
        RenderSettings.ambientEquatorColor = new Color(0.08f, 0.18f, 0.22f);
        RenderSettings.ambientGroundColor = new Color(0.02f, 0.05f, 0.07f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.0034f;
        RenderSettings.fogColor = new Color(0.16f, 0.42f, 0.48f);
        RenderSettings.reflectionIntensity = 0.4f;

        var keyGo = new GameObject("Sun Shafts (Key Light)");
        var key = keyGo.AddComponent<Light>();
        key.type = LightType.Directional;
        key.color = new Color(1f, 0.96f, 0.88f);
        key.intensity = 0.85f;
        key.shadows = LightShadows.Soft;
        key.shadowStrength = 0.62f;
        key.shadowBias = 0.04f;
        key.shadowNormalBias = 0.35f;
        keyGo.transform.rotation = Quaternion.Euler(52f, -36f, 0f);
        RenderSettings.sun = key;

        var fillGo = new GameObject("Water Fill Light");
        var fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = new Color(0.36f, 0.72f, 0.86f);
        fill.intensity = 0.22f;
        fill.shadows = LightShadows.None;
        fillGo.transform.rotation = Quaternion.Euler(-24f, 150f, 0f);
    }

    // ============================ 地形 / 水面 ============================

    static GameObject BuildTerrain(Kit k, Transform world)
    {
        var go = new GameObject("Riverbed");
        go.transform.SetParent(world, false);
        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = k.terrainMesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = k.terrain;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = true;
        mr.lightProbeUsage = LightProbeUsage.Off;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        var col = go.AddComponent<MeshCollider>();
        col.sharedMesh = k.terrainMesh;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        return go;
    }

    static GameObject BuildWater(Kit k, Transform world)
    {
        var go = new GameObject("WaterSurface");
        go.transform.SetParent(world, false);
        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = k.waterMesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = k.water;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = LightProbeUsage.Off;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return go;
    }

    // ============================ 通用摆放 ============================

    static GameObject Spawn(Transform parent, string name, Mesh mesh, Material mat,
                            Vector3 pos, Vector3 scale, Quaternion rot, bool staticBatch)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = scale;

        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.On;
        mr.receiveShadows = true;
        mr.lightProbeUsage = LightProbeUsage.Off;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;

        if (staticBatch) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        return go;
    }

    static float Rand(System.Random rnd, float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }

    // ============================ 岩石 ============================

    static void BuildRocks(Kit k, Transform props)
    {
        var rnd = new System.Random(20261218);

        // 河道内的石头：越靠岸越大，中间散落小石头
        ScatterRocks(k, props, rnd, 34, -18f, 32f, 0.55f, 1.5f, 0.55f);
        ScatterRocks(k, props, rnd, 62, 32f, 70f, 0.85f, 2.6f, 0.62f);   // 乱石滩
        ScatterRocks(k, props, rnd, 22, 70f, 110f, 0.6f, 1.8f, 0.78f);
        ScatterRocks(k, props, rnd, 40, 110f, 155f, 0.7f, 2.2f, 0.66f);
        ScatterRocks(k, props, rnd, 16, 155f, 245f, 0.5f, 1.6f, 0.80f);

        // 岸坡护岸巨石
        for (int i = 0; i < 70; i++)
        {
            float z = Rand(rnd, -20f, 247f);
            float hw = RiverProfile.HalfWidth(z);
            float side = rnd.NextDouble() < 0.5 ? -1f : 1f;
            float x = side * hw * Rand(rnd, 1.02f, 1.38f);
            float y = RiverProfile.Height(x, z);
            float s = Rand(rnd, 0.8f, 2.4f);
            var mesh = k.rocks[rnd.Next(k.rocks.Length)];
            var mat = PickRock(k, rnd);
            Spawn(props, "BankRock", mesh, mat,
                new Vector3(x, y + s * 0.18f, z),
                new Vector3(s * Rand(rnd, 0.85f, 1.3f), s * Rand(rnd, 0.7f, 1.1f), s * Rand(rnd, 0.85f, 1.3f)),
                Quaternion.Euler(Rand(rnd, -6f, 6f), Rand(rnd, 0f, 360f), Rand(rnd, -6f, 6f)), true);
        }

        // 河床鹅卵石
        ScatterPebbles(k, props, rnd, 120, -18f, 32f);
        ScatterPebbles(k, props, rnd, 70, 32f, 70f);
        ScatterPebbles(k, props, rnd, 40, 70f, 110f);
        ScatterPebbles(k, props, rnd, 55, 110f, 155f);
        ScatterPebbles(k, props, rnd, 90, 155f, 245f);
    }

    static Material PickRock(Kit k, System.Random rnd)
    {
        float t = (float)rnd.NextDouble();
        if (t < 0.45f) return k.rockA;
        if (t < 0.8f) return k.rockB;
        return k.rockC;
    }

    static void ScatterRocks(Kit k, Transform props, System.Random rnd, int count,
                             float z0, float z1, float minS, float maxS, float edgeBias)
    {
        for (int i = 0; i < count; i++)
        {
            float z = Rand(rnd, z0, z1);
            float hw = RiverProfile.HalfWidth(z);
            float side = rnd.NextDouble() < 0.5 ? -1f : 1f;
            float edge = Mathf.Lerp(Rand(rnd, 0.30f, 0.92f), 0.95f, edgeBias);
            float x = side * hw * edge;
            float s = Rand(rnd, minS, maxS);
            float bed = RiverProfile.Height(x, z);
            var mesh = k.rocks[rnd.Next(k.rocks.Length)];
            var mat = PickRock(k, rnd);
            Spawn(props, "Rock", mesh, mat,
                new Vector3(x, bed + s * 0.32f, z),
                new Vector3(s * Rand(rnd, 0.85f, 1.25f), s * Rand(rnd, 0.65f, 1.0f), s * Rand(rnd, 0.85f, 1.25f)),
                Quaternion.Euler(Rand(rnd, -10f, 10f), Rand(rnd, 0f, 360f), Rand(rnd, -10f, 10f)), true);
        }
    }

    static void ScatterPebbles(Kit k, Transform props, System.Random rnd, int count, float z0, float z1)
    {
        for (int i = 0; i < count; i++)
        {
            float z = Rand(rnd, z0, z1);
            float hw = RiverProfile.HalfWidth(z);
            float x = Rand(rnd, -hw * 0.92f, hw * 0.92f);
            float s = Rand(rnd, 0.10f, 0.42f);
            float bed = RiverProfile.Height(x, z);
            Spawn(props, "Pebble", k.pebbles[rnd.Next(k.pebbles.Length)],
                rnd.NextDouble() < 0.6 ? k.pebbleA : k.pebbleB,
                new Vector3(x, bed + s * 0.25f, z),
                new Vector3(s * Rand(rnd, 0.9f, 1.6f), s * Rand(rnd, 0.5f, 0.9f), s * Rand(rnd, 0.9f, 1.6f)),
                Quaternion.Euler(0f, Rand(rnd, 0f, 360f), 0f), true);
        }
    }

    // ============================ 水草 / 芦苇 / 珊瑚 ============================

    static void BuildVegetation(Kit k, Transform props)
    {
        var rnd = new System.Random(777);

        ScatterKelp(k, props, rnd, 58, -18f, 32f, 0.9f, 2.2f);
        ScatterKelp(k, props, rnd, 34, 32f, 70f, 0.7f, 1.8f);
        ScatterKelp(k, props, rnd, 80, 70f, 110f, 1.4f, 3.6f);   // 深潭水草林
        ScatterKelp(k, props, rnd, 46, 110f, 155f, 1.1f, 2.8f);
        ScatterKelp(k, props, rnd, 54, 155f, 245f, 0.8f, 2.0f);

        // 岸上芦苇
        for (int i = 0; i < 110; i++)
        {
            float z = Rand(rnd, -20f, 247f);
            float hw = RiverProfile.HalfWidth(z);
            float side = rnd.NextDouble() < 0.5 ? -1f : 1f;
            float x = side * hw * Rand(rnd, 1.0f, 1.26f);
            float y = RiverProfile.Height(x, z);
            float h = Rand(rnd, 0.8f, 2.2f);
            Spawn(props, "Reed", k.reeds[rnd.Next(k.reeds.Length)], k.reed,
                new Vector3(x, y - 0.05f, z),
                new Vector3(h * 0.9f, h, h * 0.9f),
                Quaternion.Euler(Rand(rnd, -8f, 8f), Rand(rnd, 0f, 360f), Rand(rnd, -8f, 8f)), true);
        }

        // 深潭珊瑚
        for (int i = 0; i < 58; i++)
        {
            float z = Rand(rnd, 70f, 110f);
            float hw = RiverProfile.HalfWidth(z);
            float side = rnd.NextDouble() < 0.5 ? -1f : 1f;
            float x = side * hw * Rand(rnd, 0.35f, 0.92f);
            float y = RiverProfile.Height(x, z);
            float s = Rand(rnd, 0.5f, 1.5f);
            Material mat = rnd.NextDouble() < 0.45 ? k.coralA : (rnd.NextDouble() < 0.6 ? k.coralB : k.coralC);
            Spawn(props, "Coral", k.corals[rnd.Next(k.corals.Length)], mat,
                new Vector3(x, y - 0.06f, z),
                new Vector3(s, s * Rand(rnd, 0.8f, 1.3f), s),
                Quaternion.Euler(Rand(rnd, -6f, 6f), Rand(rnd, 0f, 360f), Rand(rnd, -6f, 6f)), true);
        }
    }

    static void ScatterKelp(Kit k, Transform props, System.Random rnd, int count, float z0, float z1, float minH, float maxH)
    {
        var mats = new[] { k.kelpA, k.kelpB, k.kelpC, k.kelpD, k.kelpE, k.kelpF };
        for (int i = 0; i < count; i++)
        {
            float z = Rand(rnd, z0, z1);
            float hw = RiverProfile.HalfWidth(z);
            // 中央留出游道：水草偏两岸，河心只散少量矮草
            float side = rnd.NextDouble() < 0.5 ? -1f : 1f;
            float edge = Rand(rnd, 0.28f, 0.92f);
            float x = side * hw * edge;
            float y = RiverProfile.Height(x, z);
            float h = Rand(rnd, minH, maxH);
            float kind = (float)rnd.NextDouble();
            Material mat = mats[rnd.Next(mats.Length)];
            Mesh mesh;
            float w;
            if (kind < 0.45f)
            {
                mesh = k.kelps[rnd.Next(k.kelps.Length)];
                w = Mathf.Clamp(h * Rand(rnd, 0.28f, 0.42f), 0.45f, 1.15f);
            }
            else if (kind < 0.75f)
            {
                mesh = k.bushes[rnd.Next(k.bushes.Length)];
                h *= 0.85f;
                w = h * Rand(rnd, 0.8f, 1.1f);
            }
            else
            {
                mesh = k.roundWeeds[rnd.Next(k.roundWeeds.Length)];
                h *= 0.8f;
                w = h * Rand(rnd, 0.7f, 1.0f);
            }
            Spawn(props, "Kelp", mesh, mat,
                new Vector3(x, y - 0.05f, z),
                new Vector3(w, h, w),
                Quaternion.Euler(0f, Rand(rnd, 0f, 360f), 0f), true);
        }
    }

    // ============================ 细节：贝壳 / 海星 / 沉木 / 焦散 ============================

    static void BuildDetail(Kit k, Transform props)
    {
        var rnd = new System.Random(424242);

        // 贝壳与海星
        for (int i = 0; i < 34; i++)
        {
            float z = Rand(rnd, -18f, 245f);
            float hw = RiverProfile.HalfWidth(z);
            float x = Rand(rnd, -hw * 0.85f, hw * 0.85f);
            float y = RiverProfile.Height(x, z);
            float s = Rand(rnd, 0.20f, 0.5f);
            Spawn(props, "Shell", k.shells[rnd.Next(k.shells.Length)], k.shell,
                new Vector3(x, y + 0.03f, z),
                new Vector3(s, s * 0.7f, s),
                Quaternion.Euler(Rand(rnd, -8f, 8f), Rand(rnd, 0f, 360f), 0f), true);
        }
        for (int i = 0; i < 22; i++)
        {
            float z = Rand(rnd, -16f, 245f);
            float hw = RiverProfile.HalfWidth(z);
            float x = Rand(rnd, -hw * 0.9f, hw * 0.9f);
            float y = RiverProfile.Height(x, z);
            float s = Rand(rnd, 0.22f, 0.52f);
            Spawn(props, "Starfish", k.stars[rnd.Next(k.stars.Length)], k.star,
                new Vector3(x, y + 0.04f, z),
                new Vector3(s, s, s),
                Quaternion.Euler(0f, Rand(rnd, 0f, 360f), 0f), true);
        }

        // 第四章：沉木
        float logZ = 132f;
        float bed = RiverProfile.Height(0f, logZ);
        var logGo = Spawn(props, "SunkenLog", k.logMesh, k.log,
            new Vector3(0.4f, bed + 0.55f, logZ),
            new Vector3(1.5f, 1.4f, 7.5f),
            Quaternion.Euler(0f, 22f, -4f), true);
        logGo.isStatic = true;

        // 沉木旁的断枝
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f * Mathf.PI * 2f;
            float x = Mathf.Cos(a) * Rand(rnd, 1.2f, 3.4f);
            float z = logZ + Mathf.Sin(a) * Rand(rnd, 1.5f, 4.5f);
            float s = Rand(rnd, 0.15f, 0.34f);
            Spawn(props, "Branch", k.logMesh, k.log,
                new Vector3(x, RiverProfile.Height(x, z) + 0.12f, z),
                new Vector3(s, s, s * Rand(rnd, 3f, 6f)),
                Quaternion.Euler(Rand(rnd, -20f, 20f), Rand(rnd, 0f, 360f), Rand(rnd, -20f, 20f)), true);
        }

        // 河床焦散光斑
        for (int i = 0; i < 30; i++)
        {
            float z = Rand(rnd, -18f, 245f);
            float hw = RiverProfile.HalfWidth(z);
            float x = Rand(rnd, -hw * 0.85f, hw * 0.85f);
            float y = RiverProfile.Height(x, z) + 0.08f;
            float s = Rand(rnd, 2.2f, 6.0f);
            var go = Spawn(props, "CausticPatch", k.decalMesh, k.causticDecal,
                new Vector3(x, y, z), new Vector3(s, 1f, s),
                Quaternion.Euler(0f, Rand(rnd, 0f, 360f), 0f), false);
            go.AddComponent<CausticsDrift>();
        }
    }

    // ============================ 生物：鱼群 / 水母 ============================

    static void BuildCreatures(Kit k, Transform props)
    {
        var rnd = new System.Random(9182);

        // 各章的鱼群
        AddSchools(k, props, rnd, -18f, 32f, 4, 3.0f, 0);
        AddSchools(k, props, rnd, 32f, 70f, 4, 3.4f, 1);
        AddSchools(k, props, rnd, 70f, 110f, 3, 3.8f, 2);
        AddSchools(k, props, rnd, 112f, 150f, 4, 4.0f, 3);
        AddSchools(k, props, rnd, 158f, 236f, 5, 4.6f, 4);

        // 零星巡游的大鱼，点缀水面层次
        AddLonerFish(k, props, rnd, 12, 40f, 236f);

        // 第三章：水母
        for (int i = 0; i < 12; i++)
        {
            float z = Rand(rnd, 70f, 110f);
            float hw = RiverProfile.HalfWidth(z);
            float x = Rand(rnd, -hw * 0.7f, hw * 0.7f);
            float bed2 = RiverProfile.Height(x, z);
            float y = Mathf.Lerp(bed2 + 0.9f, RiverProfile.WaterY - 1.0f, Rand(rnd, 0.25f, 0.95f));
            float s = Rand(rnd, 0.45f, 1.15f);
            var go = Spawn(props, "Jellyfish", k.jellies[rnd.Next(k.jellies.Length)],
                rnd.NextDouble() < 0.6 ? k.jellyA : k.jellyB,
                new Vector3(x, y, z), Vector3.one * s, Quaternion.Euler(0f, Rand(rnd, 0f, 360f), 0f), false);
            go.AddComponent<JellyDrift>();
        }
    }

    static void AddSchools(Kit k, Transform props, System.Random rnd, float z0, float z1, int schools, float radius, int preferredMesh)
    {
        for (int s = 0; s < schools; s++)
        {
            float z = Rand(rnd, z0, z1);
            float hw = RiverProfile.HalfWidth(z);
            float x = Rand(rnd, -hw * 0.5f, hw * 0.5f);
            float bed = RiverProfile.Height(x, z);
            Vector3 center = new Vector3(x, Mathf.Lerp(bed + 0.9f, RiverProfile.WaterY - 0.9f, Rand(rnd, 0.3f, 0.85f)), z);
            var schoolGo = new GameObject("FishSchool");
            schoolGo.transform.SetParent(props, false);
            schoolGo.transform.localPosition = center;
            var wander = schoolGo.AddComponent<SchoolWander>();
            wander.center = center;
            wander.radius = radius;
            wander.speed = Rand(rnd, 0.14f, 0.26f);

            int count = rnd.Next(5, 9);
            for (int i = 0; i < count; i++)
            {
                // 鱼群内混合鱼种：一部分跟随本章偏好，其余随机换色换体型
                int mi = rnd.NextDouble() < 0.4 ? preferredMesh % k.fish.Length : rnd.Next(k.fish.Length);
                Mesh mesh = k.fish[mi];
                Material mat = k.fishMats[mi % k.fishMats.Length];
                Vector3 local = new Vector3(Rand(rnd, -1.6f, 1.6f), Rand(rnd, -0.6f, 0.6f), Rand(rnd, -1.8f, 1.8f));
                float fs = Rand(rnd, 0.32f, 0.62f);
                // 体型差异：扁宽鱼略压身高，圆胖鱼略抬身高
                float sy = fs * (mi == 3 || mi == 6 ? 0.85f : (mi == 5 ? 1.12f : 1f));
                var fish = Spawn(schoolGo.transform, "Fish", mesh, mat,
                    local, new Vector3(fs, sy, fs),
                    Quaternion.Euler(Rand(rnd, -6f, 6f), Rand(rnd, -14f, 14f), 0f), false);
                fish.AddComponent<SwimmingFish>();
            }
        }
    }

    static void AddLonerFish(Kit k, Transform props, System.Random rnd, int count, float z0, float z1)
    {
        for (int i = 0; i < count; i++)
        {
            float z = Rand(rnd, z0, z1);
            float hw = RiverProfile.HalfWidth(z);
            float x = Rand(rnd, -hw * 0.55f, hw * 0.55f);
            float bed = RiverProfile.Height(x, z);
            Vector3 center = new Vector3(x, Mathf.Lerp(bed + 1.0f, RiverProfile.WaterY - 1.1f, Rand(rnd, 0.3f, 0.8f)), z);
            var go = new GameObject("LonerFish");
            go.transform.SetParent(props, false);
            go.transform.localPosition = center;
            var wander = go.AddComponent<SchoolWander>();
            wander.center = center;
            wander.radius = Rand(rnd, 3.0f, 5.5f);
            wander.speed = Rand(rnd, 0.10f, 0.20f);

            int mi = rnd.Next(k.fish.Length);
            float fs = Rand(rnd, 0.55f, 0.85f);
            float sy = fs * (mi == 3 || mi == 6 ? 0.85f : (mi == 5 ? 1.12f : 1f));
            var fish = Spawn(go.transform, "Fish", k.fish[mi], k.fishMats[mi % k.fishMats.Length],
                Vector3.zero, new Vector3(fs, sy, fs),
                Quaternion.Euler(0f, Rand(rnd, 0f, 360f), 0f), false);
            fish.AddComponent<SwimmingFish>();
        }
    }

    // ============================ 氛围：光柱 / 浮游微粒 ============================

    static void BuildAtmosphere(Kit k, Transform props)
    {
        var rnd = new System.Random(555);

        // 水下光柱
        for (int i = 0; i < 16; i++)
        {
            float z = Rand(rnd, -18f, 245f);
            float hw = RiverProfile.HalfWidth(z);
            float x = Rand(rnd, -hw * 0.75f, hw * 0.75f);
            float h = Rand(rnd, 6f, 14f);
            float w = Rand(rnd, 1.4f, 3.6f);
            var go = Spawn(props, "LightShaft", k.shaftMesh, k.shaft,
                new Vector3(x, RiverProfile.WaterY - 0.2f, z),
                new Vector3(w, h, w),
                Quaternion.Euler(0f, Rand(rnd, 0f, 360f), 0f), false);
            var drift = go.AddComponent<LightShaftDrift>();
            drift.rotateSpeed = Rand(rnd, 1.5f, 4.5f);
            drift.flicker = Rand(rnd, 0.15f, 0.35f);
        }
    }

    // ============================ 光门 ============================

    static GateRing[] BuildGates(Kit k, Transform world)
    {
        var list = new List<GateRing>();

        for (int i = 0; i < WorldPlan.Chapters.Length; i++)
        {
            var ch = WorldPlan.Chapters[i];
            float z = ch.gateZ;
            float hw = RiverProfile.HalfWidth(z);
            float bed = RiverProfile.Height(0f, z);
            float radius = Mathf.Clamp(hw * 0.48f, 2.2f, 4.8f);
            float cy = Mathf.Clamp(bed + radius * 0.85f, -2.3f, -0.95f);

            var gateGo = new GameObject("Gate_" + (i + 1) + "_" + ch.title);
            gateGo.transform.SetParent(world, false);
            gateGo.transform.localPosition = new Vector3(0f, cy, z);

            var ring = Spawn(gateGo.transform, "Ring", k.gateMesh, k.gate,
                Vector3.zero, Vector3.one * radius, Quaternion.identity, false);
            // 外圈柔光：用小圆环叠出来，不依赖贴图，任何距离都不会出现硬边方块
            var aura = Spawn(gateGo.transform, "Aura", k.gateMesh, k.gateAura,
                Vector3.zero, Vector3.one * (radius * 1.12f), Quaternion.identity, false);
            var aura2 = Spawn(gateGo.transform, "AuraOuter", k.gateMesh, k.gateAura,
                Vector3.zero, Vector3.one * (radius * 1.30f), Quaternion.identity, false);

            var lightGo = new GameObject("GateLight");
            lightGo.transform.SetParent(gateGo.transform, false);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = ch.accent;
            light.range = Mathf.Max(12f, radius * 4f);
            light.intensity = 1.3f;
            light.shadows = LightShadows.None;

            // 水墙：整个河宽的静态碰撞体，开门后关闭
            var barrierGo = new GameObject("Barrier");
            barrierGo.transform.SetParent(world, false);
            barrierGo.transform.localPosition = new Vector3(0f, 0f, z);
            var box = barrierGo.AddComponent<BoxCollider>();
            box.size = new Vector3(hw * 2.1f, 9f, 0.6f);

            var gate = gateGo.AddComponent<GateRing>();
            gate.chapter = i;
            gate.ringRenderer = ring.GetComponent<MeshRenderer>();
            gate.auraRenderer = aura.GetComponent<MeshRenderer>();
            gate.gateLight = light;
            gate.barrier = box;
            list.Add(gate);

            // 门两侧的守护石
            for (int s = -1; s <= 1; s += 2)
            {
                float px = s * hw * 0.95f;
                float ps = Mathf.Clamp(radius * 0.55f, 1.0f, 2.4f);
                Spawn(world, "GateStone", k.rocks[(i + (s > 0 ? 1 : 0)) % k.rocks.Length], PickRock(k, new System.Random(i * 7 + s)),
                    new Vector3(px, RiverProfile.Height(px, z) + ps * 0.3f, z),
                    new Vector3(ps, ps * 1.5f, ps),
                    Quaternion.Euler(0f, i * 37f + s * 20f, 0f), true);
            }
        }

        return list.ToArray();
    }

    // ============================ 光屑 ============================

    static MemoryShard[] BuildShards(Kit k, Transform world)
    {
        var list = new List<MemoryShard>();

        for (int c = 0; c < WorldPlan.Chapters.Length; c++)
        {
            var ch = WorldPlan.Chapters[c];
            var positions = WorldPlan.ShardPositions(c);

            for (int i = 0; i < positions.Length; i++)
            {
                var go = new GameObject("Shard_" + (c + 1) + "_" + (i + 1));
                go.transform.SetParent(world, false);
                go.transform.localPosition = positions[i];

                var visual = Spawn(go.transform, "Visual", k.shardMesh, k.shard,
                    Vector3.zero, Vector3.one * 0.42f, Quaternion.Euler(0f, 0f, 0f), false);

                // 光晕做成子物体：随 visual 一起显隐、一起呼吸，且任何角度看都是圆的
                var haloGo = Spawn(visual.transform, "Halo", k.sphereMesh, k.shard,
                    Vector3.zero, Vector3.one * 0.95f, Quaternion.identity, false);
                haloGo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

                var lightGo = new GameObject("Light");
                lightGo.transform.SetParent(go.transform, false);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = ch.accent;
                light.range = 6f;
                light.intensity = 0.9f;
                light.shadows = LightShadows.None;

                var shard = go.AddComponent<MemoryShard>();
                shard.chapter = c;
                shard.index = i;
                shard.memoryName = WorldPlan.MemoryOf(c, i);
                shard.visual = visual.transform;
                shard.glowRenderer = visual.GetComponent<MeshRenderer>();
                shard.halo = light;
                shard.pickupRadius = 2.0f;

                // 光屑底座：一块小石头，让光屑不悬空太突兀
                float bed = RiverProfile.Height(positions[i].x, positions[i].z);
                Spawn(world, "ShardStone", k.pebbles[i % k.pebbles.Length], k.pebbleB,
                    new Vector3(positions[i].x, bed + 0.06f, positions[i].z),
                    new Vector3(0.42f, 0.3f, 0.42f), Quaternion.Euler(0f, i * 43f, 0f), true);

                list.Add(shard);
            }
        }

        return list.ToArray();
    }

    // ============================ 溪声（支线旁白气泡） ============================

    static StreamWhisper[] BuildWhispers(Kit k, Transform world)
    {
        var list = new List<StreamWhisper>();

        for (int c = 0; c < WorldPlan.Chapters.Length; c++)
        {
            var ch = WorldPlan.Chapters[c];
            var positions = WorldPlan.WhisperPositions(c);
            if (ch.whisperNames == null || ch.whisperLines == null) continue;

            for (int i = 0; i < positions.Length; i++)
            {
                var go = new GameObject("Whisper_" + (c + 1) + "_" + (i + 1));
                go.transform.SetParent(world, false);
                go.transform.localPosition = positions[i];

                var visual = Spawn(go.transform, "Visual", k.sphereMesh, k.mote,
                    Vector3.zero, Vector3.one * 0.3f, Quaternion.identity, false);
                visual.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

                var w = go.AddComponent<StreamWhisper>();
                w.chapter = c;
                w.albumName = ch.whisperNames[i % ch.whisperNames.Length];
                w.line = ch.whisperLines[i % ch.whisperLines.Length];
                w.triggerRadius = 2.4f;
                w.visual = visual.transform;

                list.Add(w);
            }
        }

        return list.ToArray();
    }

    // ============================ 隐藏秘密（贝壳 / 海星） ============================

    static SecretFind[] BuildSecrets(Kit k, Transform world)
    {
        var list = new List<SecretFind>();

        for (int c = 0; c < WorldPlan.Chapters.Length; c++)
        {
            var ch = WorldPlan.Chapters[c];
            var positions = WorldPlan.SecretPositions(c);
            if (ch.secretNames == null || ch.secretLines == null) continue;

            for (int i = 0; i < positions.Length; i++)
            {
                bool useShell = (i % 2 == 0);
                var mesh = useShell ? k.shells[i % k.shells.Length] : k.stars[i % k.stars.Length];
                var mat = useShell ? k.shell : k.star;

                var go = new GameObject("Secret_" + (c + 1) + "_" + (i + 1));
                go.transform.SetParent(world, false);
                go.transform.localPosition = positions[i];

                var visual = Spawn(go.transform, "Visual", mesh, mat,
                    Vector3.zero, Vector3.one * 0.55f, Quaternion.Euler(0f, i * 60f, 0f), false);
                visual.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

                var haloGo = Spawn(visual.transform, "Halo", k.sphereMesh, k.mote,
                    Vector3.zero, Vector3.one * 1.0f, Quaternion.identity, false);
                haloGo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

                var lightGo = new GameObject("Light");
                lightGo.transform.SetParent(go.transform, false);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(0.6f, 0.85f, 1f);
                light.range = 5f;
                light.intensity = 0.7f;
                light.shadows = LightShadows.None;

                var secret = go.AddComponent<SecretFind>();
                secret.chapter = c;
                secret.secretName = ch.secretNames[i % ch.secretNames.Length];
                secret.line = ch.secretLines[i % ch.secretLines.Length];
                secret.triggerRadius = 2.0f;
                secret.visual = visual.transform;
                secret.halo = light;

                float bed = RiverProfile.Height(positions[i].x, positions[i].z);
                Spawn(world, "SecretStone", k.pebbles[i % k.pebbles.Length], k.pebbleB,
                    new Vector3(positions[i].x, bed + 0.05f, positions[i].z),
                    new Vector3(0.36f, 0.26f, 0.36f), Quaternion.Euler(0f, i * 37f, 0f), true);

                list.Add(secret);
            }
        }

        return list.ToArray();
    }

    // ============================ 沿途 NPC 小鱼（可对话） ============================

    static NpcTalk[] BuildNpcs(Kit k, Transform world)
    {
        var list = new List<NpcTalk>();

        for (int i = 0; i < WorldPlan.Npcs.Length; i++)
        {
            var npc = WorldPlan.Npcs[i];
            Vector3 pos = WorldPlan.NpcPosition(i);

            var go = new GameObject("Npc_" + npc.name);
            go.transform.SetParent(world, false);
            go.transform.localPosition = pos;

            int mi = Mathf.Clamp(npc.matIndex, 0, k.fish.Length - 1);
            var fish = Spawn(go.transform, "Body", k.fish[mi], k.fishMats[mi % k.fishMats.Length],
                Vector3.zero, Vector3.one * npc.scale, Quaternion.Euler(0f, 180f, 0f), false);
            fish.AddComponent<SwimmingFish>();

            // 小范围缓慢徘徊
            var wander = go.AddComponent<SchoolWander>();
            wander.center = pos;
            wander.radius = 2.2f;
            wander.speed = 0.12f;
            wander.verticalBob = 0.4f;

            // 头顶常驻光环，让 NPC 一眼区别于普通鱼群
            var halo = Spawn(fish.transform, "NpcHalo", k.sphereMesh, k.mote,
                new Vector3(0f, 0.7f, 0f), Vector3.one * 0.7f, Quaternion.identity, false);
            halo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var lightGo = new GameObject("NpcLight");
            lightGo.transform.SetParent(go.transform, false);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.92f, 0.6f);
            light.range = 6f;
            light.intensity = 0.8f;
            light.shadows = LightShadows.None;

            var talk = go.AddComponent<NpcTalk>();
            talk.npcName = npc.name;
            talk.line = npc.line;
            talk.triggerRadius = 2.6f;
            talk.visual = fish.transform;

            list.Add(talk);
        }

        return list.ToArray();
    }

    // ============================ 支线：迷途小鱼 ============================

    static NpcTalk[] BuildSideQuestFish(Kit k, Transform world)
    {
        var list = new List<NpcTalk>();

        for (int i = 0; i < WorldPlan.SideQuestFish.Length; i++)
        {
            var npc = WorldPlan.SideQuestFish[i];
            Vector3 pos = WorldPlan.SideQuestPosition(i);

            var go = new GameObject("SideFish_" + npc.name);
            go.transform.SetParent(world, false);
            go.transform.localPosition = pos;

            int mi = Mathf.Clamp(npc.matIndex, 0, k.fish.Length - 1);
            var fish = Spawn(go.transform, "Body", k.fish[mi], k.fishMats[mi % k.fishMats.Length],
                Vector3.zero, Vector3.one * npc.scale, Quaternion.Euler(0f, 180f, 0f), false);
            fish.AddComponent<SwimmingFish>();

            var wander = go.AddComponent<SchoolWander>();
            wander.center = pos;
            wander.radius = 1.8f;
            wander.speed = 0.1f;
            wander.verticalBob = 0.35f;

            // 青绿色光环，与剧情 NPC 的暖金光区分
            var halo = Spawn(fish.transform, "SideHalo", k.sphereMesh, k.mote,
                new Vector3(0f, 0.7f, 0f), Vector3.one * 0.62f, Quaternion.identity, false);
            halo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var lightGo = new GameObject("SideLight");
            lightGo.transform.SetParent(go.transform, false);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.62f, 1f, 0.78f);
            light.range = 5f;
            light.intensity = 0.7f;
            light.shadows = LightShadows.None;

            var talk = go.AddComponent<NpcTalk>();
            talk.npcName = npc.name;
            talk.line = npc.line;
            talk.triggerRadius = 2.6f;
            talk.visual = fish.transform;
            talk.sideQuest = true;
            talk.sideIndex = i;

            list.Add(talk);
        }

        return list.ToArray();
    }

    // ============================ 玩家 / 相机 ============================

    static void BuildPlayerAndCamera(Kit k, Transform world, GameObject[] backgroundObjects, out FishPlayer player, out Camera cam, out CameraRig rig)
    {
        var go = new GameObject("PlayerFish");
        go.transform.SetParent(world, false);
        go.transform.localPosition = new Vector3(0f, -1.45f, RiverProfile.SpawnZ);
        go.tag = "Player";

        var rb = go.AddComponent<Rigidbody>();
        rb.mass = 1f;
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        var col = go.AddComponent<SphereCollider>();
        col.radius = 0.36f;
        col.center = new Vector3(0f, 0f, 0.02f);

        var visual = Spawn(go.transform, "Visual", k.playerMesh, k.playerMat,
            Vector3.zero, Vector3.one * 0.95f, Quaternion.identity, false);
        visual.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
        var swim = visual.AddComponent<SwimmingFish>();
        swim.tailAmplitude = 0.14f;
        swim.frequency = 2.0f;
        swim.waveNumber = 2.0f;

        // 相机
        var camGo = new GameObject("Main Camera");
        camGo.transform.SetParent(world, false);
        camGo.tag = "MainCamera";
        camGo.transform.localPosition = new Vector3(0f, -0.7f, RiverProfile.SpawnZ - 3.4f);

        cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 900f;
        cam.fieldOfView = 62f;
        cam.allowHDR = true;
        cam.allowMSAA = true;
        cam.backgroundColor = new Color(0.03f, 0.12f, 0.16f);

        camGo.AddComponent<AudioListener>();

        var cameraRig = camGo.AddComponent<CameraRig>();
        cameraRig.distance = 3.6f;
        cameraRig.height = 0.6f;
        cameraRig.fovThirdPerson = 62f;
        cameraRig.fovFirstPerson = 68f;

        var post = camGo.AddComponent<UnderwaterPostFX>();
        post.fxMaterial = k.post;
        post.wave = 0.0016f;
        post.vignette = 0.55f;

        // 沉浸 / MR 透显双模式控制器（默认沉浸水底；真机按 README 开启 MR 透显）
        var mrMode = camGo.AddComponent<MRModeController>();
        mrMode.cam = cam;
        mrMode.postFX = post;
        mrMode.backgroundObjects = backgroundObjects;

        player = go.AddComponent<FishPlayer>();
        player.visualRoot = visual.transform;
        player.viewCamera = cam;
        cameraRig.player = player;
        cameraRig.cam = cam;
        rig = cameraRig;

        // 随身浮游微粒
        var moteGo = new GameObject("Motes");
        moteGo.transform.SetParent(camGo.transform.parent, false);
        var motes = moteGo.AddComponent<MoteField>();
        motes.follow = player.transform;
        motes.material = k.mote;
        motes.tint = new Color(0.80f, 0.95f, 1f, 1f);
    }

    // ============================ HUD / 音频 / 导演 ============================

    static HudController BuildHud(FishPlayer player)
    {
        var go = new GameObject("HUD");
        var hud = go.AddComponent<HudController>();
        hud.player = player;
        return hud;
    }

    static AudioDirector BuildAudio()
    {
        var go = new GameObject("Audio");
        return go.AddComponent<AudioDirector>();
    }

    static void BuildDirector(FishPlayer player, HudController hud, AudioDirector audio, GateRing[] gates, MemoryShard[] shards, SecretFind[] secrets, NpcTalk[] npcs)
    {
        var go = new GameObject("Director");
        var dir = go.AddComponent<ChapterDirector>();
        dir.player = player;
        dir.hud = hud;
        dir.audioDirector = audio;
        dir.gates = gates;
        dir.shards = shards;
        dir.secrets = secrets;
        dir.npcs = npcs;
        go.AddComponent<DebugShots>();   // 打包后加 -autoshot 参数可自动巡检截图
    }

    // ============================ 质量与工程设置 ============================

    static void ApplyQualityAndPlayerSettings()
    {
        QualitySettings.pixelLightCount = 6;
        QualitySettings.shadowDistance = 70f;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.antiAliasing = 2;
        QualitySettings.vSyncCount = 1;

        try
        {
            PlayerSettings.companyName = "Microscape Studio";
            PlayerSettings.productName = "小溪游鱼 River Minnow";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.student.riverminnow");
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.student.riverminnow");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.gpuSkinning = true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[WorldBuilder] 工程设置写入失败（可手动设置）：" + e.Message);
        }
    }
}
