using UnityEngine;
using UnityEngine.UI;

namespace Revenant
{
    /// <summary>Lütuf seçim ekranındaki tek kart.</summary>
    public class BoonCard : MonoBehaviour
    {
        public Image frame;
        public Image glow;
        public Image iconFill;
        public Text glyphText;
        public Text nameText;
        public Text rarityText;
        public Text descText;
        public Text stackText;
        public Text keyText;

        public void Set(BoonDefinition boon, int ownedStacks, int key)
        {
            Color rarity = BoonDefinition.RarityColor(boon.rarity);
            frame.color = rarity;
            glow.color = new Color(boon.color.r, boon.color.g, boon.color.b, 0.18f);
            iconFill.color = boon.color * 0.55f + new Color(0f, 0f, 0f, 0.5f);
            glyphText.text = boon.glyph;
            nameText.text = boon.displayName.ToUpperInvariant();
            rarityText.text = BoonDefinition.RarityName(boon.rarity);
            rarityText.color = rarity;
            descText.text = boon.description;
            stackText.text = ownedStacks > 0 ? $"Seviye {ownedStacks} → {ownedStacks + 1}" : boon.maxStacks > 1 ? $"En fazla {boon.maxStacks} seviye" : "Tek seviye";
            keyText.text = key.ToString();
        }
    }
}
