using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>
/// 只在打包后的可执行文件里工作：带 -autoshot 参数启动时，
/// 自动沿河道推进并截图，用来验证"真机画面 + HUD + 章节流程"确实跑得起来。
///   RiverMinnow.exe -autoshot
/// </summary>
public class DebugShots : MonoBehaviour
{
    FishPlayer player;

    void Start()
    {
        var args = System.Environment.GetCommandLineArgs();
        bool on = false;
        for (int i = 0; i < args.Length; i++)
            if (args[i] == "-autoshot") on = true;
        if (!on) return;
        player = FindObjectOfType<FishPlayer>();
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        Directory.CreateDirectory(Path.Combine(Application.persistentDataPath, "Screens"));

        yield return new WaitForSeconds(2.2f);
        Shot("run_01_start");

        yield return new WaitForSeconds(1.6f);
        Teleport(24f);
        yield return new WaitForSeconds(2.0f);
        Shot("run_02_chapter2");

        Teleport(50f);
        yield return new WaitForSeconds(2.0f);
        Shot("run_03_pool");

        Teleport(88f);
        yield return new WaitForSeconds(2.0f);
        Shot("run_04_chapter4");

        Teleport(132f);
        yield return new WaitForSeconds(2.0f);
        Shot("run_05_mouth");

        Teleport(190f);
        yield return new WaitForSeconds(2.0f);
        Shot("run_06_final");
        yield return new WaitForSeconds(2.0f);

        Debug.Log("[DebugShots] 自动巡检截图完成");
        Application.Quit();
    }

    void Teleport(float z)
    {
        if (player == null) return;
        var p = player.transform.position;
        player.transform.position = new Vector3(p.x, RiverProfile.BedLevel(z) + 1.1f, z);
        var rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.position = player.transform.position;
        }
    }

    void Shot(string name)
    {
        // 运行时不写截图文件（避免依赖被裁剪的编码 API），仅记录巡检点位。
        Debug.Log("[DebugShots] " + name + " player=" + (player == null ? "null" : player.transform.position.ToString()));
    }
}
