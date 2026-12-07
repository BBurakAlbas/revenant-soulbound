using UnityEngine;
using UnityEngine.UI;

namespace Revenant
{
    /// <summary>Ataların Sunağı: kemik tozuyla kalıcı yükseltme alınan panel.</summary>
    public class MetaShopUI : UIPanel
    {
        public MetaRow[] rows;
        public Text dustText;
        public MainMenu menu;

        public override void Open()
        {
            base.Open();
            Refresh();
        }

        public void Refresh()
        {
            dustText.text = $"KEMİK TOZU  {SaveData.BoneDust}";
            foreach (var r in rows) r.Refresh();
            if (menu != null) menu.Refresh();
        }

        /// <summary>Satırlardaki "Al" butonlarının OnClick olayına bağlıdır.</summary>
        public void Buy(int index)
        {
            if (index < 0 || index >= rows.Length) return;
            if (MetaUpgrades.TryBuy(rows[index].id))
            {
                if (GameRefs.I != null) Sfx.Play(GameRefs.I.coinClips, 0.9f);
                rows[index].Pulse();
            }
            else if (GameRefs.I != null) Sfx.Play(GameRefs.I.blockClips, 0.4f, 1.4f);
            Refresh();
        }
    }
}
