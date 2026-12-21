using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ReefBuilder
{
	/// <summary>
	/// Player builds. Used from the menu, from `unity command script eval` against an open Editor,
	/// and from `unity build --execute-method ReefBuilder.Builds.BuildIOSBatch` with the Editor closed.
	/// tools/ios-run.sh wraps the whole iPhone loop (Unity build, Xcode build, install, launch).
	/// </summary>
	public static class Builds
	{
		public const string IOSOutput = "Builds/iOS";

		[MenuItem("Tools/Reef Builder/Build iPhone (Development)")]
		public static void BuildIOSMenu()
		{
			Debug.Log(BuildIOS());
		}

		/// <summary>Writes (or updates) the Xcode project at Builds/iOS. Returns a one-line summary.</summary>
		public static string BuildIOS(bool development = true)
		{
			ConfigureIOSSigning();

			var options = new BuildPlayerOptions
			{
				scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
				locationPathName = IOSOutput,
				target = BuildTarget.iOS,
				targetGroup = BuildTargetGroup.iOS,
				options = development ? BuildOptions.Development | BuildOptions.ConnectWithProfiler : BuildOptions.None,
			};
			// Append to an existing Xcode project instead of replacing it, so Xcode's own
			// incremental build only recompiles what changed.
			if (BuildPipeline.BuildCanBeAppended(BuildTarget.iOS, IOSOutput) == CanAppendBuild.Yes)
				options.options |= BuildOptions.AcceptExternalModificationsToPlayer;

			BuildReport report = BuildPipeline.BuildPlayer(options);
			BuildSummary s = report.summary;
			return $"iOS build {s.result}: {s.totalErrors} errors, {s.totalWarnings} warnings, {s.totalTime.TotalSeconds:0}s -> {s.outputPath}";
		}

		/// <summary>Entry point for batch mode; exits non-zero when the build fails.</summary>
		public static void BuildIOSBatch()
		{
			string summary = BuildIOS(development: Environment.GetEnvironmentVariable("REEF_RELEASE") != "1");
			Console.WriteLine(summary);
			EditorApplication.Exit(summary.StartsWith("iOS build Succeeded") ? 0 : 1);
		}

		/// <summary>
		/// Automatic signing. The team is not stored in ProjectSettings: tools/ios-run.sh passes
		/// DEVELOPMENT_TEAM to xcodebuild, so each developer can use their own (a free personal team works).
		/// </summary>
		private static void ConfigureIOSSigning()
		{
			PlayerSettings.iOS.appleEnableAutomaticSigning = true;
		}
	}
}
