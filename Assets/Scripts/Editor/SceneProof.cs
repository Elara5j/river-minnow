using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 场景自检：打开主场景，沿河道拍 5 张预览图，用来确认地形、道具、光照、着色器都正常。
/// 输出到 Assets/Proof/shot_XX.png，可直接在编辑器里看。
/// </summary>
public static class SceneProof
{
    public const string Dir = "Assets/Proof";

    [MenuItem("Fish/④ 拍摄场景预览", false, 4)]
    public static void Capture()
    {
        if (!File.Exists(WorldBuilder.ScenePath))
        {
            Debug.LogError("[SceneProof] 找不到主场景，先生成场景");
            return;
        }

        EditorSceneManager.OpenScene(WorldBuilder.ScenePath);
        Directory.CreateDirectory(Dir);

        Shot("shot_01_shallow", new Vector3(0f, 1.0f, -26f), new Vector3(4f, 0.0f, 30f), 55f);
        Shot("shot_02_rapids", new Vector3(0f, 0.2f, 44f), new Vector3(3f, -0.3f, 56f), 60f);
        Shot("shot_03_pool", new Vector3(0f, -0.4f, 88f), new Vector3(0f, -0.6f, 104f), 62f);
        Shot("shot_04_log", new Vector3(0f, 2.0f, 132f), new Vector3(1.5f, -0.2f, 144f), 60f);
        Shot("shot_05_mouth", new Vector3(0f, 3.2f, 190f), new Vector3(0f, 0.0f, 220f), 62f);
        Shot("shot_06_gate", new Vector3(0f, -0.6f, 18f), new Vector3(0f, -1.0f, 30f), 58f);

        AssetDatabase.Refresh();
        Debug.Log("[SceneProof] 预览图输出到 " + Dir);
    }

    [MenuItem("Fish/⑦ 补拍不同视角截图", false, 7)]
    public static void CaptureExtra()
    {
        if (!File.Exists(WorldBuilder.ScenePath))
        {
            Debug.LogError("[SceneProof] 找不到主场景，先生成场景");
            return;
        }

        EditorSceneManager.OpenScene(WorldBuilder.ScenePath);
        Directory.CreateDirectory("Publish/Screenshots");

        // 俯视全景：高位斜俯河道与两岸
        ShotHiRes("shot_07_topdown", new Vector3(0f, 5.5f, 90f), new Vector3(0f, -3f, 90f), 55f);
        // 第一人称鱼眼：低机位贴近河床朝前游
        ShotHiRes("shot_08_firstperson", new Vector3(0f, -1.8f, 40f), new Vector3(0f, -1.4f, 70f), 70f);
        // 侧面中景：乱石滩右侧朝河心横拍，收录两侧鱼群与水草
        ShotHiRes("shot_09_side", new Vector3(6.5f, -1.6f, 58f), new Vector3(0f, -1.6f, 62f), 55f);
        // NPC 近景：第三章剧情小鱼「小尾鳊」，相机停在侧前方 4.5 米，完整入镜
        var npcPos = WorldPlan.NpcPosition(2);
        ShotHiRes("shot_10_npc", npcPos + new Vector3(4.5f, 0.3f, -2f), npcPos, 40f);

        AssetDatabase.Refresh();
        Debug.Log("[SceneProof] 不同视角截图输出到 Publish/Screenshots");
    }

