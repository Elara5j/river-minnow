using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 无头构建入口：一条命令完成 资产生成 → 场景搭建 → 预览截图。
/// 用法：Unity.exe -batchmode -quit -projectPath E:\fish -executeMethod AutoBuild.GenerateAndSave
/// </summary>
public static class AutoBuild
{
    public static void GenerateAndSave()
    {
        WorldBuilder.BuildWorld();
        SceneProof.Capture();
        SceneProof.Dump();
        AssetDatabase.SaveAssets();
        Debug.Log("[AutoBuild] 世界生成 + 预览截图完成");
    }

    /// <summary>只截预览（场景已存在时用）。</summary>
    public static void CaptureOnly()
    {
        SceneProof.Capture();
    }

    /// <summary>打包 Android（PICO）Release APK。Unity 2022 旧版需手动上传 Release APK。</summary>
    public static void BuildAndroid()
    {
        InitXRSettings();
        WorldBuilder.BuildWorld();

        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.student.riverminnow");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.runInBackground = true;
        ApplyAndroidSigning();

        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        Directory.CreateDirectory("Build/Android");

        var opts = new[] { WorldBuilder.ScenePath };
        BuildReport report = null;
        for (int attempt = 1; attempt <= 2; attempt++)
        {
            try
            {
                report = BuildPipeline.BuildPlayer(opts, "Build/Android/RiverMinnow.apk",
                    BuildTarget.Android, BuildOptions.None);
                if (report.summary.result == BuildResult.Succeeded) break;
                Debug.LogWarning("[AutoBuild] Android 第 " + attempt + " 次构建结果：" + report.summary.result);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[AutoBuild] Android 第 " + attempt + " 次构建抛错：" + e.Message);
            }
        }

        Debug.Log("[AutoBuild] Android 构建：" + (report == null ? "null" : report.summary.result.ToString())
                  + " 大小 " + (report == null ? 0 : report.summary.totalSize));
    }

    /// <summary>
    /// 从工程外配置文件读取 Release 签名信息。配置文件不在工程目录内，不随源码入库；
    /// 找不到配置时回退调试签名，保证本地测试可安装。
    /// </summary>
    static void ApplyAndroidSigning()
    {
        var cfg = Path.Combine("E:/fish-Secrets", "sign-config.properties");
        if (!File.Exists(cfg))
        {
            PlayerSettings.Android.useCustomKeystore = false;
            Debug.LogWarning("[AutoBuild] 未找到签名配置，使用调试签名打包。");
            return;
        }

        var map = File.ReadAllLines(cfg)
            .Select(l => l.Split('='))
            .Where(p => p.Length == 2)
            .ToDictionary(p => p[0].Trim(), p => p[1].Trim());

        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = map["keystore"];
        PlayerSettings.Android.keystorePass = map["storepass"];
        PlayerSettings.Android.keyaliasName = map["alias"];
        PlayerSettings.Android.keyaliasPass = map["keypass"];
        Debug.Log("[AutoBuild] 已启用 Release 自定义签名：" + map["keystore"]);
    }

    /// <summary>打包 Windows 可执行文件（编辑器里也可用菜单 Fish/③）。</summary>
    public static void BuildWindows()
    {
        InitXRSettings();
        WorldBuilder.BuildWorld();
        Directory.CreateDirectory("Build/Windows");

        var opts = new[] { WorldBuilder.ScenePath };
        UnityEditor.Build.Reporting.BuildReport report = null;

        // OpenXR 包首次在本会话里会报 "OpenXR Settings ... not yet loaded"，
        // 同一个 Editor 会话里再构建一次即可通过，所以这里带一次自动重试。
        for (int attempt = 1; attempt <= 2; attempt++)
        {
            try
            {
                report = BuildPipeline.BuildPlayer(opts, "Build/Windows/RiverMinnow.exe",
                    BuildTarget.StandaloneWindows64, BuildOptions.None);
                if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded) break;
                Debug.LogWarning("[AutoBuild] 第 " + attempt + " 次构建结果：" + report.summary.result);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[AutoBuild] 第 " + attempt + " 次构建抛错：" + e.Message);
            }
        }

        Debug.Log("[AutoBuild] Windows 构建：" + (report == null ? "null" : report.summary.result.ToString())
                  + " 大小 " + (report == null ? 0 : report.summary.totalSize));
    }

    /// <summary>
    /// 在非构建上下文初始化 OpenXR Package Settings（生成 Assets/XR/Settings 下的设置资产并注册到 EditorBuildSettings）。
    /// 解决 batchmode 首次打包报 "OpenXR Settings found in project but not yet loaded"。
    /// </summary>
    public static void InitXRSettings()
    {
        var asm = System.AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(a => a.GetName().Name == "Unity.XR.OpenXR.Editor");
        if (asm == null) { Debug.LogWarning("[InitXR] OpenXR Editor 程序集未找到"); return; }

        var t = asm.GetType("UnityEditor.XR.OpenXR.OpenXRPackageSettings");
        if (t == null) { Debug.LogWarning("[InitXR] OpenXRPackageSettings 类型未找到"); return; }

        var getOrCreate = t.GetMethod("GetOrCreateInstance", BindingFlags.Static | BindingFlags.Public);
        if (getOrCreate != null) getOrCreate.Invoke(null, null);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[InitXR] OpenXR Package Settings 已初始化");
    }
}
