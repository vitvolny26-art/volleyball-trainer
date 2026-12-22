using System.IO;
using UnityEditor;

public static class WebGLBuild
{
    public static void BuildGoIrlTraining()
    {
        const string output = "Builds/WebGL";
        Directory.CreateDirectory(output);
        EditorUserBuildSettings.development = false;
        EditorUserBuildSettings.connectProfiler = false;
        EditorUserBuildSettings.buildWithDeepProfiling = false;
        BuildPipeline.BuildPlayer(
            new[] { "Assets/Scenes/BeachCourt.unity" },
            output,
            BuildTarget.WebGL,
            BuildOptions.None);
    }
}