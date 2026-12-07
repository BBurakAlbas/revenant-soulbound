using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Revenant.Tests
{
    /// <summary>
    /// Sahneyi açar, ilk dalgayı bekler, kılıcı fırlatıp geri çağırır, sekme ve ruh sıçramasını dener.
    /// REVENANT_SHOT_DIR ortam değişkeni verilirse oyun içinden ekran görüntüleri kaydeder.
    /// </summary>
    public class RevenantSmokeTest
    {
        static string ShotDir => System.Environment.GetEnvironmentVariable("REVENANT_SHOT_DIR");

        [UnityTest, Timeout(180000)]
        public IEnumerator CoreLoopWorks()
        {
            yield return SceneManager.LoadSceneAsync("Revenant", LoadSceneMode.Single);
            yield return null;

            var gm = Object.FindFirstObjectByType<GameManager>();
            Assert.IsNotNull(gm, "GameManager yok");
            var player = gm.player;
            var blade = gm.blade;
            Assert.AreEqual(BladeState.Held, blade.State, "kılıç başta elde olmalı");

            yield return Wait(1.5f);
            Shot("01_intro");
            yield return Wait(6f);
            Assert.Greater(AliveEnemies(), 0, "ilk dalga doğmadı");
            Shot("02_wave1");

            // Sekme: sağ duvara at, şarjın arttığını gör.
            player.ThrowAt(player.transform.position + Vector3.right * 20f);
            Assert.AreEqual(BladeState.Flying, blade.State);
            float t = 0f;
            while (blade.Charge == 0 && blade.State == BladeState.Flying && t < 2f) { t += Time.deltaTime; yield return null; }
            Assert.Greater(blade.Charge, 0, "kılıç duvardan sekmedi");
            Shot("03_ricochet");
            yield return WaitForHeld(blade, player);

            // Düşmanlara at-geri çağır döngüsü.
            int killsBefore = gm.Kills;
            for (int i = 0; i < 14 && !player.IsDead && AliveEnemies() > 0; i++)
            {
                var target = Nearest(gm, player.transform.position);
                if (target == null) break;
                player.ThrowAt(target.transform.position);
                yield return Wait(0.35f);
                if (i == 2) Shot("04_flight");
                yield return Wait(0.35f);
                player.RecallBlade();
                if (i == 3) { yield return Wait(0.1f); Shot("05_recall"); }
                yield return WaitForHeld(blade, player);
            }
            Assert.Greater(gm.Kills, killsBefore, "kılıç hiçbir şey öldürmedi");

            // Ruh sıçraması: kılıcı fırlat, saplanınca ışınlan.
            if (!player.IsDead)
            {
                player.AddSoul(100f);
                Vector3 before = player.transform.position;
                player.ThrowAt(before + Vector3.forward * 10f + Vector3.left * 2f);
                t = 0f;
                while (blade.State != BladeState.Stuck && t < 3f) { t += Time.deltaTime; yield return null; }
                Assert.AreEqual(BladeState.Stuck, blade.State, "kılıç yere saplanmadı");
                Shot("06_stuck");
                Assert.IsTrue(player.TryTeleport(), "ruh sıçraması başarısız");
                Assert.AreEqual(BladeState.Held, blade.State);
                Assert.Greater(Vector3.Distance(before, player.transform.position), 2f, "oyuncu ışınlanmadı");
                yield return Wait(0.1f);
                Shot("07_teleport");
            }
            yield return Wait(1f);
            Shot("08_end");
            Debug.Log($"[Revenant] Test bitti: skor {gm.Score}, öldürme {gm.Kills}, can {player.Health}");
        }

        static IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        static IEnumerator WaitForHeld(SoulBlade blade, PlayerController player)
        {
            float t = 0f;
            while (blade.State != BladeState.Held && t < 4f)
            {
                if (blade.State == BladeState.Stuck || blade.State == BladeState.Flying) player.RecallBlade();
                t += Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(BladeState.Held, blade.State, "kılıç ele dönmedi");
        }

        static int AliveEnemies()
        {
            int n = 0;
            foreach (var e in Enemy.Active) if (e.IsAlive) n++;
            return n;
        }

        static Enemy Nearest(GameManager gm, Vector3 from)
        {
            Enemy best = null;
            float bestD = float.MaxValue;
            foreach (var e in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                if (!e.IsAlive) continue;
                float d = (e.transform.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }

        static void Shot(string name)
        {
            string dir = ShotDir;
            if (string.IsNullOrEmpty(dir)) return;
            Directory.CreateDirectory(dir);
            var cam = Camera.main;
            if (cam == null) return;
            const int w = 1600, h = 900;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;

            var canvas = HUD.I != null ? HUD.I.Canvas : null;
            var mode = RenderMode.ScreenSpaceOverlay;
            if (canvas != null)
            {
                mode = canvas.renderMode;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                Canvas.ForceUpdateCanvases();
            }

            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());

            cam.targetTexture = null;
            RenderTexture.active = null;
            rt.Release();
            Object.Destroy(tex);
            if (canvas != null) canvas.renderMode = mode;
        }
    }
}