    [MenuItem("Fish/⑤ 场景诊断", false, 5)]
    public static void Dump()
    {
        EditorSceneManager.OpenScene(WorldBuilder.ScenePath);

        var sky = RenderSettings.skybox;
        Debug.Log("[Diag] skybox=" + (sky == null ? "null" : sky.name + " shader=" + sky.shader.name + " supported=" + sky.shader.isSupported)
                  + " ambientMode=" + RenderSettings.ambientMode);

        var all = Object.FindObjectsOfType<MeshRenderer>();
        int shafts = 0, auras = 0, terrain = 0;
        for (int i = 0; i < all.Length; i++)
        {
            var r = all[i];
            string n = r.gameObject.name;
            if (n != "LightShaft" && n != "Aura" && n != "AuraOuter" && n != "Riverbed" && n != "WaterSurface" && n != "SkyDome") continue;

            var mf = r.GetComponent<MeshFilter>();
            var mat = r.sharedMaterial;
            string tex = "-";
            if (mat != null && mat.HasProperty("_MainTex"))
            {
                var t = mat.GetTexture("_MainTex");
                tex = t == null ? "NULL" : t.name;
            }
            string uv = (mf != null && mf.sharedMesh != null) ? mf.sharedMesh.uv.Length.ToString() : "?";
            Debug.Log("[Diag] " + n + " mat=" + (mat == null ? "null" : mat.name) + " shader=" + (mat == null ? "-" : mat.shader.name)
                      + " mainTex=" + tex + " uvCount=" + uv + " scale=" + r.transform.lossyScale);

            if (n == "LightShaft") shafts++;
            else if (n == "Aura" || n == "AuraOuter") auras++;
            else terrain++;
            if (shafts > 1 && auras > 1 && terrain > 1) break;
        }
        // 找出场景里体积最大的渲染器，定位异常黑块
        var list = new System.Collections.Generic.List<MeshRenderer>(Object.FindObjectsOfType<MeshRenderer>());
        list.Sort((a, b) => b.bounds.size.sqrMagnitude.CompareTo(a.bounds.size.sqrMagnitude));
        for (int i = 0; i < list.Count && i < 12; i++)
        {
            var r = list[i];
            var mat = r.sharedMaterial;
            string col = "-";
            if (mat != null && mat.HasProperty("_Color"))
            {
                var c = mat.GetColor("_Color");
                col = string.Format("({0:0.00},{1:0.00},{2:0.00})", c.r, c.g, c.b);
            }
            Debug.Log("[Diag big] " + r.gameObject.name + " size=" + r.bounds.size + " pos=" + r.bounds.center
                      + " mat=" + (mat == null ? "null" : mat.name) + " color=" + col + " enabled=" + r.enabled);
        }

        Debug.Log("[Diag] done");
    }

    [MenuItem("Fish/⑥ 分层排查", false, 6)]
    public static void Isolate()
    {
        EditorSceneManager.OpenScene(WorldBuilder.ScenePath);
        Directory.CreateDirectory(Dir);
        var p = new Vector3(0f, 2.0f, 132f);
        var t = new Vector3(1.5f, -0.2f, 144f);

        Shot("dbg_00_all", p, t, 60f);

        SetByName("WaterSurface", false);
        Shot("dbg_01_noWater", p, t, 60f);
        SetByName("WaterSurface", true);

        SetByName("LightShaft", false);
        Shot("dbg_02_noShaft", p, t, 60f);
        SetByName("LightShaft", true);

        SetByMaterial("M_CausticDecal", false);
        Shot("dbg_03_noDecal", p, t, 60f);
        SetByMaterial("M_CausticDecal", true);

        Debug.Log("[Isolate] 分层排查完成");
    }

    static void SetByName(string goName, bool on)
    {
        var rs = Object.FindObjectsOfType<MeshRenderer>();
        foreach (var r in rs)
            if (r.gameObject.name == goName) r.enabled = on;
    }

    static void SetByMaterial(string matName, bool on)
    {
        var rs = Object.FindObjectsOfType<MeshRenderer>();
        foreach (var r in rs)
            if (r.sharedMaterial != null && r.sharedMaterial.name.StartsWith(matName)) r.enabled = on;
    }

    static void ShotHiRes(string name, Vector3 pos, Vector3 target, float fov)
    {
        GameObject go = null;
        try
        {
            go = new GameObject("ProofCamera");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 900f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = false;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation((target - pos).normalized, Vector3.up);

            var postMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Materials/M_PostFX.mat");
            if (postMat != null)
            {
                go.AddComponent<AudioListener>();
                var post = go.AddComponent<UnderwaterPostFX>();
                post.fxMaterial = postMat;
            }

            const int W = 2560, H = 1440;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;

            File.WriteAllBytes("Publish/Screenshots/" + name + ".jpg", tex.EncodeToJPG(85));

            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);
            Debug.Log("[ShotHiRes] " + name + " 完成");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[ShotHiRes] " + name + " 失败：" + e.Message);
        }
        finally
        {
            if (go != null) Object.DestroyImmediate(go);
        }
    }

    static void Shot(string name, Vector3 pos, Vector3 target, float fov)
    {
        var go = new GameObject("ProofCamera");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 900f;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.allowHDR = false;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.LookRotation((target - pos).normalized, Vector3.up);

        // 带上水下后期，预览效果 = 玩家实际看到的效果
        var postMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Materials/M_PostFX.mat");
        if (postMat != null)
        {
            go.AddComponent<AudioListener>();
            var post = go.AddComponent<UnderwaterPostFX>();
            post.fxMaterial = postMat;
        }

        const int W = 1280, H = 720;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = null;

        cam.targetTexture = null;
        File.WriteAllBytes(Dir + "/" + name + ".png", tex.EncodeToPNG());

        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(go);
    }
}
