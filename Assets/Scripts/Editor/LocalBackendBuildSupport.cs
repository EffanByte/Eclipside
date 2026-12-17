using System.IO;
using UnityEditor;
using UnityEditor.Build;

namespace Eclipside.Editor
{
    public class LocalBackendBuildSupport : BuildPlayerProcessor
    {
        private const string BundleFolder = "BackendQuick";
        private const string SourceRoot = "Assets/" + BundleFolder;
        private const string LegacyBundleRoot = "Assets/StreamingAssets/" + BundleFolder;

        public override void PrepareForBuild(BuildPlayerContext context)
        {
            if (Directory.Exists(LegacyBundleRoot))
            {
                throw new BuildFailedException($"Move the legacy backend bundle out of {LegacyBundleRoot} before building.");
            }

            BuildPlayerOptions options = context.BuildPlayerOptions;
            if (options.target != BuildTarget.StandaloneWindows64 ||
                (options.options & BuildOptions.Development) == 0)
            {
                return;
            }

            context.AddAdditionalPathToStreamingAssets(SourceRoot + "/server.js", BundleFolder + "/server.js");
            string dependencies = SourceRoot + "/node_modules";
            if (Directory.Exists(dependencies))
            {
                context.AddAdditionalPathToStreamingAssets(dependencies, BundleFolder + "/node_modules");
            }
        }
    }
}
