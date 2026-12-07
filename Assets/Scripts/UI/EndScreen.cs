using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Revenant
{
    /// <summary>Koşu sonu ekranı (ölüm ya da zafer): istatistikler, kazanılan kemik tozu, tekrar dene / ana menü.</summary>
    public class EndScreen : UIPanel
    {
        public Text title;
        public Text subtitle;
        public Text stats;

        public void Show(bool victory, bool newBest)
        {
            var gm = GameManager.I;
            var run = RunDirector.I;
            title.text = victory ? "ZAFER" : "YENİDEN TOPRAĞA";
            title.color = victory ? new Color(1f, 0.82f, 0.45f) : new Color(0.85f, 0.25f, 0.2f);
            subtitle.text = victory
                ? "Mezar Lordu düştü. Ruhun nihayet huzurda."
                : "Ruhun kılıca geri çekildi. Ataların Sunağı'nda güçlen ve yeniden dene.";
            int minutes = Mathf.FloorToInt(gm.RunTime / 60f);
            int seconds = Mathf.FloorToInt(gm.RunTime % 60f);
            int depth = run != null ? run.Depth : 0;
            int boons = BoonSystem.I != null ? BoonSystem.I.Owned.Count : 0;
            stats.text =
                $"Skor  {gm.Score:N0}{(newBest ? "   <color=#FFD27A>YENİ REKOR!</color>" : "")}\n" +
                $"Ulaşılan oda  {depth} / {(run != null ? run.totalRooms : 8)}\n" +
                $"Öldürme  {gm.Kills}     Lütuf  {boons}\n" +
                $"Süre  {minutes:00}:{seconds:00}\n\n" +
                $"<color=#FFD9A0>+{gm.DustEarned} kemik tozu</color>  (toplam {SaveData.BoneDust})";
            StartCoroutine(FadeIn());
        }

        IEnumerator FadeIn()
        {
            SetVisible(true);
            group.alpha = 0f;
            float t = 0f;
            while (t < 0.8f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = t / 0.8f;
                yield return null;
            }
            group.alpha = 1f;
        }

        public void Retry() => GameManager.I?.Retry();
        public void Menu() => GameManager.I?.ToMenu();
    }
}
