using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

/// <summary>
/// 跟随相机（PC）：第三人称后上方环绕跟随（遇河床/岩石自动拉近），可按 V 切换第一人称。
/// 两种视角明确区分：
/// · 第三人称：相机在鱼身后上方，能看到自己鱼身摆尾，FOV 较窄（62）。
/// · 第一人称：视点贴到鱼头前方的鱼眼位置，隐藏鱼身模型，FOV 更宽（68），沉浸感更强。
/// XR 模式下不做轨道运动，相机挂到玩家身上交给头显追踪。
/// </summary>
public class CameraRig : MonoBehaviour
{
    public FishPlayer player;
    public Camera cam;

    [Header("第三人称")]
    public float distance = 3.6f;
    public float minDistance = 1.0f;
    public float height = 0.6f;
    public float pivotForward = 0.6f;
    public float smooth = 9f;
    public float fovThirdPerson = 62f;

    [Header("第一人称")]
    public float eyeHeight = 0.18f;
    public float eyeForward = 0.16f;
    public float smoothFirstPerson = 14f;
    public float fovFirstPerson = 68f;

    public LayerMask collisionMask = ~0;

    [Header("视角切换")]
    public bool firstPerson = false;
    public Key toggleKey = Key.V;

    /// <summary>视角切换回调：true 为第一人称，false 为第三人称，供 HUD 刷新标识。</summary>
    public System.Action<bool> OnPerspectiveChanged;

    void Awake()
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (XRSettings.isDeviceActive && player != null)
        {
            transform.SetParent(player.transform, false);
            transform.localPosition = new Vector3(0f, 0.08f, 0.02f);
        }
    }

    void LateUpdate()
    {
        if (player == null) return;
        if (XRSettings.isDeviceActive) return;

        // 第一 / 第三人称切换
        var kb = Keyboard.current;
        if (kb != null && kb[toggleKey].wasPressedThisFrame)
        {
            firstPerson = !firstPerson;
            SetPlayerVisible(!firstPerson);
            OnPerspectiveChanged?.Invoke(firstPerson);
        }

        Quaternion yaw = Quaternion.Euler(0f, player.Yaw, 0f);

        if (firstPerson)
        {
            UpdateFirstPerson(yaw);
        }
        else
        {
            UpdateThirdPerson(yaw);
        }

        if (cam != null)
        {
            float baseFov = firstPerson ? fovFirstPerson : fovThirdPerson;
            float boostFov = firstPerson ? 10f : 8f;
            float targetFov = baseFov + (player.Boosting ? boostFov : 0f);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, Time.deltaTime * 3f);
        }
    }

    /// <summary>第一人称：视点贴鱼头前方鱼眼处，跟随玩家朝向，隐藏鱼身模型。</summary>
    void UpdateFirstPerson(Quaternion yaw)
    {
        Vector3 fwd = yaw * Vector3.forward;
        Vector3 desired = player.transform.position + Vector3.up * eyeHeight + fwd * eyeForward;
        Quaternion desiredRot = yaw * Quaternion.Euler(player.Pitch, 0f, 0f);

        float k = 1f - Mathf.Exp(-smoothFirstPerson * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desired, k);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, k);
    }

    /// <summary>第三人称：后上方环绕跟随，碰撞时自动拉近，显示鱼身模型。</summary>
    void UpdateThirdPerson(Quaternion yaw)
    {
        Vector3 pivot = player.transform.position + Vector3.up * height + yaw * Vector3.forward * pivotForward;

        Quaternion rot = Quaternion.Euler(player.Pitch, player.Yaw, 0f);
        Vector3 back = rot * Vector3.back;
        float dist = distance;

        if (!Physics.SphereCast(pivot, 0.28f, back, out RaycastHit hit, distance, collisionMask, QueryTriggerInteraction.Ignore))
        {
            dist = distance;
        }
        else
        {
            dist = Mathf.Max(minDistance, hit.distance - 0.08f);
        }

        Vector3 desired = pivot + back * dist;
        float bedY = RiverProfile.Height(desired.x, desired.z);
        if (desired.y < bedY + 0.35f) desired.y = bedY + 0.35f;
        if (desired.y > RiverProfile.WaterY - 0.12f) desired.y = RiverProfile.WaterY - 0.12f;

        float k = 1f - Mathf.Exp(-smooth * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desired, k);
        transform.rotation = Quaternion.Slerp(transform.rotation, rot, k);
    }

    /// <summary>第一人称时隐藏玩家鱼模型，避免挡住镜头；第三人称恢复显示。</summary>
    void SetPlayerVisible(bool visible)
    {
        if (player == null || player.visualRoot == null) return;
        foreach (var r in player.visualRoot.GetComponentsInChildren<Renderer>(true))
            r.enabled = visible;
    }
}
