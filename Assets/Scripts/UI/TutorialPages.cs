using System;
using UnityEngine;
using UnityEngine.UI;

namespace Revenant
{
    [Serializable]
    public class TutorialPage
    {
        public string title;
        [TextArea(4, 12)] public string body;
        public Sprite image;
    }

    /// <summary>"Nasıl Oynanır" sayfaları. Ana menüde ve duraklatma panelinde aynı yapı kullanılır.</summary>
    public class TutorialPages : UIPanel
    {
        public TutorialPage[] pages;
        public Text titleText;
        public Text bodyText;
        public Text pageText;
        public Image image;
        public GameObject imageFrame;

        int index;

        public override void Open()
        {
            base.Open();
            Show(0);
        }

        public void Next()
        {
            if (index < pages.Length - 1) Show(index + 1);
            else Close();
        }

        public void Prev()
        {
            if (index > 0) Show(index - 1);
        }

        void Show(int i)
        {
            index = Mathf.Clamp(i, 0, pages.Length - 1);
            var p = pages[index];
            titleText.text = p.title;
            bodyText.text = p.body;
            pageText.text = $"{index + 1} / {pages.Length}";
            bool hasImage = p.image != null;
            imageFrame.SetActive(hasImage);
            if (hasImage) image.sprite = p.image;
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.pageClips, 0.6f);
        }
    }
}
