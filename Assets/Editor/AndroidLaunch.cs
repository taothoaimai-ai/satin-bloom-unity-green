// [INPUT]: Android 移动画册索引、Unity 导出的 launcher 清单与商店图标。
// [OUTPUT]: Android 画册尺寸检查、自适应图标与离线发行清单。
// [POS]: Gradle 导出回调，保留 Unity GameActivity。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

public sealed class AndroidLaunch : IPreprocessBuildWithReport, IPostGenerateGradleAndroidProject {
    const string Android = "http://schemas.android.com/apk/res/android";
    const string Tools = "http://schemas.android.com/tools";
    public int callbackOrder => 100;

    public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report) {
        if (report.summary.platform != BuildTarget.Android) return;
        var album = JsonUtility.FromJson<SatinBloom.Portfolio>(Resources.Load<TextAsset>("Portraits").text);
        foreach (var image in album.items) {
            if (image.width != 864 || image.height != 1296)
                throw new BuildFailedException("Missing Android portrait preparation: " + image.id);
        }
    }

    public void OnPostGenerateGradleAndroidProject(string path) {
        var main = Path.GetFullPath(Path.Combine(path, "..", "launcher", "src", "main"));
        var manifest = Path.Combine(main, "AndroidManifest.xml");
        var doc = new XmlDocument();
        doc.Load(manifest);
        var app = (XmlElement)doc.SelectSingleNode("/manifest/application");
        if (app == null) throw new BuildFailedException("Missing launcher application.");

        if (!EditorUserBuildSettings.development) {
            // Unity detects UnityWebRequestTexture even for bundled jar:file portraits.
            var root = doc.DocumentElement;
            root.SetAttribute("xmlns:tools", Tools);
            foreach (XmlElement perm in doc.SelectNodes("/manifest/uses-permission"))
                if (perm.GetAttribute("name", Android) == "android.permission.INTERNET")
                    root.RemoveChild(perm);
            var remove = doc.CreateElement("uses-permission");
            remove.SetAttribute("name", Android, "android.permission.INTERNET");
            remove.SetAttribute("node", Tools, "remove");
            root.InsertBefore(remove, app);
            doc.Save(manifest);
        }

        var res = Path.Combine(main, "res");
        var drawable = Directory.CreateDirectory(Path.Combine(res, "drawable-nodpi"));
        File.Copy(Path.Combine(Application.dataPath, "..", "Store", "icon.png"),
                  Path.Combine(drawable.FullName, "satin_tiles.png"), true);
        const string icon = @"<adaptive-icon xmlns:android=""http://schemas.android.com/apk/res/android"">
    <background android:drawable=""@color/satin_teal""/>
    <foreground><inset android:drawable=""@drawable/satin_tiles"" android:inset=""15%""/></foreground>
</adaptive-icon>";
        var values = Directory.CreateDirectory(Path.Combine(res, "values"));
        File.WriteAllText(Path.Combine(values.FullName, "satin_icon.xml"),
            "<resources><color name=\"satin_teal\">#00585B</color></resources>");
        foreach (var name in new[]{"icon", "roundIcon"}) {
            var reference = app.GetAttribute(name, Android);
            if (name == "roundIcon" && reference.Length == 0) continue;
            var parts = reference.Split('/');
            if (parts.Length != 2 || (parts[0] != "@mipmap" && parts[0] != "@drawable") || parts[1].Length == 0)
                throw new BuildFailedException("Unexpected launcher icon: " + reference);
            var folder = Directory.CreateDirectory(Path.Combine(res, parts[0].Substring(1) + "-anydpi-v26"));
            File.WriteAllText(Path.Combine(folder.FullName, parts[1] + ".xml"), icon);
        }
    }
}
#endif
