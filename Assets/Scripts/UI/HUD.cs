using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Revenant
{
    /// <summary>Oyun içi arayüz. Tüm elemanlar sahnede (HUD Canvas altında) durur; bu script sadece günceller.</summary>
    [DefaultExecutionOrder(-50)]
    public class HUD : MonoBehaviour
    {
        public static HUD I { get; private set; }

        public Canvas canvas;

        [Header("Can / Ruh / Öfke")]
        public RectTransform hpFill;
        public RectTransform hpGhost;
        public Text hpText;
        public RectTransform soulFill;
        public Image soulFillImage;
        public Text soulText;
        public RectTransform wrathFill;
        public Image wrathFillImage;
        public Text wrathText;
        public Image[] dashPips;
        public Image[] chargePips;
        public Text bladeText;

        [Header("Oda")]
        public Text roomTitle;
        public Text roomSub;
        public Text enemiesText;

        [Header("Skor")]
        public Text scoreText;
        public Text comboText;
        public CanvasGroup comboGroup;
        public Text dustText;

        [Header("Boss")]
        public CanvasGroup bossGroup;
        public Text bossName;
        public RectTransform bossFill;

        [Header("Başlık")]
        public CanvasGroup bannerGroup;
        public Text bannerTitle;
        public Text bannerSub;

        [Header("Lütuflar ve İpucu")]
        public BoonIcon[] boonIcons;
        public CanvasGroup hintGroup;

        [Header("Uçan Yazı Şablonu")]
        public Text popupTemplate;

        public Canvas Canvas => canvas;

        static readonly Color SoulColor = new Color(0.3f, 0.95f, 0.85f);
        static readonly Color WrathColor = new Color(1f, 0.75f, 0.35f);

        class PopupItem
        {
            public Text text;
            public Vector3 world;
            public float born, life;
            public Color color;
        }

        readonly List<PopupItem> popups = new List<PopupItem>();
        readonly Stack<PopupItem> pool = new Stack<PopupItem>();
        Coroutine bannerRoutine;
        PlayerController player;
        SoulBlade blade;
        Enemy boss;
        Vignette vignette;
        Color vignetteColor;
        float vignetteIntensity, hurt, soulDenied, ghostHp = 1f, born;
        RectTransform root;

        void Awake()
        {
            I = this;
            born = Time.unscaledTime;
            root = (RectTransform)canvas.transform;
            if (boonIcons == null || boonIcons.Length == 0 || boonIcons[0] == null)
                boonIcons = GetComponentsInChildren<BoonIcon>(true);
            popupTemplate.gameObject.SetActive(false);
            bannerGroup.alpha = 0f;
            bossGroup.alpha = 0f;
            comboGroup.alpha = 0f;
        }

        void Start()
        {
            if (GameManager.I != null)
            {
                player = GameManager.I.player;
                blade = GameManager.I.blade;
            }
            if (BoonSystem.I != null) BoonSystem.I.Changed += RefreshBoons;
            RefreshBoons();
            var volume = FindFirstObjectByType<Volume>();
            if (volume != null && volume.profile.TryGet(out vignette))
            {
                vignetteColor = vignette.color.value;
                vignetteIntensity = vignette.intensity.value;
            }
        }

        void OnDestroy()
        {
            if (BoonSystem.I != null) BoonSystem.I.Changed -= RefreshBoons;
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (player != null)
            {
                float hp = player.Health / player.MaxHealth;
                ghostHp = Mathf.MoveTowards(ghostHp, hp, dt * (ghostHp > hp ? 0.4f : 10f));
                SetFill(hpFill, hp);
                SetFill(hpGhost, ghostHp);
                hpText.text = $"CAN  {Mathf.CeilToInt(player.Health)} / {Mathf.CeilToInt(player.MaxHealth)}";

                SetFill(soulFill, player.Soul / player.maxSoul);
                soulDenied = Mathf.Max(0f, soulDenied - dt * 3f);
                bool ready = player.Soul >= player.TeleportCost;
                soulFillImage.color = Color.Lerp(ready ? SoulColor : SoulColor * 0.55f, new Color(1f, 0.2f, 0.2f), soulDenied);
                soulText.text = ready ? $"RUH  {Mathf.FloorToInt(player.Soul)}   <size=18>E hazır</size>" : $"RUH  {Mathf.FloorToInt(player.Soul)}";

                bool storming = blade != null && blade.IsStorming;
                SetFill(wrathFill, storming ? 1f : player.Wrath / player.maxWrath);
                float pulse = player.WrathReady || storming ? 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 8f) : 0.7f;
                wrathFillImage.color = WrathColor * pulse;
                wrathText.text = storming ? "RUH FIRTINASI" : player.WrathReady ? "ÖFKE  <size=18>Q hazır</size>" : "ÖFKE";

                for (int i = 0; i < dashPips.Length; i++)
                {
                    bool exists = i < player.MaxDashCharges;
                    dashPips[i].gameObject.SetActive(exists);
                    if (!exists) continue;
                    bool full = i < player.DashCharges;
                    bool charging = i == player.DashCharges;
                    dashPips[i].color = full ? new Color(0.5f, 0.85f, 1f) : charging
                        ? new Color(0.5f, 0.85f, 1f, 0.15f + 0.5f * player.DashRechargeProgress)
                        : new Color(1f, 1f, 1f, 0.1f);
                }
            }

            if (blade != null)
            {
                bladeText.text = blade.State switch
                {
                    BladeState.Held => "BALTA  elde",
                    BladeState.Flying => "BALTA  uçuşta",
                    BladeState.Falling => "BALTA  düşüyor",
                    BladeState.Stuck => "BALTA  saplı  (sağ tık)",
                    BladeState.Orbiting => "BALTA  fırtınada",
                    _ => "BALTA  dönüyor"
                };
                int max = blade.MaxCharge;
                for (int i = 0; i < chargePips.Length; i++)
                {
                    bool exists = i < max;
                    chargePips[i].gameObject.SetActive(exists);
                    if (exists)
                        chargePips[i].color = i < blade.Charge && !blade.IsStorming
                            ? blade.chargeColors[Mathf.Min(i + 1, blade.chargeColors.Length - 1)]
                            : new Color(1f, 1f, 1f, 0.15f);
                }
            }

            var gm = GameManager.I;
            if (gm != null)
            {
                scoreText.text = gm.Score.ToString("N0");
                dustText.text = $"KEMİK TOZU  {gm.DustEarned}";
                bool comboOn = gm.Combo >= 2 && Time.time < gm.ComboExpire;
                comboGroup.alpha = Mathf.MoveTowards(comboGroup.alpha, comboOn ? 1f : 0f, dt * 4f);
                if (comboOn) comboText.text = $"KOMBO x{gm.ComboMultiplier:0.00}";
            }

            if (boss != null) SetFill(bossFill, Mathf.Max(0, boss.Health) / (float)boss.maxHealth);

            float age = Time.unscaledTime - born;
            hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, age < 20f ? 1f : 0f, dt * 0.8f);

            UpdatePopups();
            UpdateVignette(dt);
        }

        static void SetFill(RectTransform fill, float t) => fill.anchorMax = new Vector2(Mathf.Clamp01(t), 1f);

        void UpdateVignette(float dt)
        {
            if (vignette == null || player == null) return;
            hurt = Mathf.Max(0f, hurt - dt * 2.5f);
            float low = player.Health / player.MaxHealth < 0.3f && !player.IsDead
                ? 0.35f + 0.15f * Mathf.Sin(Time.unscaledTime * 5f) : 0f;
            float k = Mathf.Clamp01(Mathf.Max(hurt, low));
            vignette.color.Override(Color.Lerp(vignetteColor, new Color(0.6f, 0f, 0f), k));
            vignette.intensity.Override(vignetteIntensity + k * 0.2f);
        }

        void UpdatePopups()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Camera uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            float now = Time.unscaledTime;
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                var p = popups[i];
                float t = (now - p.born) / p.life;
                if (t >= 1f)
                {
                    p.text.gameObject.SetActive(false);
                    pool.Push(p);
                    popups.RemoveAt(i);
                    continue;
                }
                Vector3 screen = cam.WorldToScreenPoint(p.world + Vector3.up * t * 1.2f);
                if (screen.z < 0f) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, uiCam, out var local);
                var rt = p.text.rectTransform;
                rt.anchoredPosition = local;
                rt.localScale = Vector3.one * (1f + 0.5f * Mathf.Pow(1f - Mathf.Clamp01(t * 4f), 3f));
                var c = p.color;
                c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
                p.text.color = c;
            }
        }

        // ---------------------------------------------------------------- dış çağrılar

        public void Popup(Vector3 world, string message, Color color, int size = 30, float life = 0.9f)
        {
            PopupItem p;
            if (pool.Count > 0) p = pool.Pop();
            else p = new PopupItem { text = Instantiate(popupTemplate, popupTemplate.transform.parent) };
            p.text.gameObject.SetActive(true);
            p.text.transform.SetAsLastSibling();
            p.text.text = message;
            p.text.fontSize = size;
            p.world = world;
            p.born = Time.unscaledTime;
            p.life = life;
            p.color = color;
            popups.Add(p);
            if (popups.Count > 30)
            {
                var old = popups[0];
                old.text.gameObject.SetActive(false);
                pool.Push(old);
                popups.RemoveAt(0);
            }
        }

        public void Banner(string title, string subtitle, float duration)
        {
            bannerTitle.text = title;
            bannerSub.text = subtitle;
            if (bannerRoutine != null) StopCoroutine(bannerRoutine);
            bannerRoutine = StartCoroutine(BannerRoutine(duration));
        }

        IEnumerator BannerRoutine(float duration)
        {
            float t = 0f;
            while (t < 0.3f)
            {
                t += Time.unscaledDeltaTime;
                bannerGroup.alpha = t / 0.3f;
                bannerTitle.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.15f, 1f, t / 0.3f);
                yield return null;
            }
            bannerGroup.alpha = 1f;
            yield return new WaitForSecondsRealtime(duration);
            t = 0f;
            while (t < 0.5f)
            {
                t += Time.unscaledDeltaTime;
                bannerGroup.alpha = 1f - t / 0.5f;
                yield return null;
            }
            bannerGroup.alpha = 0f;
        }

        public void SetRoom(string title, string sub)
        {
            roomTitle.text = title;
            roomSub.text = sub;
        }

        public void SetEnemies(int alive) => enemiesText.text = alive > 0 ? $"{alive} iskelet ayakta" : "";

        public void ShowBoss(Enemy e)
        {
            boss = e;
            bossName.text = e.displayName;
            bossGroup.alpha = 1f;
        }

        public void HideBoss()
        {
            boss = null;
            bossGroup.alpha = 0f;
        }

        public void DamageFlash() => hurt = 1f;

        public void SoulDenied() => soulDenied = 1f;

        public void RefreshBoons()
        {
            var owned = BoonSystem.I != null ? BoonSystem.I.Owned : null;
            for (int i = 0; i < boonIcons.Length; i++)
            {
                if (boonIcons[i] == null) continue;
                bool has = owned != null && i < owned.Count;
                boonIcons[i].gameObject.SetActive(has);
                if (has) boonIcons[i].Set(owned[i], BoonSystem.I.Stacks(owned[i].id));
            }
        }
    }
}
