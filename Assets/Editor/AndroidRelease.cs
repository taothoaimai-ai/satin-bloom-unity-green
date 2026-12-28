// [INPUT]: CloudAndroid 的版本与发布预检生成的一次性参数、项目上传密钥库。
// [OUTPUT]: BuildCloud 输出同一上传证书签名的 AAB 和 APK。
// [POS]: 云端发布入口，调用 BloomBuild 验证关卡和构建。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

public static class AndroidRelease {
    const string State = ".cloud-android/";

    [System.Serializable]
    sealed class Signing {
        public string storeFile = "";
        public string storePassword = "";
        public string keyAlias = "";
        public string keyPassword = "";
    }

    public static void BuildCloud(string output) {
        const string path = State + "signing.json";
        if (!Application.isBatchMode || !File.Exists(path))
            throw new BuildFailedException("Missing cloud Release preflight.");

        var custom = PlayerSettings.Android.useCustomKeystore;
        var store = PlayerSettings.Android.keystoreName;
        var alias = PlayerSettings.Android.keyaliasName;
        var storePass = PlayerSettings.Android.keystorePass;
        var aliasPass = PlayerSettings.Android.keyaliasPass;
        var appBundle = EditorUserBuildSettings.buildAppBundle;
        var split = PlayerSettings.Android.splitApplicationBinary;
        try {
            var signing = JsonUtility.FromJson<Signing>(File.ReadAllText(path));
            File.Delete(path);
            if (signing == null || signing.storeFile != "satin-bloom-upload.jks" ||
                signing.keyAlias != "satin-bloom-upload" || !File.Exists(signing.storeFile) ||
                string.IsNullOrWhiteSpace(signing.storePassword) || string.IsNullOrWhiteSpace(signing.keyPassword))
                throw new BuildFailedException("Missing upload credentials.");
            CheckProject();
            BloomBuild.Verify();
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = Path.GetFullPath(signing.storeFile);
            PlayerSettings.Android.keystorePass = signing.storePassword;
            PlayerSettings.Android.keyaliasName = signing.keyAlias;
            PlayerSettings.Android.keyaliasPass = signing.keyPassword;
            BloomBuild.BuildAndroid(output, true);
            BloomBuild.BuildAndroid(output, false);
        } finally {
            File.Delete(path);
            PlayerSettings.Android.keystoreName = store;
            PlayerSettings.Android.keystorePass = storePass;
            PlayerSettings.Android.keyaliasName = alias;
            PlayerSettings.Android.keyaliasPass = aliasPass;
            PlayerSettings.Android.useCustomKeystore = custom;
            EditorUserBuildSettings.buildAppBundle = appBundle;
            PlayerSettings.Android.splitApplicationBinary = split;
        }
    }

    static void CheckProject() {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android ||
            EditorUserBuildSettings.development ||
            PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) != "studio.bloomshift.satinunity" ||
            PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP ||
            PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64 ||
            (int)PlayerSettings.Android.targetSdkVersion < 36 ||
            PlayerSettings.Android.bundleVersionCode < 1 || string.IsNullOrWhiteSpace(PlayerSettings.bundleVersion))
            throw new BuildFailedException("Unexpected Android release identity, version, ABI or SDK.");
        foreach (var lang in new[]{"zh", "en"}) {
            var policy = Resources.Load<TextAsset>("Legal/privacy-" + lang);
            if (!policy || !policy.text.Contains("DugaXazy Gamez") || !policy.text.Contains("Satin Bloom"))
                throw new BuildFailedException("Missing privacy policy: " + lang);
        }
        foreach (var name in new[]{"OFL.txt", "CREDITS.txt", "LICENSE-ffalt.txt"}) {
            var file = new FileInfo(Path.Combine(Application.streamingAssetsPath, "ThirdParty", name));
            if (!file.Exists || file.Length == 0)
                throw new BuildFailedException("Missing license: " + name);
        }
    }
}
