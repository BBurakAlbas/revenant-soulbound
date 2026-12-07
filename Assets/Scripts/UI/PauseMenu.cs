using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Revenant
{
    /// <summary>Duraklatma paneli: devam, nasıl oynanır, ayarlar, ana menü, çıkış + koşu özeti ve lütuf listesi.</summary>
    public class PauseMenu : UIPanel
    {
        public Text statsText;
        public Text boonsText;
        public TutorialPages howToPlay;
        public SettingsPanel settings;

        public void ShowPause(bool visible)
        {
            if (visible) Refresh();
            else
            {
                if (howToPlay != null && howToPlay.IsOpen) howToPlay.SetVisible(false);
                if (settings != null && settings.IsOpen) settings.SetVisible(false);
            }
            base.SetVisible(visible);
        }

        void Refresh()
        {
            var gm = GameManager.I;
            var run = RunDirector.I;
            if (gm == null) return;
            int minutes = Mathf.FloorToInt(gm.RunTime / 60f);
            int seconds = Mathf.FloorToInt(gm.RunTime % 60f);
            string room = run != null && run.CurrentRoom != null
                ? $"{RunDirector.BiomeName(run.CurrentRoom.biome)}  ·  Oda {Mathf.Max(run.Depth, 1)} / {run.totalRooms}"
                : "-";
            statsText.text = $"{room}\nSkor  {gm.Score:N0}\nÖldürme  {gm.Kills}\nKemik tozu  {gm.DustEarned}\nSüre  {minutes:00}:{seconds:00}";

            var sb = new StringBuilder();
            var boons = BoonSystem.I;
            if (boons == null || boons.Owned.Count == 0) sb.Append("Henüz lütuf yok. Odaları temizle ve LÜTUF kapısını seç.");
            else
                foreach (var b in boons.Owned)
                {
                    int n = boons.Stacks(b.id);
                    string hex = ColorUtility.ToHtmlStringRGB(BoonDefinition.RarityColor(b.rarity));
                    sb.Append($"<color=#{hex}>{b.displayName}</color>{(n > 1 ? $"  x{n}" : "")}\n<size=20>{b.description}</size>\n\n");
                }
            boonsText.text = sb.ToString();
        }

        public void Resume() => GameManager.I?.SetPaused(false);
        public void OpenHowToPlay() => howToPlay.Open();
        public void OpenSettings() => settings.Open();
        public void MainMenu() => GameManager.I?.ToMenu();
        public void Quit() => GameSession.Quit();
    }
}
