using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Revenant
{
    /// <summary>
    /// Etkileşimli eğitim: Eğitim Mahzeni'nde adım adım her yeteneği denetir.
    /// Oyuncu ve kuklaların olaylarını dinler; Tab ile adım atlanabilir.
    /// </summary>
    public class TutorialDirector : MonoBehaviour
    {
        public CanvasGroup panel;
        public Text stepTitle;
        public Text stepBody;
        public Text progressText;
        public DummyEnemy[] dummies;
        public DummyEnemy shieldDummy;

        struct Step
        {
            public string title;
            public string body;
            public Step(string t, string b) { title = t; body = b; }
        }

        static readonly Step[] Steps =
        {
            new Step("HAREKET", "<b>WASD</b> ile mahzende dolaş. Karakter her zaman farenin olduğu yöne bakar."),
            new Step("FIRLAT", "Fareyle nişan al ve <b>SOL TIK</b> ile baltayı fırlat. Kesikli çizgi, baltanın sekeceği yolu gösterir."),
            new Step("GERİ ÇAĞIR", "<b>SAĞ TIK</b> ile baltayı geri çağır. Dönerken yolundaki her şeyi keser ve ruhları toplar."),
            new Step("İLK KAN", "Bir kuklaya baltayla vur: ya atarken ya da geri çağırırken."),
            new Step("RİKOŞE", "Baltayı önce bir <b>duvardan sektirip</b> sonra kuklaya vur. Her sekme baltayı şarj eder: daha çok hasar, daha parlak ışık."),
            new Step("KALKAN", "Kalkanlı kukla önden gelen baltayı sektirir. Duvardan sektirerek ya da arkasına atıp geri çağırarak <b>arkadan</b> vur."),
            new Step("ATILMA", "<b>SPACE</b> ile atıl. Atılırken hasar almazsın."),
            new Step("RUH SIÇRAMASI", "Baltayı uzağa at, sonra <b>E</b> ile baltanın yanına ışınlan. Varışta şok dalgası çıkar. 35 ruh harcar."),
            new Step("KUSURSUZ YAKALAYIŞ", "Geri çağırdığın balta eline dönerken <b>tam zamanında SOL TIK</b>: anında şarjlı yeniden fırlatılır."),
            new Step("RUH FIRTINASI", "Vuruşlar öfke barını doldurur. Bar doldu: <b>Q</b> ile baltayı etrafında döndür."),
            new Step("HAZIRSIN", "Kapıdan geç ve ilk koşuna başla. İyi avlar, hortlak.")
        };

        PlayerController player;
        Room room;
        int step = -1;
        float moveTime;
        bool advancing, active;

        public void Begin(Room tutorialRoom)
        {
            room = tutorialRoom;
            player = GameManager.I.player;
            player.ActionPerformed += OnAction;
            foreach (var d in dummies) if (d != null) d.Hit += OnDummyHit;
            panel.alpha = 1f;
            active = true;
            ShowStep(0);
        }

        void OnDestroy()
        {
            if (player != null) player.ActionPerformed -= OnAction;
            if (dummies != null) foreach (var d in dummies) if (d != null) d.Hit -= OnDummyHit;
        }

        void ShowStep(int i)
        {
            step = i;
            advancing = false;
            var s = Steps[i];
            stepTitle.text = s.title;
            stepBody.text = s.body;
            progressText.text = i < Steps.Length - 1 ? $"Adım {i + 1} / {Steps.Length - 1}    <size=18>Tab: adımı geç</size>" : "";
            if (s.title == "RUH SIÇRAMASI") player.AddSoul(100f);
            if (s.title == "RUH FIRTINASI") player.AddWrath(100f, true);
            if (i == Steps.Length - 1)
            {
                room.portals[0].Open(RewardType.Exit, false);
                if (room.portals.Length > 1) room.portals[1].Close();
            }
        }

        void Update()
        {
            if (!active || step < 0 || step >= Steps.Length - 1) return;
            var kb = Keyboard.current;
            if (kb != null && kb.tabKey.wasPressedThisFrame) Complete();
        }

        void OnAction(string action)
        {
            if (!active) return;
            switch (Steps[step].title)
            {
                case "HAREKET":
                    if (action == "move")
                    {
                        moveTime += Time.deltaTime;
                        if (moveTime > 1.5f) Complete();
                    }
                    break;
                case "FIRLAT": if (action == "throw") Complete(); break;
                case "GERİ ÇAĞIR": if (action == "catch") Complete(); break;
                case "ATILMA": if (action == "dash") Complete(); break;
                case "RUH SIÇRAMASI": if (action == "teleport") Complete(); break;
                case "KUSURSUZ YAKALAYIŞ": if (action == "perfect") Complete(); break;
                case "RUH FIRTINASI": if (action == "storm") Complete(); break;
            }
        }

        void OnDummyHit(DummyEnemy dummy, BladeHit hit, BladeHitResult result)
        {
            if (!active || step < 0) return;
            switch (Steps[step].title)
            {
                case "İLK KAN":
                    if (hit.IsBlade && result != BladeHitResult.Blocked) Complete();
                    break;
                case "RİKOŞE":
                    if (hit.source == HitSource.Blade && hit.charge >= 1 && result != BladeHitResult.Blocked) Complete();
                    break;
                case "KALKAN":
                    if (dummy == shieldDummy && hit.IsBlade && result != BladeHitResult.Blocked) Complete();
                    break;
            }
        }

        void Complete()
        {
            if (advancing || step >= Steps.Length - 1) return;
            advancing = true;
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.boonClips, 0.7f, 1.2f);
            HUD.I?.Popup(player.transform.position + Vector3.up * 2.8f, "TAMAM", new Color(0.5f, 1f, 0.6f), 32);
            StartCoroutine(Next());
        }

        IEnumerator Next()
        {
            yield return new WaitForSeconds(0.9f);
            ShowStep(step + 1);
        }
    }
}
