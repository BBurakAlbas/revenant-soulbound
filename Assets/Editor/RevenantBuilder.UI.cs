using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Revenant.EditorTools
{
    public static partial class RevenantBuilder
    {
        static readonly Color Gold = new Color(1f, 0.84f, 0.55f);
        static readonly Color Bone = new Color(0.93f, 0.89f, 0.8f);
        static readonly Color Muted = new Color(0.72f, 0.69f, 0.66f);
        static readonly Color Dim = new Color(0f, 0f, 0f, 0.72f);

        // ================================================================ temel yapı taşları

        static Canvas MakeCanvas(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        static void MakeEventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        static RectTransform UIRect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static RectTransform UIStretch(string name, Transform parent, float inset = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        static Image UIImage(Transform target, Sprite sprite, Color color, bool sliced = false)
        {
            var img = target.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        static Text UIText(Transform parent, string name, string text, Font font, int size, Color color, TextAnchor align,
            Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 box, bool wrap = false)
        {
            var rt = UIRect(name, parent, anchor, pivot, pos, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.text = text;
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.supportRichText = true;
            t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.05f;
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        static Text CenterText(Transform parent, string name, string text, Font font, int size, Color color, Vector2 pos, Vector2 box, bool wrap = false)
            => UIText(parent, name, text, font, size, color, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, box, wrap);

        static Button UIButton(Kit kit, Transform parent, string name, string label, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, int fontSize = 30)
        {
            var rt = UIRect(name, parent, anchor, pivot, pos, size);
            var img = UIImage(rt, kit.button, Color.white, true);
            img.raycastTarget = true;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.35f, 1.2f, 0.95f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.8f, 0.75f, 0.7f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            colors.colorMultiplier = 1.4f;
            b.colors = colors;
            var nav = b.navigation;
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
            rt.gameObject.AddComponent<UIButtonFx>();
            CenterText(rt, "Label", label, kit.headerFont, fontSize, Bone, Vector2.zero, size);
            return b;
        }

        static Button CenterButton(Kit kit, Transform parent, string name, string label, Vector2 pos, Vector2 size, int fontSize = 30)
            => UIButton(kit, parent, name, label, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, fontSize);

        static void OnClick(Button b, UnityAction call) => UnityEventTools.AddPersistentListener(b.onClick, call);
        static void OnClick(Button b, UnityAction<int> call, int arg) => UnityEventTools.AddIntPersistentListener(b.onClick, call, arg);

        /// <summary>Tam ekran karartma + ortada çerçeveli panel. CanvasGroup karartma objesindedir.</summary>
        static RectTransform ModalPanel(Kit kit, Transform parent, string name, Vector2 size, out CanvasGroup group, float dim = 0.72f)
        {
            var overlay = UIStretch(name, parent);
            var bg = UIImage(overlay, kit.white, new Color(0f, 0f, 0f, dim));
            bg.raycastTarget = true;
            group = overlay.gameObject.AddComponent<CanvasGroup>();
            var frame = UIRect("Frame", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            UIImage(frame, kit.panel, Color.white, true);
            return frame;
        }

        static RectTransform Bar(Kit kit, Transform parent, string name, Vector2 pos, Vector2 size, Color color,
            out RectTransform fill, out Image fillImage, out RectTransform ghost)
        {
            var bg = UIRect(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size);
            UIImage(bg, kit.white, new Color(0f, 0f, 0f, 0.6f));
            var g = UIStretch("Ghost", bg, 2f);
            UIImage(g, kit.white, new Color(1f, 0.9f, 0.8f, 0.45f));
            ghost = g;
            var f = UIStretch("Fill", bg, 2f);
            fillImage = UIImage(f, kit.white, color);
            fill = f;
            return bg;
        }

        static Image Pip(Kit kit, Transform parent, string name, Vector2 pos, float size)
        {
            var rt = UIRect(name, parent, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            return UIImage(rt, kit.diamond, new Color(1f, 1f, 1f, 0.15f));
        }

        // ================================================================ oyun içi HUD

        static HUD BuildHud(Kit kit, Transform parentRoot, out CanvasGroup tutorialPanel, out Text tutTitle, out Text tutBody, out Text tutProgress)
        {
            var canvas = MakeCanvas("HUD Canvas", 10);
            canvas.transform.SetParent(parentRoot, false);
            var hud = canvas.gameObject.AddComponent<HUD>();
            hud.canvas = canvas;
            var root = canvas.transform;

            // --- sol üst: can, ruh, öfke, atılma, balta
            var stats = UIRect("Stats", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -28f), new Vector2(480f, 220f));
            hud.hpText = UIText(stats, "HpLabel", "CAN", kit.headerFont, 22, Bone, TextAnchor.LowerLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(430f, 26f));
            Bar(kit, stats, "HpBar", new Vector2(0f, -30f), new Vector2(430f, 20f), new Color(0.75f, 0.1f, 0.12f), out hud.hpFill, out _, out hud.hpGhost);
            hud.soulText = UIText(stats, "SoulLabel", "RUH", kit.headerFont, 20, new Color(0.8f, 0.95f, 0.95f), TextAnchor.LowerLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -56f), new Vector2(430f, 26f));
            var soulBar = Bar(kit, stats, "SoulBar", new Vector2(0f, -86f), new Vector2(430f, 12f), new Color(0.3f, 0.95f, 0.85f), out hud.soulFill, out hud.soulFillImage, out var soulGhost);
            soulGhost.gameObject.SetActive(false);
            var mark = UIRect("CostMark", soulBar, new Vector2(0.35f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(3f, 20f));
            UIImage(mark, kit.white, new Color(1f, 1f, 1f, 0.8f));
            hud.wrathText = UIText(stats, "WrathLabel", "ÖFKE", kit.headerFont, 20, new Color(1f, 0.85f, 0.6f), TextAnchor.LowerLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -102f), new Vector2(430f, 26f));
            Bar(kit, stats, "WrathBar", new Vector2(0f, -132f), new Vector2(430f, 12f), new Color(1f, 0.75f, 0.35f), out hud.wrathFill, out hud.wrathFillImage, out var wrathGhost);
            wrathGhost.gameObject.SetActive(false);

            UIText(stats, "DashLabel", "ATILMA", kit.headerFont, 18, Muted, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -150f), new Vector2(120f, 26f));
            hud.dashPips = new Image[4];
            for (int i = 0; i < 4; i++) hud.dashPips[i] = Pip(kit, stats, "DashPip" + i, new Vector2(118f + i * 24f, -163f), 18f);

            hud.bladeText = UIText(stats, "BladeLabel", "BALTA", kit.headerFont, 18, Muted, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -180f), new Vector2(240f, 26f));
            hud.chargePips = new Image[6];
            for (int i = 0; i < 6; i++) hud.chargePips[i] = Pip(kit, stats, "ChargePip" + i, new Vector2(270f + i * 24f, -193f), 16f);

            // --- üst orta: oda
            var top = UIRect("Room", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(900f, 120f));
            hud.roomTitle = UIText(top, "RoomTitle", "", kit.titleFont, 34, new Color(0.95f, 0.9f, 0.82f), TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(900f, 44f));
            hud.roomSub = UIText(top, "RoomSub", "", kit.bodyFont, 24, Muted, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(900f, 30f));
            hud.enemiesText = UIText(top, "Enemies", "", kit.bodyFont, 22, new Color(0.85f, 0.6f, 0.55f), TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -76f), new Vector2(900f, 30f));

            // --- sağ üst: skor, toz, kombo
            var right = UIRect("Score", root, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -22f), new Vector2(520f, 150f));
            hud.scoreText = UIText(right, "ScoreText", "0", kit.titleFont, 40, Gold, TextAnchor.UpperRight, new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(520f, 50f));
            hud.dustText = UIText(right, "Dust", "KEMİK TOZU 0", kit.headerFont, 20, new Color(1f, 0.85f, 0.6f), TextAnchor.UpperRight, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0f, -54f), new Vector2(520f, 28f));
            hud.comboText = UIText(right, "Combo", "", kit.titleFont, 28, new Color(1f, 0.5f, 0.3f), TextAnchor.UpperRight, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0f, -86f), new Vector2(520f, 40f));
            hud.comboGroup = hud.comboText.gameObject.AddComponent<CanvasGroup>();

            // --- boss barı
            var boss = UIRect("Boss", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 74f), new Vector2(900f, 70f));
            hud.bossGroup = boss.gameObject.AddComponent<CanvasGroup>();
            hud.bossName = UIText(boss, "BossName", "", kit.titleFont, 30, new Color(1f, 0.55f, 0.4f), TextAnchor.LowerCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(900f, 40f));
            Bar(kit, boss, "BossBar", new Vector2(0f, -44f), new Vector2(900f, 18f), new Color(0.8f, 0.2f, 0.1f), out hud.bossFill, out _, out var bossGhost);
            bossGhost.gameObject.SetActive(false);

            // --- orta başlık
            var banner = UIRect("Banner", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 190f), new Vector2(1600f, 220f));
            hud.bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
            hud.bannerTitle = CenterText(banner, "Title", "", kit.titleFont, 92, new Color(0.96f, 0.91f, 0.82f), new Vector2(0f, 40f), new Vector2(1600f, 130f));
            hud.bannerSub = CenterText(banner, "Sub", "", kit.bodyFont, 34, new Color(0.78f, 0.86f, 0.88f), new Vector2(0f, -50f), new Vector2(1600f, 50f));

            // --- sol alt: lütuf ikonları
            var boonRow = UIRect("Boons", root, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(36f, 70f), new Vector2(900f, 60f));
            hud.boonIcons = new BoonIcon[14];
            for (int i = 0; i < hud.boonIcons.Length; i++)
            {
                var slot = UIRect("Boon" + i, boonRow, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(i * 60f, 0f), new Vector2(54f, 54f));
                var icon = slot.gameObject.AddComponent<BoonIcon>();
                icon.frame = UIImage(slot, kit.diamond, Color.white);
                var fill = UIRect("Fill", slot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f));
                icon.fill = UIImage(fill, kit.diamond, Color.black);
                icon.glyph = CenterText(slot, "Glyph", "", kit.headerFont, 18, Color.white, Vector2.zero, new Vector2(54f, 54f));
                icon.stacks = UIText(slot, "Stacks", "", kit.headerFont, 16, Gold, TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(4f, -4f), new Vector2(30f, 20f));
                hud.boonIcons[i] = icon;
                slot.gameObject.SetActive(false);
            }

            // --- alt orta: kontrol ipucu
            var hint = UIRect("Hint", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(1800f, 36f));
            hud.hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            CenterText(hint, "HintText", "WASD Hareket   ·   SOL TIK Fırlat   ·   SAĞ TIK Geri Çağır   ·   SPACE Atıl   ·   E Ruh Sıçraması   ·   Q Ruh Fırtınası   ·   ESC Duraklat",
                kit.bodyFont, 22, new Color(0.8f, 0.8f, 0.8f, 0.85f), Vector2.zero, new Vector2(1800f, 36f));

            // --- eğitim yönerge paneli
            var tut = UIRect("TutorialPanel", root, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-36f, 60f), new Vector2(540f, 280f));
            UIImage(tut, kit.panel, Color.white, true);
            tutorialPanel = tut.gameObject.AddComponent<CanvasGroup>();
            tutorialPanel.alpha = 0f;
            tutTitle = UIText(tut, "StepTitle", "", kit.headerFont, 34, Gold, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(480f, 44f));
            tutBody = UIText(tut, "StepBody", "", kit.bodyFont, 27, Bone, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -76f), new Vector2(484f, 160f), true);
            tutProgress = UIText(tut, "Progress", "", kit.bodyFont, 20, Muted, TextAnchor.LowerLeft, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 18f), new Vector2(484f, 26f));

            // --- uçan yazı şablonu
            var popup = CenterText(root, "PopupTemplate", "", kit.titleFont, 30, Color.white, Vector2.zero, new Vector2(700f, 60f));
            hud.popupTemplate = popup;
            return hud;
        }

        // ================================================================ paneller

        static BoonSelectUI BuildBoonSelect(Kit kit, Transform canvas)
        {
            var overlay = UIStretch("BoonSelect", canvas);
            var bg = UIImage(overlay, kit.white, new Color(0f, 0f, 0f, 0.75f));
            bg.raycastTarget = true;
            var ui = overlay.gameObject.AddComponent<BoonSelectUI>();
            ui.group = overlay.gameObject.AddComponent<CanvasGroup>();
            ui.title = CenterText(overlay, "Title", "BİR LÜTUF SEÇ", kit.titleFont, 66, Gold, new Vector2(0f, 360f), new Vector2(1600f, 90f));
            CenterText(overlay, "Sub", "Lütuflar bu koşu boyunca seninle kalır.   1 · 2 · 3", kit.bodyFont, 28, Muted, new Vector2(0f, 300f), new Vector2(1600f, 40f));

            ui.cards = new BoonCard[3];
            for (int i = 0; i < 3; i++)
            {
                var b = CenterButton(kit, overlay, "Card" + i, "", new Vector2(-480f + i * 480f, -40f), new Vector2(420f, 560f));
                Object.DestroyImmediate(b.transform.Find("Label").gameObject);
                var frameImg = b.GetComponent<Image>();
                frameImg.sprite = kit.panel;
                var card = b.gameObject.AddComponent<BoonCard>();
                card.frame = frameImg;
                var glow = UIRect("Glow", b.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(420f, 420f));
                card.glow = UIImage(glow, kit.glowSprite, new Color(1f, 1f, 1f, 0.2f));
                var icon = UIRect("Icon", b.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(150f, 150f));
                UIImage(icon, kit.diamond, new Color(1f, 1f, 1f, 0.9f));
                var iconFill = UIRect("Fill", icon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130f, 130f));
                card.iconFill = UIImage(iconFill, kit.diamond, Color.black);
                card.glyphText = CenterText(icon, "Glyph", "", kit.headerFont, 46, Color.white, Vector2.zero, new Vector2(150f, 150f));
                card.nameText = CenterText(b.transform, "Name", "", kit.headerFont, 32, Bone, new Vector2(0f, 40f), new Vector2(390f, 50f));
                card.rarityText = CenterText(b.transform, "Rarity", "", kit.headerFont, 20, Muted, new Vector2(0f, 2f), new Vector2(390f, 30f));
                card.descText = UIText(b.transform, "Desc", "", kit.bodyFont, 27, new Color(0.88f, 0.86f, 0.82f), TextAnchor.UpperCenter,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(360f, 190f), true);
                card.stackText = CenterText(b.transform, "Stack", "", kit.bodyFont, 22, Muted, new Vector2(0f, -240f), new Vector2(390f, 30f));
                card.keyText = UIText(b.transform, "Key", "", kit.headerFont, 28, Gold, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -16f), new Vector2(40f, 40f));
                ui.cards[i] = card;
                OnClick(b, ui.Pick, i);
            }
            return ui;
        }

        static TutorialPages BuildTutorialPages(Kit kit, Transform canvas)
        {
            var frame = ModalPanel(kit, canvas, "HowToPlay", new Vector2(1440f, 820f), out var group);
            var pages = frame.parent.gameObject.AddComponent<TutorialPages>();
            pages.group = group;
            pages.pages = TutorialPageData(kit);

            var imgFrame = UIRect("ImageFrame", frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-400f, 20f), new Vector2(520f, 520f));
            UIImage(imgFrame, kit.panel, Color.white, true);
            var img = UIRect("Image", imgFrame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(496f, 496f));
            pages.image = UIImage(img, null, Color.white);
            pages.image.preserveAspect = true;
            pages.imageFrame = imgFrame.gameObject;

            pages.titleText = UIText(frame, "Title", "", kit.titleFont, 54, Gold, TextAnchor.UpperLeft, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(-110f, 330f), new Vector2(780f, 70f));
            pages.bodyText = UIText(frame, "Body", "", kit.bodyFont, 30, Bone, TextAnchor.UpperLeft, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(-110f, 240f), new Vector2(790f, 520f), true);
            pages.pageText = CenterText(frame, "Page", "", kit.headerFont, 24, Muted, new Vector2(0f, -360f), new Vector2(300f, 40f));
            OnClick(CenterButton(kit, frame, "Prev", "GERİ", new Vector2(-260f, -360f), new Vector2(220f, 60f), 26), pages.Prev);
            OnClick(CenterButton(kit, frame, "Next", "İLERİ", new Vector2(260f, -360f), new Vector2(220f, 60f), 26), pages.Next);
            OnClick(CenterButton(kit, frame, "Close", "KAPAT", new Vector2(600f, 360f), new Vector2(180f, 54f), 22), pages.Close);
            return pages;
        }

        static SettingsPanel BuildSettings(Kit kit, Transform canvas)
        {
            var frame = ModalPanel(kit, canvas, "Settings", new Vector2(920f, 760f), out var group);
            var s = frame.parent.gameObject.AddComponent<SettingsPanel>();
            s.group = group;
            CenterText(frame, "Title", "AYARLAR", kit.titleFont, 60, Gold, new Vector2(0f, 300f), new Vector2(800f, 80f));

            s.master = SliderRow(kit, frame, "Master", "ANA SES", 180f);
            s.music = SliderRow(kit, frame, "Music", "MÜZİK", 100f);
            s.sfx = SliderRow(kit, frame, "Sfx", "EFEKTLER", 20f);
            s.shake = ToggleRow(kit, frame, "Shake", "EKRAN SARSINTISI", -70f);
            s.fullscreen = ToggleRow(kit, frame, "Fullscreen", "TAM EKRAN", -140f);
            UnityEventTools.AddPersistentListener(s.master.onValueChanged, s.SetMaster);
            UnityEventTools.AddPersistentListener(s.music.onValueChanged, s.SetMusic);
            UnityEventTools.AddPersistentListener(s.sfx.onValueChanged, s.SetSfx);
            UnityEventTools.AddPersistentListener(s.shake.onValueChanged, s.SetShake);
            UnityEventTools.AddPersistentListener(s.fullscreen.onValueChanged, s.SetFullscreen);

            var reset = CenterButton(kit, frame, "Reset", "İLERLEMEYİ SIFIRLA", new Vector2(0f, -240f), new Vector2(420f, 56f), 22);
            s.resetLabel = reset.transform.Find("Label").GetComponent<Text>();
            s.resetLabel.color = new Color(1f, 0.6f, 0.5f);
            OnClick(reset, s.ResetProgress);
            OnClick(CenterButton(kit, frame, "Close", "KAPAT", new Vector2(0f, -320f), new Vector2(260f, 60f), 26), s.Close);
            return s;
        }

        static Slider SliderRow(Kit kit, Transform parent, string name, string label, float y)
        {
            UIText(parent, name + "Label", label, kit.headerFont, 26, Bone, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-380f, y), new Vector2(300f, 40f));
            var root = UIRect(name + "Slider", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(150f, y), new Vector2(420f, 24f));
            var bg = UIStretch("Background", root);
            UIImage(bg, kit.white, new Color(0f, 0f, 0f, 0.6f));
            var fillArea = UIStretch("Fill Area", root, 3f);
            var fill = UIStretch("Fill", fillArea);
            var fillImg = UIImage(fill, kit.white, new Color(0.35f, 0.9f, 0.95f));
            var handleArea = UIStretch("Handle Slide Area", root);
            handleArea.offsetMin = new Vector2(10f, 0f);
            handleArea.offsetMax = new Vector2(-10f, 0f);
            var handle = UIRect("Handle", handleArea, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 36f));
            var handleImg = UIImage(handle, kit.diamond, Gold);
            handleImg.raycastTarget = true;
            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImg;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.8f;
            var nav = slider.navigation;
            nav.mode = Navigation.Mode.None;
            slider.navigation = nav;
            fillImg.raycastTarget = false;
            bg.GetComponent<Image>().raycastTarget = true;
            return slider;
        }

        static Toggle ToggleRow(Kit kit, Transform parent, string name, string label, float y)
        {
            UIText(parent, name + "Label", label, kit.headerFont, 26, Bone, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-380f, y), new Vector2(400f, 40f));
            var root = UIRect(name + "Toggle", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(330f, y), new Vector2(44f, 44f));
            var bg = UIImage(root, kit.button, Color.white, true);
            bg.raycastTarget = true;
            var check = UIRect("Checkmark", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f));
            var checkImg = UIImage(check, kit.diamond, Gold);
            var toggle = root.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = bg;
            toggle.graphic = checkImg;
            toggle.isOn = true;
            var nav = toggle.navigation;
            nav.mode = Navigation.Mode.None;
            toggle.navigation = nav;
            root.gameObject.AddComponent<UIButtonFx>();
            return toggle;
        }

        static PauseMenu BuildPauseMenu(Kit kit, Transform canvas, TutorialPages pages, SettingsPanel settings)
        {
            var frame = ModalPanel(kit, canvas, "Pause", new Vector2(1400f, 800f), out var group);
            var pause = frame.parent.gameObject.AddComponent<PauseMenu>();
            pause.group = group;
            pause.howToPlay = pages;
            pause.settings = settings;
            CenterText(frame, "Title", "DURAKLATILDI", kit.titleFont, 64, Gold, new Vector2(0f, 320f), new Vector2(1200f, 90f));

            string[] labels = { "DEVAM", "NASIL OYNANIR", "AYARLAR", "ANA MENÜ", "MASAÜSTÜNE ÇIK" };
            UnityAction[] calls = { pause.Resume, pause.OpenHowToPlay, pause.OpenSettings, pause.MainMenu, pause.Quit };
            for (int i = 0; i < labels.Length; i++)
                OnClick(CenterButton(kit, frame, "Btn_" + i, labels[i], new Vector2(-440f, 170f - i * 86f), new Vector2(400f, 66f), 26), calls[i]);

            UIText(frame, "StatsTitle", "KOŞU", kit.headerFont, 30, Gold, TextAnchor.UpperLeft, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(-160f, 230f), new Vector2(360f, 40f));
            pause.statsText = UIText(frame, "Stats", "", kit.bodyFont, 28, Bone, TextAnchor.UpperLeft, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(-160f, 180f), new Vector2(330f, 300f), true);
            UIText(frame, "BoonsTitle", "LÜTUFLAR", kit.headerFont, 30, Gold, TextAnchor.UpperLeft, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(210f, 230f), new Vector2(460f, 40f));
            pause.boonsText = UIText(frame, "Boons", "", kit.bodyFont, 24, Bone, TextAnchor.UpperLeft, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(210f, 180f), new Vector2(470f, 520f), true);
            pause.boonsText.verticalOverflow = VerticalWrapMode.Truncate;
            return pause;
        }

        static EndScreen BuildEndScreen(Kit kit, Transform canvas, GameManager gm)
        {
            var overlay = UIStretch("EndScreen", canvas);
            var bg = UIImage(overlay, kit.white, new Color(0f, 0f, 0f, 0.8f));
            bg.raycastTarget = true;
            var end = overlay.gameObject.AddComponent<EndScreen>();
            end.group = overlay.gameObject.AddComponent<CanvasGroup>();
            end.title = CenterText(overlay, "Title", "", kit.titleFont, 120, Gold, new Vector2(0f, 270f), new Vector2(1600f, 160f));
            end.subtitle = CenterText(overlay, "Sub", "", kit.bodyFont, 34, Muted, new Vector2(0f, 170f), new Vector2(1500f, 50f), true);
            end.stats = CenterText(overlay, "Stats", "", kit.bodyFont, 34, Bone, new Vector2(0f, -10f), new Vector2(1200f, 300f), true);
            OnClick(CenterButton(kit, overlay, "Retry", "TEKRAR DENE", new Vector2(-230f, -260f), new Vector2(400f, 70f), 28), end.Retry);
            OnClick(CenterButton(kit, overlay, "Menu", "ANA MENÜ", new Vector2(230f, -260f), new Vector2(400f, 70f), 28), end.Menu);
            return end;
        }

        static ScreenFader BuildFader(Kit kit, Transform parentRoot)
        {
            var canvas = MakeCanvas("Fader Canvas", 100);
            canvas.transform.SetParent(parentRoot, false);
            var black = UIStretch("Black", canvas.transform);
            var img = UIImage(black, kit.white, Color.black);
            img.raycastTarget = true;
            var fader = canvas.gameObject.AddComponent<ScreenFader>();
            fader.group = black.gameObject.AddComponent<CanvasGroup>();
            fader.group.alpha = 0f;
            fader.group.blocksRaycasts = false;
            return fader;
        }

        // ================================================================ ana menü arayüzü

        static MainMenu BuildMainMenuUi(Kit kit, Transform parentRoot)
        {
            var canvas = MakeCanvas("Menu Canvas", 10);
            canvas.transform.SetParent(parentRoot, false);
            var root = canvas.transform;
            var menu = canvas.gameObject.AddComponent<MainMenu>();

            var left = UIRect("Main", root, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(110f, 0f), new Vector2(700f, 1000f));
            menu.mainGroup = left.gameObject.AddComponent<CanvasGroup>();
            var shade = UIRect("Shade", root, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(900f, 1400f));
            UIImage(shade, kit.glowSprite, new Color(0f, 0f, 0f, 0.75f));
            shade.SetAsFirstSibling();

            UIText(left, "Title", "REVENANT", kit.titleFont, 120, new Color(0.95f, 0.92f, 0.85f), TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 330f), new Vector2(900f, 150f));
            UIText(left, "Subtitle", "SOULBOUND  ·  Ruh Baltasının Laneti", kit.bodyFont, 38, new Color(0.45f, 0.9f, 0.95f), TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 240f), new Vector2(700f, 50f));

            string[] labels = { "YOLCULUĞA BAŞLA", "EĞİTİM", "NASIL OYNANIR", "ATALARIN SUNAĞI", "AYARLAR", "EMEĞİ GEÇENLER", "ÇIKIŞ" };
            UnityAction[] calls = { menu.StartRun, menu.StartTutorial, menu.OpenHowToPlay, menu.OpenShop, menu.OpenSettings, menu.OpenCredits, menu.Quit };
            for (int i = 0; i < labels.Length; i++)
            {
                var b = UIButton(kit, left, "Btn_" + i, labels[i], new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 130f - i * 80f), new Vector2(460f, 64f), 28);
                OnClick(b, calls[i]);
                if (i == 1)
                {
                    var badge = UIRect("Badge", b.transform, new Vector2(1f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(240f, 36f));
                    UIText(badge, "Text", "İlk kez mi? Buradan başla", kit.bodyFont, 22, new Color(0.45f, 0.95f, 0.85f), TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(300f, 36f));
                    menu.tutorialBadge = badge.gameObject;
                }
            }
            menu.statsText = UIText(left, "Stats", "", kit.bodyFont, 26, Muted, TextAnchor.LowerLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(0f, -470f), new Vector2(600f, 120f));
            menu.dustText = UIText(root, "Dust", "", kit.headerFont, 28, new Color(1f, 0.85f, 0.6f), TextAnchor.UpperRight, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -30f), new Vector2(600f, 40f));

            menu.howToPlay = BuildTutorialPages(kit, root);
            menu.settings = BuildSettings(kit, root);
            menu.shop = BuildShop(kit, root, menu);
            menu.credits = BuildCredits(kit, root);
            return menu;
        }

        static MetaShopUI BuildShop(Kit kit, Transform canvas, MainMenu menu)
        {
            var frame = ModalPanel(kit, canvas, "Shop", new Vector2(1360f, 900f), out var group);
            var shop = frame.parent.gameObject.AddComponent<MetaShopUI>();
            shop.group = group;
            shop.menu = menu;
            CenterText(frame, "Title", "ATALARIN SUNAĞI", kit.titleFont, 60, Gold, new Vector2(0f, 380f), new Vector2(1200f, 80f));
            CenterText(frame, "Sub", "Kemik tozu ölümden sonra da kalır. Atalarına sun, kalıcı olarak güçlen.", kit.bodyFont, 28, Muted, new Vector2(0f, 320f), new Vector2(1200f, 40f));
            shop.dustText = CenterText(frame, "Dust", "", kit.headerFont, 30, new Color(1f, 0.85f, 0.6f), new Vector2(0f, 272f), new Vector2(800f, 40f));

            shop.rows = new MetaRow[MetaUpgrades.All.Length];
            for (int i = 0; i < MetaUpgrades.All.Length; i++)
            {
                var info = MetaUpgrades.All[i];
                var rowRt = UIRect("Row_" + info.id, frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 190f - i * 100f), new Vector2(1240f, 90f));
                UIImage(rowRt, kit.button, new Color(1f, 1f, 1f, 0.55f), true);
                var row = rowRt.gameObject.AddComponent<MetaRow>();
                row.id = info.id;
                row.nameText = UIText(rowRt, "Name", info.name, kit.headerFont, 28, Bone, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 16f), new Vector2(520f, 36f));
                row.descText = UIText(rowRt, "Desc", info.description, kit.bodyFont, 24, Muted, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, -18f), new Vector2(620f, 32f));
                row.pips = new Image[5];
                for (int p = 0; p < 5; p++)
                {
                    var pip = UIRect("Pip" + p, rowRt, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(720f + p * 30f, 0f), new Vector2(22f, 22f));
                    row.pips[p] = UIImage(pip, kit.diamond, new Color(1f, 1f, 1f, 0.15f));
                }
                row.costText = UIText(rowRt, "Cost", "", kit.headerFont, 24, new Color(1f, 0.85f, 0.6f), TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-210f, 0f), new Vector2(220f, 40f));
                row.buyButton = UIButton(kit, rowRt, "Buy", "AL", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(160f, 58f), 26);
                OnClick(row.buyButton, shop.Buy, i);
                shop.rows[i] = row;
            }
            OnClick(CenterButton(kit, frame, "Close", "KAPAT", new Vector2(0f, -400f), new Vector2(260f, 60f), 26), shop.Close);
            return shop;
        }

        static UIPanel BuildCredits(Kit kit, Transform canvas)
        {
            var frame = ModalPanel(kit, canvas, "Credits", new Vector2(1200f, 920f), out var group);
            var panel = frame.parent.gameObject.AddComponent<UIPanel>();
            panel.group = group;
            CenterText(frame, "Text", CreditsText, kit.bodyFont, 25, Bone, new Vector2(0f, 30f), new Vector2(1100f, 800f), true);
            OnClick(CenterButton(kit, frame, "Close", "KAPAT", new Vector2(0f, -410f), new Vector2(260f, 60f), 26), panel.Close);
            return panel;
        }
    }
}
