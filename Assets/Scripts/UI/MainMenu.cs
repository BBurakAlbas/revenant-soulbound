using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Revenant
{
    /// <summary>Ana menü: yolculuğa başla, eğitim, nasıl oynanır, Ataların Sunağı, ayarlar, emeği geçenler, çıkış.</summary>
    public class MainMenu : MonoBehaviour
    {
        public CanvasGroup mainGroup;
        public TutorialPages howToPlay;
        public SettingsPanel settings;
        public MetaShopUI shop;
        public UIPanel credits;
        public ScreenFader fader;
        public Text statsText;
        public Text dustText;
        public GameObject tutorialBadge;

        bool leaving;

        IEnumerator Start()
        {
            SaveData.ApplySettings();
            Time.timeScale = 1f;
            Refresh();
            fader.SetBlack();
            yield return fader.FadeIn(1.2f);
        }

        public void Refresh()
        {
            statsText.text = $"En iyi skor  {SaveData.BestScore:N0}\nKoşu  {SaveData.Runs}    Zafer  {SaveData.Wins}\nEn derin oda  {SaveData.DeepestRoom}";
            dustText.text = $"KEMİK TOZU  {SaveData.BoneDust}";
            if (tutorialBadge != null) tutorialBadge.SetActive(!SaveData.TutorialDone);
        }

        public void StartRun()
        {
            if (!leaving) StartCoroutine(Leave(GameSession.StartRun));
        }

        public void StartTutorial()
        {
            if (!leaving) StartCoroutine(Leave(GameSession.StartTutorial));
        }

        public void OpenHowToPlay() => howToPlay.Open();
        public void OpenShop() => shop.Open();
        public void OpenSettings() => settings.Open();
        public void OpenCredits() => credits.Open();
        public void Quit() => GameSession.Quit();

        IEnumerator Leave(System.Action load)
        {
            leaving = true;
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.portalClips, 0.8f, 0.8f);
            yield return fader.FadeOut(0.8f);
            load();
        }
    }
}
