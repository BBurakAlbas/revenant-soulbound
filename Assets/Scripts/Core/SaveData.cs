using UnityEngine;

namespace Revenant
{
    /// <summary>PlayerPrefs üzerinde kalıcı veriler: kemik tozu, kalıcı yükseltmeler, istatistikler, ayarlar.</summary>
    public static class SaveData
    {
        const string Prefix = "Revenant_";

        static int GetInt(string key, int def = 0) => PlayerPrefs.GetInt(Prefix + key, def);
        static void SetInt(string key, int value)
        {
            PlayerPrefs.SetInt(Prefix + key, value);
            PlayerPrefs.Save();
        }
        static float GetFloat(string key, float def) => PlayerPrefs.GetFloat(Prefix + key, def);
        static void SetFloat(string key, float value)
        {
            PlayerPrefs.SetFloat(Prefix + key, value);
            PlayerPrefs.Save();
        }

        public static int BoneDust { get => GetInt("Dust"); set => SetInt("Dust", Mathf.Max(0, value)); }
        public static int BestScore { get => GetInt("Best"); set => SetInt("Best", value); }
        public static int Runs { get => GetInt("Runs"); set => SetInt("Runs", value); }
        public static int Wins { get => GetInt("Wins"); set => SetInt("Wins", value); }
        public static int DeepestRoom { get => GetInt("Deepest"); set => SetInt("Deepest", value); }
        public static bool TutorialDone { get => GetInt("Tutorial") == 1; set => SetInt("Tutorial", value ? 1 : 0); }

        public static int MetaLevel(MetaUpgradeId id) => GetInt("Meta_" + id);
        public static void SetMetaLevel(MetaUpgradeId id, int level) => SetInt("Meta_" + id, level);

        // ---- ayarlar
        public static float MasterVolume { get => GetFloat("Master", 0.8f); set => SetFloat("Master", value); }
        public static float MusicVolume { get => GetFloat("Music", 0.55f); set => SetFloat("Music", value); }
        public static float SfxVolume { get => GetFloat("Sfx", 0.9f); set => SetFloat("Sfx", value); }
        public static bool ScreenShake { get => GetInt("Shake", 1) == 1; set => SetInt("Shake", value ? 1 : 0); }
        public static bool Fullscreen { get => GetInt("Fullscreen", 1) == 1; set => SetInt("Fullscreen", value ? 1 : 0); }

        public static void ApplySettings()
        {
            AudioListener.volume = MasterVolume;
            if (!Application.isEditor) Screen.fullScreen = Fullscreen;
        }

        /// <summary>Tüm ilerlemeyi siler (ayarlar menüsündeki "İlerlemeyi Sıfırla").</summary>
        public static void ResetProgress()
        {
            foreach (MetaUpgradeId id in System.Enum.GetValues(typeof(MetaUpgradeId))) SetMetaLevel(id, 0);
            BoneDust = 0;
            BestScore = 0;
            Runs = 0;
            Wins = 0;
            DeepestRoom = 0;
            TutorialDone = false;
        }
    }
}
