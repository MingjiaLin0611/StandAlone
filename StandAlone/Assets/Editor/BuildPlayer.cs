using System;
using System.IO;
using System.Linq;
using Nightfall;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildPlayer
{
    [MenuItem("StandAlone/Build Windows Player")]
    public static void Windows()
    {
        string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/StandAlone-Windows"));
        Directory.CreateDirectory(output);
        var scenes = SceneCatalog.All.Select(scene => scene.AssetPath).ToArray();
        var report = BuildPipeline.BuildPlayer(scenes, Path.Combine(output, "StandAlone.exe"),
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Windows build failed: " + report.summary.result);

        File.Copy("Assets/Art/Character/Saki/模型说明.txt", Path.Combine(output, "Saki模型说明.txt"), true);
        File.Copy("Assets/Art/Port/LICENSE.txt", Path.Combine(output, "Harbor vehicles - MIT.txt"), true);
        File.Copy("Assets/Art/Port/Containers/Credits.txt", Path.Combine(output, "Container model credits.txt"), true);
        Debug.Log("NIGHTFALL_BUILD_READY " + output);
    }
}
