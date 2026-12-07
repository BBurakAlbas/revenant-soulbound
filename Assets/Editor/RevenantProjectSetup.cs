using System.IO;
using System.Linq;
using UnityEditor;

namespace Revenant.EditorTools
{
    /// <summary>
    /// Editör her yüklendiğinde Build Settings'te MainMenu (0) ve Revenant (1) sahnelerinin doğru sırada
    /// olduğundan (sahne geçişleri buna bağlı) ve ürün adının "Revenant Soulbound" olduğundan emin olur.
    /// </summary>
    [InitializeOnLoad]
    static class RevenantProjectSetup
    {
        static readonly string[] Scenes = { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Revenant.unity" };

        public const string ProductName = "Revenant Soulbound";
        public const string CompanyName = "Burak Albas";

        static RevenantProjectSetup() => EditorApplication.delayCall += () =>
        {
            EnsureBuildScenes();
            EnsureIdentity();
        };

        /// <summary>Oyunun adı ve geliştirici (pencere başlığı, build adı, kayıt klasörü).</summary>
        static void EnsureIdentity()
        {
            if (PlayerSettings.productName == ProductName && PlayerSettings.companyName == CompanyName) return;
            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = CompanyName;
            AssetDatabase.SaveAssets();
            UnityEngine.Debug.Log($"[Revenant] Ürün adı: {ProductName} · {CompanyName}");
        }

        [MenuItem("Revenant/Build Settings Sahnelerini Düzelt")]
        public static void EnsureBuildScenes()
        {
            var wanted = Scenes.Where(File.Exists).ToArray();
            var current = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (wanted.SequenceEqual(current)) return;
            EditorBuildSettings.scenes = wanted.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
            UnityEngine.Debug.Log("[Revenant] Build Settings sahneleri ayarlandı: " + string.Join(", ", wanted));
        }
    }
}
