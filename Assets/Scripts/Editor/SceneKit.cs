using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 编辑器资产工具：把程序化生成的网格、材质、贴图落成真正的 .asset / .png 资源，
/// 这样场景保存后是"真实资源引用"，打包不会丢，美术也能在 Inspector 里改。
/// </summary>
public static class SceneKit
{
    public const string GenDir = "Assets/Generated";

    public static void EnsureFolder(string path)
    {
        if (string.IsNullOrEmpty(path)) return;
        string[] parts = path.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }

    public static void PrepareFolders()
    {
        EnsureFolder(GenDir);
        EnsureFolder(GenDir + "/Meshes");
        EnsureFolder(GenDir + "/Materials");
        EnsureFolder(GenDir + "/Textures");
        EnsureFolder("Assets/Scenes");
        EnsureFolder("Assets/Resources");
        EnsureFolder("Assets/Fonts");
    }

    public static Mesh SaveMesh(string key, Mesh mesh)
    {
        string path = GenDir + "/Meshes/" + key + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return AssetDatabase.LoadAssetAtPath<Mesh>(path);
    }

    public static Material SaveMaterial(string key, Material mat)
    {
        string path = GenDir + "/Materials/" + key + ".mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mat, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    public static Texture2D SaveTexture(string key, Texture2D tex, TextureWrapMode wrap)
    {
        string path = GenDir + "/Textures/" + key + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            imp.wrapMode = wrap;
            imp.mipmapEnabled = true;
            imp.alphaIsTransparency = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = 1024;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    public static Shader FindShader(string name)
    {
        Shader s = Shader.Find(name);
        if (s == null) Debug.LogError("[Fish] 找不到着色器：" + name);
        return s;
    }

    public static Material NewMat(string key, Shader shader)
    {
        var m = new Material(shader);
        m.name = key;
        return m;
    }
}
