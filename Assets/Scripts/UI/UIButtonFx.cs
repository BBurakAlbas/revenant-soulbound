using UnityEngine;
using UnityEngine.EventSystems;

namespace Revenant
{
    /// <summary>Buton üzerine gelince büyüme ve ses; tıklayınca ses.</summary>
    public class UIButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public float hoverScale = 1.05f;

        Vector3 baseScale = Vector3.one;
        float target = 1f, current = 1f;

        void Awake() => baseScale = transform.localScale;

        public void OnPointerEnter(PointerEventData e)
        {
            target = hoverScale;
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.uiHoverClips, 0.35f, 1.2f);
        }

        public void OnPointerExit(PointerEventData e) => target = 1f;

        public void OnPointerClick(PointerEventData e)
        {
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.uiClickClips, 0.6f);
        }

        void OnDisable()
        {
            target = current = 1f;
            transform.localScale = baseScale;
        }

        void Update()
        {
            current = Mathf.MoveTowards(current, target, Time.unscaledDeltaTime * 1.5f);
            transform.localScale = baseScale * current;
        }
    }
}
