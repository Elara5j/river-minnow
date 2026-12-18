using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 程序生成 1024×1024 应用占位图标，并注册到 Android / Standalone 的 PlayerSettings。
/// 这是占位图，正式提交前可在 Project Settings → Player → Icons 替换为美术出的 1024 图标。
/// 菜单：Fish → ⑧ 生成应用占位图标
/// </summary>
public static class AppIconSetup
{
    const int Size = 1024;
    const string IconPath = "Assets/Generated/Textures/AppIcon_1024.png";

    [MenuItem("Fish/⑧ 生成应用占位图标", false, 8)]
    public static void GenerateAndAssign()
    {
        Directory.CreateDirectory("Assets/Generated/Textures");
        Texture2D tex = DrawIcon();
        File.WriteAllBytes(IconPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceUpdate);

        var imp = AssetImporter.GetAtPath(IconPath) as TextureImporter;
        if (imp != null)
        {
            imp.maxTextureSize = 1024;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }

        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (icon == null)
        {
            Debug.LogError("[AppIcon] 图标纹理加载失败：" + IconPath);
            return;
        }

        // Android 与 Standalone 都挂同一占位图标，Unity 按各密度缩放
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, new[] { icon }, IconKind.Application);
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Standalone, new[] { icon }, IconKind.Application);

        AssetDatabase.SaveAssets();
        Debug.Log("[AppIcon] 1024 占位图标已生成并注册到 Android / Standalone：" + IconPath);
    }

    static Texture2D DrawIcon()
    {
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        Color top = new Color(0.10f, 0.43f, 0.55f);
        Color bottom = new Color(0.05f, 0.22f, 0.32f);
        Color fish = new Color(0.91f, 0.96f, 0.94f);
        Color eye = new Color(0.08f, 0.12f, 0.14f);

        Vector2 center = new Vector2(Size * 0.5f, Size * 0.52f);
        float bodyRx = Size * 0.26f;
        float bodyRy = Size * 0.15f;

        for (int y = 0; y < Size; y++)
        {
            float t = (float)y / Size;
            Color bg = Color.Lerp(bottom, top, t);
            for (int x = 0; x < Size; x++)
            {
                tex.SetPixel(x, y, bg);
            }
        }

        // 鱼身（椭圆）
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                float dx = (x - center.x) / bodyRx;
                float dy = (y - center.y) / bodyRy;
                if (dx * dx + dy * dy <= 1f)
                    tex.SetPixel(x, y, fish);
            }
        }

        // 尾鳍（右侧三角形）
        Vector2 tailA = new Vector2(center.x + bodyRx * 0.9f, center.y);
        Vector2 tailB = new Vector2(center.x + bodyRx * 1.55f, center.y + bodyRy * 1.15f);
        Vector2 tailC = new Vector2(center.x + bodyRx * 1.55f, center.y - bodyRy * 1.15f);
        FillTriangle(tex, tailA, tailB, tailC, fish);

        // 眼睛（左侧深色小圆点）
        Vector2 eyePos = new Vector2(center.x - bodyRx * 0.45f, center.y + bodyRy * 0.18f);
        float eyeR = Size * 0.035f;
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float dx = x - eyePos.x;
                float dy = y - eyePos.y;
                if (dx * dx + dy * dy <= eyeR * eyeR)
                    tex.SetPixel(x, y, eye);
            }

        tex.Apply();
        return tex;
    }

    static void FillTriangle(Texture2D tex, Vector2 a, Vector2 b, Vector2 c, Color col)
    {
        int minX = Mathf.CeilToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)));
        int maxX = Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)));
        int minY = Mathf.CeilToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)));
        int maxY = Mathf.FloorToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y)));
        for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                if (PointInTriangle(new Vector2(x, y), a, b, c))
                    tex.SetPixel(x, y, col);
            }
    }

    static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float s1 = Sign(p, a, b);
        float s2 = Sign(p, b, c);
        float s3 = Sign(p, c, a);
        bool neg = s1 < 0 || s2 < 0 || s3 < 0;
        bool pos = s1 > 0 || s2 > 0 || s3 > 0;
        return !(neg && pos);
    }

    static float Sign(Vector2 p, Vector2 a, Vector2 b)
    {
        return (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
    }
}
