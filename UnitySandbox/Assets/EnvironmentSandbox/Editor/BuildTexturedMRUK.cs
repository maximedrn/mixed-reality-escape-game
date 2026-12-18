using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildTexturedMRUK
{
    private const string ScenePath = "Assets/Scenes/TexturedMRUK.unity";
    private const string Output = "Builds/TexturedMRUK.apk";
    private const string LocalSigningScript = "UserSettings/AdaptiveMRUKSigning/Sign-APK.ps1";

    [MenuItem("Sandbox/Build Textured MRUK")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Directory.CreateDirectory("Builds");
        bool useLocalSigning = Application.platform == RuntimePlatform.WindowsEditor &&
            !PlayerSettings.Android.useCustomKeystore && File.Exists(LocalSigningScript);
        string buildPath = useLocalSigning ? "Builds/TexturedMRUK-Unsigned.apk" : Output;
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = buildPath,
            target = BuildTarget.Android,
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException($"Textured MRUK build: {report.summary.result}.");

        if (useLocalSigning)
            SignWithSandboxKey(buildPath);
    }

    private static void SignWithSandboxKey(string input)
    {
        using Process signer = Process.Start(new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File \"{Path.GetFullPath(LocalSigningScript)}\" -InputApk \"{input}\" -OutputApk \"{Output}\"",
            UseShellExecute = false,
            CreateNoWindow = true,
        });
        if (signer == null)
            throw new BuildFailedException("The Sandbox signing script could not start.");
        signer.WaitForExit();
        if (signer.ExitCode != 0)
            throw new BuildFailedException($"The Sandbox signing script returned {signer.ExitCode}.");
    }
}
