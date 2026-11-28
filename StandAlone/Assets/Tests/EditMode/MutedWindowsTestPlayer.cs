using System;
using UnityEditor;
using UnityEditor.TestTools;
using UnityEngine.TestTools;

[assembly: TestPlayerBuildModifier(typeof(MutedWindowsTestPlayer))]
[assembly: PostBuildCleanup(typeof(MutedWindowsTestPlayer))]

// Split build and launch so the PowerShell runner can give the player its own -nosound.
public sealed class MutedWindowsTestPlayer : ITestPlayerBuildModifier, IPostBuildCleanup
{
    static string bootstrapScene;

    public BuildPlayerOptions ModifyOptions(BuildPlayerOptions options)
    {
        if (options.target == BuildTarget.StandaloneWindows64 &&
            Array.IndexOf(Environment.GetCommandLineArgs(), "-nightfallBuildTestPlayer") >= 0)
        {
            options.options &= ~(BuildOptions.AutoRunPlayer | BuildOptions.ConnectToHost);
            bootstrapScene = options.scenes[0];
        }
        return options;
    }

    public void Cleanup()
    {
        if (bootstrapScene == null) return;
        EditorApplication.delayCall += () =>
        {
            // The split build exits before the Test Framework removes its generated scene.
            if (bootstrapScene.StartsWith("Assets/InitTestScene", StringComparison.Ordinal) &&
                Guid.TryParse(System.IO.Path.GetFileNameWithoutExtension(bootstrapScene).Substring("InitTestScene".Length), out _))
                AssetDatabase.DeleteAsset(bootstrapScene);
            EditorApplication.Exit(0);
        };
    }
}
