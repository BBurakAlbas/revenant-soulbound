using UnityEngine;

namespace Revenant
{
    /// <summary>Projede kullanılan fizik katmanları. Builder bu isimleri TagManager'a yazar.</summary>
    public static class Layers
    {
        public const string EnvironmentName = "Environment";
        public const string EnemyName = "Enemy";
        public const string BladeName = "Blade";
        public const string PlayerName = "Player";
        public const string FloorName = "Floor";

        public static int Environment => LayerMask.NameToLayer(EnvironmentName);
        public static int Enemy => LayerMask.NameToLayer(EnemyName);
        public static int Blade => LayerMask.NameToLayer(BladeName);
        public static int Player => LayerMask.NameToLayer(PlayerName);
        public static int Floor => LayerMask.NameToLayer(FloorName);

        public static int EnvironmentMask => LayerMask.GetMask(EnvironmentName);
        public static int EnemyMask => LayerMask.GetMask(EnemyName);

        /// <summary>Kılıç yalnızca duvar/engel katmanıyla fiziksel çarpışır; düşmanları sorgu ile deler.</summary>
        public static void ConfigureCollisions()
        {
            int blade = Blade;
            int env = Environment;
            if (blade < 0 || env < 0) return;
            for (int i = 0; i < 32; i++)
                Physics.IgnoreLayerCollision(blade, i, i != env);
        }
    }
}
