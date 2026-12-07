using UnityEngine;

namespace Revenant
{
    /// <summary>CanvasGroup ile açılıp kapanan basit panel tabanı.</summary>
    public class UIPanel : MonoBehaviour
    {
        public CanvasGroup group;
        public bool startHidden = true;

        public bool IsOpen { get; private set; }

        protected virtual void Awake()
        {
            if (startHidden) SetVisible(false);
        }

        public virtual void Open()
        {
            SetVisible(true);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.pageClips, 0.6f);
        }

        public virtual void Close()
        {
            SetVisible(false);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.uiClickClips, 0.5f, 0.9f);
        }

        public void SetVisible(bool visible)
        {
            IsOpen = visible;
            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
            if (visible) transform.SetAsLastSibling();
        }
    }
}
