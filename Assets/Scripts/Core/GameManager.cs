using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Revenant
{
    /// <summary>
    /// Oyunun genel durumu: skor/kombo, kemik tozu, hit-stop, duraklatma, ölüm ve zafer.
    /// Oda akışı RunDirector'dadır.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }
        public static bool Paused => I != null && I.paused;
        /// <summary>Oyuncu girdisi kapalı mı (duraklatma, lütuf seçimi, oda geçişi, oyun sonu).</summary>
        public static bool InputBlocked => I != null && (I.paused || I.over || I.uiLocks > 0 || I.Transitioning);

        [Header("Sahne Referansları")]
        public PlayerController player;
        public SoulBlade blade;
        public HUD hud;
        public RunDirector run;
        public PauseMenu pauseMenu;
        public EndScreen endScreen;

        public int Score { get; private set; }
        public int Kills { get; private set; }
        public int Combo { get; private set; }
        public float ComboExpire { get; private set; }
        public float ComboMultiplier => 1f + Mathf.Min(Mathf.Max(Combo - 1, 0), 12) * 0.25f;
        public int DustEarned { get; private set; }
        public bool IsOver => over;
        public bool Transitioning { get; set; }
        public float RunTime => (over ? endTime : Time.time) - startTime;
        public int AliveMinions
        {
            get
            {
                int n = 0;
                foreach (var e in Enemy.Active) if (e.IsAlive && e.kind == EnemyKind.Minion) n++;
                return n;
            }
        }

        int uiLocks;
        bool paused, over, hitStopRunning;
        float hitStopEnd, startTime, endTime;

        void Awake()
        {
            I = this;
            Time.timeScale = 1f;
            Layers.ConfigureCollisions();
            startTime = Time.time;
        }

        public void PushUiLock() => uiLocks++;
        public void PopUiLock() => uiLocks = Mathf.Max(0, uiLocks - 1);

        // ---------------------------------------------------------------- düşmanlar

        public Enemy SpawnEnemy(EnemyKind kind, Vector3 pos, bool elite = false)
        {
            var prefab = GameRefs.I.PrefabFor(kind);
            Vector3 look = player.transform.position - pos;
            look.y = 0f;
            var rot = look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity;
            var e = Instantiate(prefab, pos, rot);
            if (elite) e.MakeElite();
            if (run != null) run.Register(e);
            return e;
        }

        public void OnEnemyKilled(Enemy e, BladeHit hit)
        {
            Kills++;
            Combo = Time.time < ComboExpire ? Combo + 1 : 1;
            ComboExpire = Time.time + 2.5f;
            Score += Mathf.RoundToInt(e.scoreValue * ComboMultiplier * (1f + Mathf.Min(hit.charge, 4) * 0.5f));
            AddDust(e.dustValue, null);

            Vector3 at = e.transform.position + Vector3.up * 3f;
            if (hit.source == HitSource.Blade && hit.charge > 0)
                hud.Popup(at, $"RİKOŞE x{hit.charge}", new Color(1f, 0.82f, 0.4f), 30 + Mathf.Min(hit.charge, 4) * 4);
            else if (hit.IsRecall)
                hud.Popup(at, "DÖNÜŞ VURUŞU", new Color(0.4f, 0.95f, 1f), 28);
            if (run != null) run.OnEnemyKilled(e);
        }

        public void OnBladeMultiKill(int kills, Vector3 at)
        {
            if (kills < 2) return;
            string label = kills switch
            {
                2 => "ÇİFTE!",
                3 => "ÜÇLEME!",
                _ => $"KATLİAM x{kills}!"
            };
            AddBonus(100 * kills);
            hud.Popup(at + Vector3.up * 3.6f, label, new Color(1f, 0.45f, 0.3f), 38 + Mathf.Min(kills, 6) * 4);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.soulClips, 0.8f, 0.6f + kills * 0.1f);
            BoonEffects.OnMultiKill(kills);
        }

        public void AddBonus(int amount) => Score += amount;

        public void AddDust(int amount, Vector3? popupAt)
        {
            if (GameSession.Mode == GameMode.Tutorial) return;
            DustEarned += amount;
            if (popupAt.HasValue) hud.Popup(popupAt.Value, $"+{amount} KEMİK TOZU", new Color(1f, 0.85f, 0.5f), 30);
        }

        // ---------------------------------------------------------------- hit-stop

        /// <summary>Vuruş anında kısa zaman durması.</summary>
        public static void Freeze(float duration)
        {
            if (I == null || I.paused || I.over || I.uiLocks > 0) return;
            I.hitStopEnd = Mathf.Max(I.hitStopEnd, Time.unscaledTime + duration);
            if (!I.hitStopRunning) I.StartCoroutine(I.HitStop());
        }

        IEnumerator HitStop()
        {
            hitStopRunning = true;
            Time.timeScale = 0.05f;
            while (Time.unscaledTime < hitStopEnd) yield return null;
            if (!paused && uiLocks == 0) Time.timeScale = 1f;
            hitStopRunning = false;
        }

        // ---------------------------------------------------------------- duraklatma

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || over || uiLocks > 0) return;
            if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame) SetPaused(!paused);
        }

        public void SetPaused(bool value)
        {
            if (over) return;
            paused = value;
            Time.timeScale = paused ? 0f : 1f;
            if (pauseMenu != null) pauseMenu.ShowPause(paused);
        }

        public void Resume() => SetPaused(false);

        // ---------------------------------------------------------------- koşu sonu

        public void OnPlayerDied()
        {
            if (over) return;
            over = true;
            endTime = Time.time;
            Time.timeScale = 1f;
            StartCoroutine(EndRun(false, 1.8f));
        }

        public void Victory()
        {
            if (over) return;
            over = true;
            endTime = Time.time;
            player.Celebrate();
            StartCoroutine(EndRun(true, 2f));
        }

        IEnumerator EndRun(bool victory, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (victory) DustEarned += 50;
            bool newBest = Score > SaveData.BestScore;
            SaveData.BoneDust += DustEarned;
            SaveData.Runs += 1;
            if (victory) SaveData.Wins += 1;
            if (newBest) SaveData.BestScore = Score;
            int depth = run != null ? run.Depth : 0;
            if (depth > SaveData.DeepestRoom) SaveData.DeepestRoom = depth;
            if (AudioManager.I != null && GameRefs.I != null) AudioManager.I.PlayMusic(GameRefs.I.endMusic, 2f);
            endScreen.Show(victory, newBest);
        }

        public void Retry()
        {
            if (GameSession.Mode == GameMode.Tutorial) GameSession.StartTutorial();
            else GameSession.StartRun();
        }

        public void ToMenu() => GameSession.ToMenu();

        public void QuitGame() => GameSession.Quit();
    }
}
