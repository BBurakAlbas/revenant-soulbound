using UnityEngine;

namespace Revenant
{
    public enum BladeHitResult { Ignored, Hit, Killed, Blocked }

    /// <summary>Hasarın kaynağı: lütuf zincirlerinin birbirini sonsuza kadar tetiklememesi için ayrılır.</summary>
    public enum HitSource { Blade, Recall, Storm, Shockwave, Lightning, Shard, Nova, Burn, Explosion, Dash, Trap }

    public struct BladeHit
    {
        public int damage;
        public int charge;          // duvardan sekme sayısı
        public Vector3 direction;   // vuruş yönü
        public Vector3 point;
        public HitSource source;
        public bool unblockable;    // kalkanı yok sayar (şok dalgası, patlama...)

        public bool IsRecall => source == HitSource.Recall;
        public bool IsBlade => source == HitSource.Blade || source == HitSource.Recall || source == HitSource.Storm;
    }

    /// <summary>Kılıcın vurabildiği her şey: düşmanlar, büyü küreleri, kırılabilir objeler.</summary>
    public interface IBladeTarget
    {
        bool IsAlive { get; }
        Vector3 BlockNormal { get; }
        BladeHitResult OnBladeHit(BladeHit hit);
    }
}
