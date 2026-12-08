#if UNITY_EDITOR && UNITY_ANDROID
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;
using UnityEditor.Build;

namespace CarJamEditor
{
    /// <summary>Adds haptics permission to Unity's generated library manifest without replacing its activity.</summary>
    public sealed class CarJamHapticsBuildSetup : IPostGenerateGradleAndroidProject
    {
        private const string VibratePermission = "android.permission.VIBRATE";
        private static readonly XNamespace AndroidNamespace = "http://schemas.android.com/apk/res/android";

        public int callbackOrder => 1000;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifestPath))
                throw new BuildFailedException("CarJam haptics: generated Android library manifest was not found: " + manifestPath);

            var document = XDocument.Load(manifestPath, LoadOptions.PreserveWhitespace);
            var manifest = document.Root;
            if (manifest == null || manifest.Name.LocalName != "manifest")
                throw new BuildFailedException("CarJam haptics: invalid generated Android manifest: " + manifestPath);

            if (manifest.Elements("uses-permission").Any(permission =>
                (string)permission.Attribute(AndroidNamespace + "name") == VibratePermission))
                return;

            manifest.AddFirst(new XElement("uses-permission",
                new XAttribute(AndroidNamespace + "name", VibratePermission)));
            document.Save(manifestPath, SaveOptions.DisableFormatting);
        }
    }
}
#endif
