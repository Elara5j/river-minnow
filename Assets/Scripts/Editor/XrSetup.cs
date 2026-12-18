using UnityEditor;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

/// <summary>
/// PICO / OpenXR 真机打包配置（一键落盘）：
/// 1. 为 Standalone 与 Android 两个平台注册 OpenXRLoader；
/// 2. 对齐 Android PlayerSettings（IL2CPP、ARM64、minSdk 26、包名、后台运行）。
/// 注意：本脚本只配置 XR 平台，PC 键鼠/手柄输入路径完全不受影响。
/// 菜单：Fish → ⑦ 配置 PICO / OpenXR。
/// </summary>
public static class XrSetup
{
    [MenuItem("Fish/⑦ 配置 PICO / OpenXR", false, 7)]
    public static void ConfigurePico()
    {
        var container = GetOrCreateContainer();

        RegisterLoader(container, BuildTargetGroup.Standalone);
        RegisterLoader(container, BuildTargetGroup.Android);

        // Android 玩家设置对齐（不改动 Standalone/PC 任何设置）
        PlayerSettings.applicationIdentifier = "com.student.riverminnow";
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.runInBackground = true;

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[XrSetup] OpenXR loader 已为 Standalone/Android 注册，Android 玩家设置已对齐");
    }

    static XRGeneralSettingsPerBuildTarget GetOrCreateContainer()
    {
        if (EditorBuildSettings.TryGetConfigObject<XRGeneralSettingsPerBuildTarget>(
                XRGeneralSettings.k_SettingsKey, out var container) && container != null)
            return container;

        container = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
        AssetDatabase.CreateAsset(container, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
        EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, container, true);
        return container;
    }

    static void RegisterLoader(XRGeneralSettingsPerBuildTarget container, BuildTargetGroup group)
    {
        var settings = container.SettingsForBuildTarget(group);
        if (settings == null)
        {
            container.CreateDefaultSettingsForBuildTarget(group);
            settings = container.SettingsForBuildTarget(group);
        }

        var manager = container.ManagerSettingsForBuildTarget(group);
        if (manager == null)
        {
            container.CreateDefaultManagerSettingsForBuildTarget(group);
            manager = container.ManagerSettingsForBuildTarget(group);
        }

        // 每个平台各自持有独立 loader 实例，避免跨平台复用同一实例导致注册失败
        OpenXRLoader loader = null;
        foreach (var existing in manager.activeLoaders)
        {
            if (existing is OpenXRLoader o) { loader = o; break; }
        }
        if (loader == null)
        {
            loader = ScriptableObject.CreateInstance<OpenXRLoader>();
            AssetDatabase.AddObjectToAsset(loader, manager);
            manager.TryAddLoader(loader);
        }

        settings.InitManagerOnStart = true;
    }
}
