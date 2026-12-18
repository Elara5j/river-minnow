using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 无头构建兜底入口：batchmode 下 -executeMethod 若被脚本重编译 / 域重载打断，
/// 本类在域重载完成、程序集加载后通过 delayCall 兜底执行构建；异常写入 Logs/bootstrap_error.txt。
/// 命令行追加 -generate 只生成世界场景，否则完整打包 Windows。
/// </summary>
[InitializeOnLoad]
public static class BootstrapBuild
{
    static BootstrapBuild()
    {
        if (!Application.isBatchMode) return;

        EditorApplication.delayCall += () =>
        {
            try
            {
                bool generateOnly = false;
                var args = System.Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] == "-generate") generateOnly = true;
                }

                if (generateOnly)
                    AutoBuild.GenerateAndSave();
                else
                    AutoBuild.BuildWindows();

                EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                File.WriteAllText("E:\\fish\\Logs\\bootstrap_error.txt",
                    "[" + System.DateTime.Now.ToString("HH:mm:ss") + "] " + e);
                EditorApplication.Exit(1);
            }
        };
    }
}
