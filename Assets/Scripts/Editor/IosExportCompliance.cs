#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.iOS.Xcode;

namespace SatisfyRings.Editor
{
    /// <summary>
    /// Tells App Store Connect that the game uses no non-exempt encryption, so it stops asking for every build.
    /// Review this answer before adding a package or code that encrypts data itself.
    /// </summary>
    public sealed class IosExportCompliance : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.iOS) return;

            string path = Path.Combine(report.summary.outputPath, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(path);
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.WriteToFile(path);
        }
    }
}
#endif
