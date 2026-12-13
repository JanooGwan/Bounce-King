// Copied into the isolated Android project's Assets/Editor by Export-Android.ps1.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class ExportAndroid
{
    public static void Run()
    {
        // Signing is a separate step in the exported Gradle project.
        PlayerSettings.Android.useCustomKeystore=false;
        PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
        EditorUserBuildSettings.exportAsGoogleAndroidProject=true;
        EditorUserBuildSettings.buildAppBundle=false;
        var result=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/SkyCampaign.unity"},
            Path.GetFullPath("../Gradle"), BuildTarget.Android,
            BuildOptions.AcceptExternalModificationsToPlayer);
        if(result.summary.result!=BuildResult.Succeeded)
            throw new Exception("Android export failed: "+result.summary.result);
    }
}
