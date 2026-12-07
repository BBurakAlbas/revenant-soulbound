using UnityEngine;
using UnityEngine.UI;

namespace Revenant
{
    public enum RewardType { Boon, Heal, Dust, Boss, Exit }

    /// <summary>
    /// Oda temizlenince açılan ruh kapısı. Üstünde bir sonraki odanın ödülünün 3B ikonu ve yazısı vardır.
    /// Oyuncu içine yürüyünce RunDirector bir sonraki odaya geçirir.
    /// </summary>
    public class RewardPortal : MonoBehaviour
    {
        [Header("Görsel")]
        public GameObject visualRoot;
        public GameObject iconBoon;
        public GameObject iconHeal;
        public GameObject iconDust;
        public GameObject iconBoss;
        public GameObject iconExit;
        public Text label;
        public Text subLabel;
        public Light glow;
        public ParticleSystem swirl;
        public float enterRadius = 1.6f;

        public RewardType Reward { get; private set; }
        public bool IsElite { get; private set; }
        public bool IsOpen { get; private set; }

        Transform iconPivot;
        float openedAt;

        void Awake()
        {
            if (visualRoot != null) visualRoot.SetActive(false);
            iconPivot = iconBoon != null ? iconBoon.transform.parent : null;
        }

        public void Open(RewardType reward, bool elite)
        {
            Reward = reward;
            IsElite = elite;
            IsOpen = true;
            openedAt = Time.time;
            visualRoot.SetActive(true);
            iconBoon.SetActive(reward == RewardType.Boon);
            iconHeal.SetActive(reward == RewardType.Heal);
            iconDust.SetActive(reward == RewardType.Dust);
            iconBoss.SetActive(reward == RewardType.Boss);
            iconExit.SetActive(reward == RewardType.Exit);

            Color c = ColorFor(reward, elite);
            label.text = NameFor(reward);
            label.color = c;
            subLabel.text = elite ? "ELİT ODA · daha güçlü düşman, nadir ödül" : DescriptionFor(reward);
            glow.color = c;
            var main = swirl.main;
            main.startColor = c;
            swirl.Play();
            FX.Flash(transform.position + Vector3.up * 1.5f, c, 6f, 6f, 0.5f);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.portalClips, 0.6f);
        }

        public void Close()
        {
            IsOpen = false;
            if (visualRoot != null) visualRoot.SetActive(false);
        }

        void Update()
        {
            if (!IsOpen) return;
            if (iconPivot != null) iconPivot.localRotation = Quaternion.Euler(0f, Time.time * 60f, 0f);
            glow.intensity = 3f + Mathf.Sin(Time.time * 3f) * 0.8f;

            var gm = GameManager.I;
            if (gm == null || gm.player == null || gm.player.IsDead || GameManager.InputBlocked) return;
            if (Time.time - openedAt < 0.8f) return;
            Vector3 d = gm.player.transform.position - transform.position;
            d.y = 0f;
            if (d.magnitude < enterRadius && RunDirector.I != null) RunDirector.I.OnPortalEntered(this);
        }

        public static string NameFor(RewardType r) => r switch
        {
            RewardType.Boon => "LÜTUF",
            RewardType.Heal => "ŞİFA PINARI",
            RewardType.Dust => "KEMİK TOZU",
            RewardType.Boss => "MEZAR LORDU",
            _ => "ÇIKIŞ"
        };

        public static string DescriptionFor(RewardType r) => r switch
        {
            RewardType.Boon => "Üç lütuftan birini seç",
            RewardType.Heal => "Canının %40'ı yenilenir",
            RewardType.Dust => "Kalıcı yükseltmeler için toz",
            RewardType.Boss => "Son yüzleşme",
            _ => "Mahzenden çık"
        };

        public static Color ColorFor(RewardType r, bool elite)
        {
            if (elite) return new Color(0.85f, 0.35f, 1f);
            return r switch
            {
                RewardType.Boon => new Color(0.4f, 0.9f, 1f),
                RewardType.Heal => new Color(0.45f, 1f, 0.45f),
                RewardType.Dust => new Color(1f, 0.8f, 0.4f),
                RewardType.Boss => new Color(1f, 0.25f, 0.15f),
                _ => new Color(0.9f, 0.9f, 0.9f)
            };
        }
    }
}
