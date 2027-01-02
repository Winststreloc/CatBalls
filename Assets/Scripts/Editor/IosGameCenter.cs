#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.iOS.Xcode;

namespace SatisfyRings.Editor
{
    /// <summary>Links GameKit and asks Apple's signing for the Game Center capability.</summary>
    public sealed class IosGameCenter : IPostprocessBuildWithReport
    {
        private const string Entitlements = "CatBalls.entitlements";

        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.iOS) return;

            string output = report.summary.outputPath;
            var entitlements = new PlistDocument();
            entitlements.root.SetBoolean("com.apple.developer.game-center", true);
            entitlements.WriteToFile(Path.Combine(output, Entitlements));

            string projectPath = PBXProject.GetPBXProjectPath(output);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "GameKit.framework", false);
            project.AddFile(Entitlements, Entitlements);
            project.SetBuildProperty(project.GetUnityMainTargetGuid(), "CODE_SIGN_ENTITLEMENTS", Entitlements);
            project.WriteToFile(projectPath);
        }
    }
}
#endif
