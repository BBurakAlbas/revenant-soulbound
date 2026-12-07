using UnityEngine;

namespace Revenant
{
    /// <summary>
    /// Sahnedeki efekt kütüphanesi: paylaşımlı parçacık sistemleri (sahnede "Effects" altında)
    /// ve efekt prefabları. FX sınıfı her şeyi buradan çağırır.
    /// </summary>
    [DefaultExecutionOrder(-150)]
    public class FxLibrary : MonoBehaviour
    {
        public static FxLibrary I { get; private set; }

        [Header("Paylaşımlı Parçacık Sistemleri")]
        public ParticleSystem glow;
        public ParticleSystem spark;
        public ParticleSystem debris;

        [Header("Efekt Prefabları")]
        public RingFx ringPrefab;
        public LightFlash flashPrefab;
        public TelegraphRing telegraphPrefab;
        public LightningFx lightningPrefab;
        public SoulShard shardPrefab;
        public SoulWisp wispPrefab;
        public MageOrb orbPrefab;

        void Awake() => I = this;
    }
}
