using System.Collections;
using UnityEngine;

namespace Revenant
{
    /// <summary>Tam ekran siyah perde: oda ve sahne geçişleri.</summary>
    public class ScreenFader : MonoBehaviour
    {
        public CanvasGroup group;

        public void SetBlack()
        {
            group.alpha = 1f;
            group.blocksRaycasts = true;
        }

        public IEnumerator FadeOut(float time)
        {
            group.blocksRaycasts = true;
            yield return Fade(group.alpha, 1f, time);
        }

        public IEnumerator FadeIn(float time)
        {
            yield return Fade(group.alpha, 0f, time);
            group.blocksRaycasts = false;
        }

        IEnumerator Fade(float from, float to, float time)
        {
            float t = 0f;
            while (t < time)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, to, t / time);
                yield return null;
            }
            group.alpha = to;
        }
    }
}
