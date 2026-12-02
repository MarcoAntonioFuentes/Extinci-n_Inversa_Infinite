using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
public static class TrailerCaptureBuilder {
 public static void Build(){Directory.CreateDirectory("Builds/TrailerCapture");var options=new BuildPlayerOptions {scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),locationPathName="Builds/TrailerCapture/ExtincionInversa.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None,extraScriptingDefines=new[]{"TRAILER_CAPTURE"}};
 var report=BuildPipeline.BuildPlayer(options);File.WriteAllText("Builds/build-trailer-result.txt",report.summary.result.ToString());if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Trailer capture build failed");}
}