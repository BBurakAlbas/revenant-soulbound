using UnityEngine;

namespace Revenant
{
    /// <summary>Sahnedeki referans deposu: düşman prefabları, sesler ve müzikler. Builder doldurur.</summary>
    [DefaultExecutionOrder(-200)]
    public class GameRefs : MonoBehaviour
    {
        public static GameRefs I { get; private set; }

        [Header("Düşman Prefabları")]
        public Enemy minionPrefab;
        public Enemy warriorPrefab;
        public Enemy magePrefab;
        public Enemy roguePrefab;
        public Enemy bomberPrefab;
        public Enemy bossPrefab;

        [Header("Fontlar")]
        public Font titleFont;
        public Font bodyFont;

        [Header("Savaş Sesleri")]
        public AudioClip[] throwClips;
        public AudioClip[] bounceClips;
        public AudioClip[] hitClips;
        public AudioClip[] recallClips;
        public AudioClip[] catchClips;
        public AudioClip[] boneBreakClips;
        public AudioClip[] playerHurtClips;
        public AudioClip[] soulClips;
        public AudioClip[] teleportClips;
        public AudioClip[] castClips;
        public AudioClip[] blockClips;
        public AudioClip[] roarClips;
        public AudioClip[] dashClips;
        public AudioClip[] spawnClips;
        public AudioClip[] stickClips;
        public AudioClip[] swingClips;
        public AudioClip[] explosionClips;
        public AudioClip[] lightningClips;
        public AudioClip[] burnClips;
        public AudioClip[] stormClips;
        public AudioClip[] reviveClips;
        public AudioClip[] trapClips;
        public AudioClip[] breakClips;

        [Header("Arayüz Sesleri")]
        public AudioClip[] uiClickClips;
        public AudioClip[] uiHoverClips;
        public AudioClip[] pageClips;
        public AudioClip[] coinClips;
        public AudioClip[] boonClips;
        public AudioClip[] portalClips;

        [Header("Müzik")]
        public AudioClip menuMusic;
        public AudioClip tutorialMusic;
        public AudioClip cryptMusic;
        public AudioClip graveMusic;
        public AudioClip bossMusic;
        public AudioClip endMusic;

        void Awake() => I = this;

        public Enemy PrefabFor(EnemyKind kind) => kind switch
        {
            EnemyKind.Warrior => warriorPrefab,
            EnemyKind.Mage => magePrefab,
            EnemyKind.Rogue => roguePrefab,
            EnemyKind.Bomber => bomberPrefab,
            EnemyKind.Boss => bossPrefab,
            _ => minionPrefab
        };
    }
}
