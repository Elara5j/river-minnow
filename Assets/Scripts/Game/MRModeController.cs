using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 沉浸 / MR 透显双模式控制器（低侵入，不改动键鼠、手柄输入路径）。
///
/// · Immersive（默认）：完整封闭水底体验——天空穹顶、河床、水面、水下雾与水下后期全部保留。
/// · MixedReality：混合现实叠加模式——关闭水下后期与雾，隐藏封闭水底背景物体，相机背景透明，
///   让头显透视画面透出；虚拟的鱼、水草、光屑、NPC 叠加在真实环境之上。
///
/// 透显能力依赖 PICO OpenXR Plugin（提供 PassthroughFeature）。本脚本通过反射调用其静态接口，
/// 未安装 SDK 的编辑器 / 普通 PC 构建会静默降级，不会编译报错；真机开启透视仍需按 README 步骤
/// 安装 SDK、勾选 OpenXR Passthrough 并用支持彩色透视的 PICO 设备验证。
///
/// PC 预览：运行时按 M 在两种模式间切换（仅切换相机与背景显隐，不调用真实头显透视）。
/// </summary>
public class MRModeController : MonoBehaviour
{
    public enum Mode { Immersive, MixedReality }

    [Header("启动模式")]
    public Mode startMode = Mode.Immersive;

    [Header("PC 预览切换键（不影响真机）")]
    public Key toggleKey = Key.M;

    [Header("引用")]
    public Camera cam;
    public UnderwaterPostFX postFX;
    [Tooltip("MR 模式下需要隐藏的封闭水底背景物体：天空穹顶 / 河床 / 水面。")]
    public GameObject[] backgroundObjects;

    [Header("沉浸模式背景色（默认水底深蓝）")]
    public Color immersiveBackground = new Color(0.03f, 0.12f, 0.16f, 1f);

    public Mode CurrentMode { get; private set; }
    /// <summary>模式切换回调：true 为 MR 透显，false 为沉浸水底。</summary>
    public System.Action<bool> OnModeChanged;

    bool fogEnabled;
    bool immersivePostFXEnabled;

    static MethodInfo enableSeeThroughMethod;
    static bool methodResolved;

    void Awake()
    {
        if (cam == null) cam = GetComponent<Camera>();
        fogEnabled = RenderSettings.fog;
        immersivePostFXEnabled = postFX != null && postFX.enabled;
        ApplyMode(startMode);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame)
        {
            SetMode(CurrentMode == Mode.Immersive ? Mode.MixedReality : Mode.Immersive);
        }
    }

    /// <summary>切换到指定模式并应用相机 / 背景 / 透显设置。</summary>
    public void SetMode(Mode mode)
    {
        if (CurrentMode == mode) return;
        ApplyMode(mode);
        OnModeChanged?.Invoke(CurrentMode == Mode.MixedReality);
    }

    void ApplyMode(Mode mode)
    {
        CurrentMode = mode;
        bool mr = mode == Mode.MixedReality;

        // 透显前提：关闭所有水下后期，否则透视无法生效
        if (postFX != null) postFX.enabled = mr ? false : immersivePostFXEnabled;

        // MR 下关闭水下雾，避免雾层遮蔽真实环境
        RenderSettings.fog = mr ? false : fogEnabled;

        // 隐藏封闭水底背景；保留水草、鱼群、光屑、NPC 等可叠加虚拟物体
        if (backgroundObjects != null)
        {
            for (int i = 0; i < backgroundObjects.Length; i++)
            {
                if (backgroundObjects[i] != null) backgroundObjects[i].SetActive(!mr);
            }
        }

        if (cam != null)
        {
            if (mr)
            {
                // 纯黑背景、Alpha=0，把真实环境从透明通道透出
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                cam.allowHDR = false;
            }
            else
            {
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.backgroundColor = immersiveBackground;
                cam.allowHDR = true;
            }
        }

        SetPassthrough(mr);
    }

    /// <summary>调用 PICO 透显接口；SDK 未安装或调用失败时静默降级。</summary>
    static void SetPassthrough(bool enable)
    {
        if (!methodResolved) ResolvePassthrough();
        if (enableSeeThroughMethod == null) return;
        try { enableSeeThroughMethod.Invoke(null, new object[] { enable }); }
        catch (System.Exception e) { Debug.LogWarning("[MR] 透显调用失败：" + e.Message); }
    }

    static void ResolvePassthrough()
    {
        methodResolved = true;
        foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            System.Type t = null;
            try { t = asm.GetType("PassthroughFeature"); } catch { /* 忽略反射加载异常 */ }
            if (t == null)
            {
                try
                {
                    foreach (var x in asm.GetTypes())
                    {
                        if (x.Name == "PassthroughFeature") { t = x; break; }
                    }
                }
                catch { /* 忽略反射加载异常 */ }
            }
            if (t == null) continue;

            var m = t.GetMethod("EnableSeeThroughManual",
                BindingFlags.Public | BindingFlags.Static);
            if (m != null) { enableSeeThroughMethod = m; return; }
        }
    }

    // 应用从后台恢复时，MR 模式需要重新开启透视
    void OnApplicationPause(bool pause)
    {
        if (!pause && CurrentMode == Mode.MixedReality) SetPassthrough(true);
    }
}
