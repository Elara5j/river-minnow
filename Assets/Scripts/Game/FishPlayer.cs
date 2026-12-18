using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using XRUsages = UnityEngine.XR.CommonUsages;

/// <summary>
/// 玩家小鱼：键鼠（Input System）+ 手柄 + XR 摇杆 三套输入统一成游动。
/// 河床 / 水面 / 岸壁是软边界，撞上去会被弹回，不会卡住。
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class FishPlayer : MonoBehaviour
{
    [Header("游动")]
    public float swimSpeed = 3.4f;
    public float boostSpeed = 6.2f;
    public float verticalSpeed = 2.4f;
    public float lookSensitivity = 0.11f;
    public float maxPitch = 62f;

    [Header("引用")]
    public Transform visualRoot;
    public Camera viewCamera;

    public float Yaw { get; private set; }
    public float Pitch { get; private set; }
    public float Stamina { get; private set; } = 1f;
    public bool Boosting { get; private set; }
    public bool ControlEnabled { get; set; } = true;
    public Vector3 Velocity => rb != null ? rb.velocity : Vector3.zero;

    Rigidbody rb;
    float inputForward, inputRight, inputUp;
    bool boostHeld;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.drag = 0.7f;
        rb.angularDrag = 2f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        Yaw = 0f;
        Pitch = -4f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (!ControlEnabled) { inputForward = inputRight = inputUp = 0f; return; }

        ReadLook();
        ReadMove();

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = Cursor.lockState == CursorLockMode.Locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = Cursor.lockState != CursorLockMode.Locked;
        }
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // 体力
        Boosting = boostHeld && Stamina > 0.02f && (inputForward != 0f || inputRight != 0f);
        if (Boosting) Stamina = Mathf.Max(0f, Stamina - Time.deltaTime * 0.45f);
        else Stamina = Mathf.Min(1f, Stamina + Time.deltaTime * 0.22f);

        // 视觉朝向
        if (visualRoot != null)
        {
            Vector3 v = rb.velocity;
            Vector3 look = new Vector3(v.x, v.y * 0.65f, v.z);
            if (look.sqrMagnitude > 0.12f)
            {
                Quaternion target = Quaternion.LookRotation(look.normalized, Vector3.up);
                float k = 1f - Mathf.Exp(-5f * Time.deltaTime);
                visualRoot.rotation = Quaternion.Slerp(visualRoot.rotation, target, k);
            }
        }
    }

    void ReadLook()
    {
        // XR：视角由头显决定，玩家朝向跟随相机
        if (XRSettings.isDeviceActive && viewCamera != null)
        {
            Yaw = viewCamera.transform.eulerAngles.y;
            return;
        }

        Vector2 delta = Vector2.zero;
        if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
            delta += Mouse.current.delta.ReadValue();
        if (Gamepad.current != null)
            delta += Gamepad.current.rightStick.ReadValue() * 8f;

        if (delta.sqrMagnitude > 0.0001f)
        {
            Yaw += delta.x * lookSensitivity;
            Pitch -= delta.y * lookSensitivity;
            Pitch = Mathf.Clamp(Pitch, -maxPitch, maxPitch);
        }
    }

    void ReadMove()
    {
        inputForward = 0f; inputRight = 0f; inputUp = 0f; boostHeld = false;

        if (Keyboard.current != null)
        {
            var kb = Keyboard.current;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) inputForward += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) inputForward -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) inputRight += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) inputRight -= 1f;
            if (kb.spaceKey.isPressed) inputUp += 1f;
            if (kb.cKey.isPressed || kb.leftCtrlKey.isPressed) inputUp -= 1f;
            boostHeld = kb.leftShiftKey.isPressed;
        }

        if (Gamepad.current != null)
        {
            var gp = Gamepad.current;
            Vector2 ls = gp.leftStick.ReadValue();
            inputForward += ls.y;
            inputRight += ls.x;
            if (gp.buttonSouth.isPressed) inputUp += 1f;
            if (gp.buttonEast.isPressed) inputUp -= 1f;
            if (gp.rightTrigger.isPressed) boostHeld = true;
            if (XRSettings.isDeviceActive)
            {
                Yaw += gp.rightStick.ReadValue().x * 1.6f;
                Pitch = Mathf.Clamp(Pitch - gp.rightStick.ReadValue().y * 1.0f, -maxPitch, maxPitch);
            }
        }

        ReadXRMove();
    }

    void ReadXRMove()
    {
        if (!XRSettings.isDeviceActive) return;

        var devices = new System.Collections.Generic.List<UnityEngine.XR.InputDevice>();
        InputDevices.GetDevices(devices);
        for (int i = 0; i < devices.Count; i++)
        {
            UnityEngine.XR.InputDevice d = devices[i];
            bool left = (d.characteristics & UnityEngine.XR.InputDeviceCharacteristics.Left) != 0;

            // 左手柄摇杆：游动；视角由头显转向决定
            if (d.TryGetFeatureValue(XRUsages.primary2DAxis, out Vector2 stick) && left)
            {
                inputForward += stick.y;
                inputRight += stick.x;
            }
            // 扳机加速；A/primaryButton 上浮，B/secondaryButton 下潜
            if (d.TryGetFeatureValue(XRUsages.triggerButton, out bool trig) && trig) boostHeld = true;
            if (d.TryGetFeatureValue(XRUsages.primaryButton, out bool a) && a) inputUp += 1f;
            if (d.TryGetFeatureValue(XRUsages.secondaryButton, out bool b) && b) inputUp -= 1f;
        }
    }

    void FixedUpdate()
    {
        if (!ControlEnabled)
        {
            rb.velocity = Vector3.Lerp(rb.velocity, Vector3.zero, Time.fixedDeltaTime * 3f);
            return;
        }

        Vector3 fwd, right;
        if (XRSettings.isDeviceActive && viewCamera != null)
        {
            fwd = viewCamera.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();
            right = Vector3.Cross(Vector3.up, fwd);
        }
        else
        {
            fwd = Quaternion.Euler(Pitch, Yaw, 0f) * Vector3.forward;
            right = Quaternion.Euler(0f, Yaw, 0f) * Vector3.right;
        }

        float speed = Boosting ? boostSpeed : swimSpeed;
        Vector3 desired = fwd * inputForward + right * inputRight;
        if (desired.sqrMagnitude > 1f) desired.Normalize();
        desired *= speed;
        desired += Vector3.up * inputUp * verticalSpeed;
        desired += RiverProfile.Current(transform.position) * 0.55f;

        float k = 1f - Mathf.Exp(-7f * Time.fixedDeltaTime);
        rb.velocity = Vector3.Lerp(rb.velocity, desired, k);

        // 软边界
        Vector3 p = transform.position;
        float limitX = RiverProfile.HalfWidth(p.z) - 0.7f;
        if (Mathf.Abs(p.x) > limitX)
        {
            p.x = Mathf.Sign(p.x) * limitX;
            rb.velocity = new Vector3(-Mathf.Sign(p.x) * Mathf.Abs(rb.velocity.x) * 0.35f, rb.velocity.y, rb.velocity.z);
        }

        float bedY = RiverProfile.Height(p.x, p.z);
        if (p.y < bedY + 0.55f)
        {
            p.y = bedY + 0.55f;
            rb.velocity = new Vector3(rb.velocity.x, Mathf.Max(0.3f, rb.velocity.y), rb.velocity.z);
        }
        if (p.y > RiverProfile.WaterY - 0.35f)
        {
            p.y = RiverProfile.WaterY - 0.35f;
            rb.velocity = new Vector3(rb.velocity.x, Mathf.Min(0f, rb.velocity.y), rb.velocity.z);
        }

        p.z = Mathf.Clamp(p.z, RiverProfile.StartZ + 4f, RiverProfile.EndZ - 4f);
        transform.position = p;
    }

    /// <summary>传送到指定位置并重置速度（章节切换、重新开始用）。</summary>
    public void Teleport(Vector3 pos)
    {
        rb.velocity = Vector3.zero;
        transform.position = pos;
        Yaw = 0f;
        Pitch = -4f;
    }
}
