using UnityEngine;
using UnityEngine.UI;

namespace Revenant
{
    /// <summary>HUD'daki küçük lütuf ikonu: nadirlik çerçevesi, simge ve seviye.</summary>
    public class BoonIcon : MonoBehaviour
    {
        public Image frame;
        public Image fill;
        public Text glyph;
        public Text stacks;

        public void Set(BoonDefinition boon, int count)
        {
            frame.color = BoonDefinition.RarityColor(boon.rarity);
            fill.color = boon.color * 0.45f + new Color(0f, 0f, 0f, 0.6f);
            glyph.text = boon.glyph;
            stacks.text = count > 1 ? count.ToString() : "";
        }
    }
}
