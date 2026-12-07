using UnityEngine;
using UnityEngine.SceneManagement;

namespace Revenant
{
    public enum GameMode { Run, Tutorial }

    /// <summary>Sahneler arası taşınan oturum bilgisi ve sahne geçişleri.</summary>
    public static class GameSession
    {
        public const string MenuScene = "MainMenu";
        public const string GameScene = "Revenant";

        /// <summary>Oyun sahnesi doğrudan Play ile açılırsa normal koşu başlar.</summary>
        public static GameMode Mode = GameMode.Run;

        public static void StartRun()
        {
            Mode = GameMode.Run;
            Load(GameScene);
        }

        public static void StartTutorial()
        {
            Mode = GameMode.Tutorial;
            Load(GameScene);
        }

        public static void ToMenu() => Load(MenuScene);

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        static void Load(string scene)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
        }
    }
}
