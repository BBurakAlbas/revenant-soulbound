using UnityEngine;
using UnityEngine.UI;

namespace Revenant
{
    /// <summary>Ataların Sunağı'nda tek bir kalıcı yükseltme satırı.</summary>
    public class MetaRow : MonoBehaviour
    {
        public MetaUpgradeId id;
        public Text nameText;
        public Text descText;
        public Text costText;
        public Button buyButton;
        public Image[] pips;

        float pulse;

        public void Refresh()
        {
            var info = MetaUpgrades.Get(id);
            int level = MetaUpgrades.Level(id);
            int cost = MetaUpgrades.NextCost(id);
            nameText.text = info.name.ToUpperInvariant();
            descText.text = info.description;
            for (int i = 0; i < pips.Length; i++)
            {
                pips[i].gameObject.SetActive(i < info.MaxLevel);
                pips[i].color = i < level ? new Color(1f, 0.82f, 0.45f) : new Color(1f, 1f, 1f, 0.15f);
            }
            if (cost < 0)
            {
                costText.text = "TAMAMLANDI";
                buyButton.interactable = false;
            }
            else
            {
                costText.text = $"{cost} TOZ";
                buyButton.interactable = SaveData.BoneDust >= cost;
            }
        }

        public void Pulse() => pulse = 1f;

        void Update()
        {
            if (pulse <= 0f) return;
            pulse = Mathf.Max(0f, pulse - Time.unscaledDeltaTime * 3f);
            transform.localScale = Vector3.one * (1f + pulse * 0.04f);
        }
    }
}
