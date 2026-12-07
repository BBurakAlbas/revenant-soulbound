using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Revenant
{
    /// <summary>Oda ödülü: üç lütuf kartından birini seç (fare ya da 1/2/3). Seçim sırasında oyun durur.</summary>
    public class BoonSelectUI : MonoBehaviour
    {
        public CanvasGroup group;
        public BoonCard[] cards;
        public Text title;

        List<BoonDefinition> offers;
        Action<BoonDefinition> onPick;
        bool open;
        float openedAt;

        void Awake() => SetVisible(false);

        public void Show(List<BoonDefinition> choices, Action<BoonDefinition> callback)
        {
            offers = choices;
            onPick = callback;
            for (int i = 0; i < cards.Length; i++)
            {
                bool has = i < offers.Count;
                cards[i].gameObject.SetActive(has);
                if (has) cards[i].Set(offers[i], BoonSystem.I != null ? BoonSystem.I.Stacks(offers[i].id) : 0, i + 1);
            }
            open = true;
            openedAt = Time.unscaledTime;
            SetVisible(true);
            GameManager.I?.PushUiLock();
            Time.timeScale = 0f;
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.pageClips, 0.8f, 0.9f);
        }

        void SetVisible(bool v)
        {
            group.alpha = v ? 1f : 0f;
            group.interactable = v;
            group.blocksRaycasts = v;
        }

        void Update()
        {
            if (!open) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.digit1Key.wasPressedThisFrame) Pick(0);
            else if (kb.digit2Key.wasPressedThisFrame) Pick(1);
            else if (kb.digit3Key.wasPressedThisFrame) Pick(2);
        }

        /// <summary>Kart butonlarının OnClick olayına bağlıdır.</summary>
        public void Pick(int index)
        {
            if (!open || offers == null || index >= offers.Count) return;
            if (Time.unscaledTime - openedAt < 0.35f) return; // yanlışlıkla tıklamaya karşı
            open = false;
            SetVisible(false);
            Time.timeScale = 1f;
            GameManager.I?.PopUiLock();
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.boonClips, 0.9f);
            var chosen = offers[index];
            var player = GameManager.I != null ? GameManager.I.player : null;
            if (player != null)
            {
                FX.Glow(player.transform.position + Vector3.up, chosen.color, 40, 5f, 0.5f, 0.7f, 0.5f);
                FX.Ring(player.transform.position, chosen.color, 3f, 0.4f);
                HUD.I?.Popup(player.transform.position + Vector3.up * 3f, chosen.displayName, chosen.color, 34, 1.4f);
            }
            onPick?.Invoke(chosen);
        }
    }
}
