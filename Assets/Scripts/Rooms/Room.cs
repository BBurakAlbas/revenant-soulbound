using UnityEngine;

namespace Revenant
{
    public enum Biome { Tutorial, Crypt, Graveyard, Throne }

    /// <summary>
    /// Bir oda (seviye). Sahnede her oda ayrı bir kök objedir: zemin, duvarlar, engeller, ışıklar,
    /// doğma noktaları, çıkış portalları ve kendi NavMesh'i onun çocuklarıdır.
    /// </summary>
    public class Room : MonoBehaviour
    {
        [Header("Kimlik")]
        public string displayName = "Oda";
        public Biome biome = Biome.Crypt;

        [Header("Noktalar")]
        public Transform playerStart;
        public Transform bossSpawn;
        public Transform[] spawnPoints;
        public RewardPortal[] portals;

        [Header("Atmosfer")]
        public Color ambientSky = new Color(0.16f, 0.17f, 0.26f);
        public Color ambientEquator = new Color(0.09f, 0.08f, 0.12f);
        public Color ambientGround = new Color(0.04f, 0.035f, 0.05f);
        public Color fogColor = new Color(0.025f, 0.022f, 0.04f);
        public float fogDensity = 0.018f;
        public Color moonColor = new Color(0.5f, 0.58f, 0.95f);
        public float moonIntensity = 0.55f;

        Breakable[] breakables;
        SpikeTrap[] traps;

        void Awake()
        {
            breakables = GetComponentsInChildren<Breakable>(true);
            traps = GetComponentsInChildren<SpikeTrap>(true);
        }

        /// <summary>Odaya girerken sis/ortam ışığı/ay ışığını bu odanınkine çevir.</summary>
        public void ApplyAtmosphere(Light moon, Camera cam)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.ambientEquatorColor = ambientEquator;
            RenderSettings.ambientGroundColor = ambientGround;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            if (moon != null)
            {
                moon.color = moonColor;
                moon.intensity = moonIntensity;
            }
            if (cam != null) cam.backgroundColor = fogColor;
        }

        public void ResetRoom()
        {
            if (breakables != null) foreach (var b in breakables) b.Restore();
            if (traps != null) foreach (var t in traps) t.SetArmed(false);
            CloseExits();
        }

        public void SetTrapsArmed(bool armed)
        {
            if (traps != null) foreach (var t in traps) t.SetArmed(armed);
        }

        public void CloseExits()
        {
            if (portals == null) return;
            foreach (var p in portals) if (p != null) p.Close();
        }

        public Vector3 SpawnPointAwayFrom(Vector3 avoid, float minDistance)
        {
            if (spawnPoints == null || spawnPoints.Length == 0) return transform.position;
            for (int tries = 0; tries < 12; tries++)
            {
                var p = spawnPoints[Random.Range(0, spawnPoints.Length)].position;
                Vector3 d = p - avoid;
                d.y = 0f;
                if (d.magnitude >= minDistance) return p;
            }
            return spawnPoints[Random.Range(0, spawnPoints.Length)].position;
        }
    }
}
