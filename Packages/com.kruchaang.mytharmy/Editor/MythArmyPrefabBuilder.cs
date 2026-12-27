using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MythArmy
{
    public static class MythArmyPrefabBuilder
    {
        const string Root = "Packages/com.kruchaang.mytharmy/Content";
        const string RowPath = Root + "/UnitRow.prefab";
        const string EntryPath = Root + "/MythArmyEntry.prefab";
        const string QuestionPanelPath = Root + "/QuestionPanel.prefab";
        const string AppPath = Root + "/MythArmyApp.prefab";
        const string ConfigPath = Root + "/MythArmyConfig.asset";
        const string MaterialPath = Root + "/MythArmyBatch.mat";
        const string ArtPath = Root + "/Art";
        const string UiPath = Root + "/UI";
        const float Column = 1080f;

        static readonly string[] UnitSprites =
        {
            "guard", "archer", "twin_blades", "spear_thrower", "net_caster", "blowgun_hunter", "war_drummer", "rocketeer"
        };

        static readonly Color Gold = new Color(0.86f, 0.60f, 0.10f, 1f);
        static readonly Color GoldSoft = new Color(0.86f, 0.60f, 0.10f, 0.22f);

        static Sprite rounded;
        static Sprite pixel;
        static Sprite lockSprite;
        static Sprite starSprite;
        static Sprite hutSprite;
        static Sprite[] units;

        [MenuItem("MythArmy/Rebuild Prefabs")]
        public static void Build()
        {
            LoadSprites();
            var row = BuildRow();
            BuildEntry(row);
            BuildQuestionPanel();
            BuildApp();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static void LoadSprites()
        {
            Directory.CreateDirectory(UiPath);
            rounded = EnsureSprite("RoundedRect", 128, true, DrawRounded);
            pixel = EnsureSprite("UiPixel", 4, false, DrawPixel);
            lockSprite = EnsureSprite("Lock", 64, false, DrawLock);
            starSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtPath}/UI/star.svg");
            hutSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtPath}/World/school_hut.svg");
            units = new Sprite[UnitSprites.Length];
            for (var i = 0; i < units.Length; i++)
            {
                units[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtPath}/Units/{UnitSprites[i]}.svg");
            }
        }

        delegate Color32 Painter(int x, int y, int size);

        static Sprite EnsureSprite(string name, int size, bool sliced, Painter paint)
        {
            var path = $"{UiPath}/{name}.png";
            if (!File.Exists(path))
            {
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color32[size * size];
                for (var y = 0; y < size; y++)
                {
                    for (var x = 0; x < size; x++)
                    {
                        pixels[y * size + x] = paint(x, y, size);
                    }
                }

                texture.SetPixels32(pixels);
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.spritePixelsPerUnit = sliced ? 400f : 100f;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                if (sliced)
                {
                    importer.spriteBorder = new Vector4(56f, 56f, 56f, 56f);
                }

                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Color32 DrawRounded(int x, int y, int size)
        {
            const float radius = 56f;
            var cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
            var cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
            var dx = x + 0.5f - cx;
            var dy = y + 0.5f - cy;
            var a = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
            return new Color32(255, 255, 255, (byte)(a * 255f));
        }

        static Color32 DrawPixel(int x, int y, int size)
        {
            return new Color32(255, 255, 255, 255);
        }

        static Color32 DrawLock(int x, int y, int size)
        {
            var px = x + 0.5f;
            var py = y + 0.5f;
            var a = 0f;
            var bx = Mathf.Clamp(px, 16f, 48f);
            var by = Mathf.Clamp(py, 12f, 34f);
            a = Mathf.Max(a, Mathf.Clamp01(5f - Mathf.Sqrt((px - bx) * (px - bx) + (py - by) * (py - by)) + 0.5f));
            var d = Mathf.Sqrt((px - 32f) * (px - 32f) + (py - 36f) * (py - 36f));
            if (py >= 34f)
            {
                a = Mathf.Max(a, Mathf.Clamp01(Mathf.Min(16f - d, d - 9f) + 0.5f));
            }
            else if (Mathf.Abs(px - 32f) > 9f && Mathf.Abs(px - 32f) < 16f && py > 30f)
            {
                a = 1f;
            }

            return new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
        }

        static GameObject BuildRow()
        {
            var row = Node("UnitRow", null);
            var rowRect = (RectTransform)row.transform;
            rowRect.sizeDelta = new Vector2(1016f, 214f);
            Card(row, 40f);
            Hlg(row, 24f, new RectOffset(24, 24, 20, 20), TextAnchor.MiddleLeft);
            Le(row, minH: 214f);
            var group = row.AddComponent<CanvasGroup>();
            var view = row.AddComponent<UnitRowView>();

            var tile = Node("IconTile", rowRect);
            Round(tile, 28f, ThemeRole.Text, 0.07f);
            Le(tile, minW: 112f, minH: 112f, prefW: 112f, prefH: 112f);
            var icon = Node("Icon", tile.transform);
            Anchor(icon, Vector2.zero, Vector2.one, new Vector2(10f, 10f), new Vector2(-10f, -10f));
            var iconImage = icon.AddComponent<Image>();
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            var badge = Node("LevelBadgeBack", tile.transform);
            var badgeRect = (RectTransform)badge.transform;
            badgeRect.anchorMin = Vector2.zero;
            badgeRect.anchorMax = Vector2.zero;
            badgeRect.pivot = new Vector2(0.3f, 0.2f);
            badgeRect.sizeDelta = new Vector2(100f, 44f);
            badgeRect.anchoredPosition = new Vector2(24f, 4f);
            Round(badge, 22f, ThemeRole.Text, 1f);
            var levelBadge = Label(badge.transform, "LevelBadge", "Lv. 1", 26f, true, ThemeRole.Surface, 1f);
            Stretch(levelBadge.gameObject, 6f, 0f);
            levelBadge.alignment = TextAlignmentOptions.Center;

            var info = Node("Info", rowRect);
            Vlg(info, 6f, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleLeft);
            Le(info, minW: 0f, flexW: 1f);

            var nameRow = Node("NameRow", info.transform);
            Hlg(nameRow, 12f, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleLeft);
            Le(nameRow, minH: 48f);
            var nameText = Label(nameRow.transform, "Name", "Unit", 40f, true, ThemeRole.Text, 1f, 26f, 48f, true);
            Le(nameText.gameObject, minW: 0f);
            var thai = Label(nameRow.transform, "Thai", "Thai", 28f, false, ThemeRole.Text, 0.55f, 20f, 36f, true);
            Le(thai.gameObject, minW: 0f);
            var chip = Node("RankChip", nameRow.transform);
            Round(chip, 14f, ThemeRole.Accent, 0.14f);
            Hlg(chip, 0f, new RectOffset(14, 14, 3, 3), TextAnchor.MiddleCenter);
            Le(chip, minW: 0f);
            var rank = Label(chip.transform, "Rank", "Rank 1", 24f, true, ThemeRole.Accent, 1f, 18f, 30f);
            Le(rank.gameObject, minW: 0f);

            var task = Label(info.transform, "Task", "Task", 30f, false, ThemeRole.Text, 0.7f, 20f, 38f, true);
            Le(task.gameObject, minW: 0f, minH: 38f);

            var progress = Node("Progress", info.transform);
            Hlg(progress, 14f, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleLeft);
            Le(progress, minH: 36f);
            var stars = Label(progress.transform, "Stars", "* 0", 30f, true, ThemeRole.Fixed, 1f, 20f, 36f, true);
            stars.GetComponent<ThemeColor>().Tint = Gold;
            Le(stars.gameObject, minW: 60f, prefW: 76f);
            var bar = Node("Bar", progress.transform);
            Round(bar, 7f, ThemeRole.Text, 0.12f);
            bar.AddComponent<Mask>().showMaskGraphic = true;
            Le(bar, minW: 80f, prefW: 230f, minH: 14f, prefH: 14f, flexW: 0f);
            var fill = Node("Fill", bar.transform);
            Stretch(fill, 0f, 0f);
            var fillImage = fill.AddComponent<Image>();
            fillImage.sprite = pixel;
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillAmount = 0.2f;
            Fixed(fill, Gold);
            var rate = Label(progress.transform, "Rate", "0 units/s", 26f, false, ThemeRole.Text, 0.6f, 18f, 32f, true);
            Le(rate.gameObject, minW: 0f);
            var damage = Label(progress.transform, "Damage", "Dmg 0", 26f, false, ThemeRole.Text, 0.6f, 18f, 32f, true);
            Le(damage.gameObject, minW: 0f);

            var pill = Node("ReasonPill", info.transform);
            Round(pill, 22f, ThemeRole.Text, 0.07f);
            Hlg(pill, 10f, new RectOffset(16, 18, 6, 6), TextAnchor.MiddleLeft);
            Le(pill, minW: 0f, minH: 44f);
            var reasonIcon = Node("ReasonIcon", pill.transform);
            var reasonIconImage = reasonIcon.AddComponent<Image>();
            reasonIconImage.sprite = lockSprite;
            reasonIconImage.raycastTarget = false;
            Theme(reasonIcon, ThemeRole.Text, 0.55f);
            Le(reasonIcon, minW: 26f, minH: 26f, prefW: 26f, prefH: 26f);
            var reason = Label(pill.transform, "Reason", "Reason", 28f, true, ThemeRole.Text, 0.6f, 18f, 34f, true);
            Le(reason.gameObject, minW: 0f);

            var answer = Node("AnswerButton", rowRect);
            Round(answer, 28f, ThemeRole.Accent, 1f);
            Hlg(answer, 10f, new RectOffset(20, 20, 0, 0), TextAnchor.MiddleCenter);
            Le(answer, minW: 220f, prefW: 250f, minH: 104f, prefH: 104f);
            var answerButton = Btn(answer);
            var lockIcon = Node("Lock", answer.transform);
            var lockImage = lockIcon.AddComponent<Image>();
            lockImage.sprite = lockSprite;
            lockImage.raycastTarget = false;
            Theme(lockIcon, ThemeRole.Surface, 1f);
            Le(lockIcon, minW: 30f, minH: 30f, prefW: 30f, prefH: 30f);
            var answerLabel = Label(answer.transform, "Label", "Answer", 40f, true, ThemeRole.Surface, 1f, 24f);
            Le(answerLabel.gameObject, minW: 0f);

            var lockedBadge = Node("LockedBadge", rowRect);
            Round(lockedBadge, 28f, ThemeRole.Text, 0.07f);
            Le(lockedBadge, minW: 220f, prefW: 250f, minH: 104f, prefH: 104f);
            var badgeLock = Node("LockedIcon", lockedBadge.transform);
            var badgeLockRect = (RectTransform)badgeLock.transform;
            badgeLockRect.anchorMin = badgeLockRect.anchorMax = new Vector2(0.5f, 0.5f);
            badgeLockRect.sizeDelta = new Vector2(44f, 44f);
            var badgeLockImage = badgeLock.AddComponent<Image>();
            badgeLockImage.sprite = lockSprite;
            badgeLockImage.raycastTarget = false;
            Theme(badgeLock, ThemeRole.Text, 0.45f);

            var so = new SerializedObject(view);
            so.FindProperty("icon").objectReferenceValue = iconImage;
            so.FindProperty("levelBadge").objectReferenceValue = levelBadge;
            so.FindProperty("levelBadgeRoot").objectReferenceValue = badge;
            so.FindProperty("nameText").objectReferenceValue = nameText;
            so.FindProperty("thaiText").objectReferenceValue = thai;
            so.FindProperty("taskText").objectReferenceValue = task;
            so.FindProperty("starsText").objectReferenceValue = stars;
            so.FindProperty("progressRoot").objectReferenceValue = progress;
            so.FindProperty("progressFill").objectReferenceValue = fillImage;
            so.FindProperty("rateText").objectReferenceValue = rate;
            so.FindProperty("damageText").objectReferenceValue = damage;
            so.FindProperty("rankText").objectReferenceValue = rank;
            so.FindProperty("pips").arraySize = 0;
            so.FindProperty("answerButton").objectReferenceValue = answerButton;
            so.FindProperty("answerLabel").objectReferenceValue = answerLabel;
            so.FindProperty("lockIcon").objectReferenceValue = lockIcon;
            so.FindProperty("lockedBadge").objectReferenceValue = lockedBadge;
            so.FindProperty("rankChip").objectReferenceValue = chip;
            so.FindProperty("reasonRoot").objectReferenceValue = pill;
            so.FindProperty("reasonText").objectReferenceValue = reason;
            so.FindProperty("group").objectReferenceValue = group;
            so.ApplyModifiedPropertiesWithoutUndo();
            var prefab = PrefabUtility.SaveAsPrefabAsset(row, RowPath);
            Object.DestroyImmediate(row);
            return prefab;
        }

        static void BuildEntry(GameObject rowPrefab)
        {
            var root = Node("MythArmyEntry", null);
            Stretch(root, 0f, 0f);
            var game = root.AddComponent<MythArmyGame>();
            var screen = root.AddComponent<RunScreenView>();
            var rootImage = root.AddComponent<Image>();
            rootImage.sprite = pixel;
            Theme(root, ThemeRole.Surface, 1f);
            var rootShade = Node("Backdrop", root.transform);
            Stretch(rootShade, 0f, 0f);
            var rootShadeImage = rootShade.AddComponent<Image>();
            rootShadeImage.sprite = pixel;
            rootShadeImage.raycastTarget = false;
            Theme(rootShade, ThemeRole.Text, 0.08f);
            var rootRect = (RectTransform)root.transform;

            var frame = Node("Frame", rootRect);
            Stretch(frame, 0f, 0f);
            Hlg(frame, 0f, new RectOffset(0, 0, 0, 0), TextAnchor.UpperCenter, true, true, false, true);
            var column = Node("Column", frame.transform);
            var columnImage = column.AddComponent<Image>();
            columnImage.sprite = pixel;
            columnImage.raycastTarget = false;
            Theme(column, ThemeRole.Surface, 1f);
            Vlg(column, 0f, new RectOffset(0, 0, 0, 0), TextAnchor.UpperCenter, true, true, true, false);
            Le(column, minW: 0f, prefW: Column, flexW: 0f);

            var header = Node("Header", column.transform);
            Hlg(header, 16f, new RectOffset(32, 32, 24, 16), TextAnchor.MiddleLeft);
            Le(header, minH: 150f, prefH: 150f);
            var back = Pill(header.transform, "BackButton", "Back", out var backLabel);
            var waveBlock = Node("WaveBlock", header.transform);
            Vlg(waveBlock, 0f, new RectOffset(8, 0, 0, 0), TextAnchor.MiddleLeft);
            Le(waveBlock, minW: 0f, flexW: 1f);
            var waveText = Label(waveBlock.transform, "Wave", "Wave 1", 46f, true, ThemeRole.Text, 1f, 28f, 54f, true);
            Le(waveText.gameObject, minW: 0f);
            var enemiesText = Label(waveBlock.transform, "Enemies", "0 left", 32f, false, ThemeRole.Text, 0.55f, 20f, 40f, true);
            Le(enemiesText.gameObject, minW: 0f);
            var startOver = Pill(header.transform, "StartOverButton", "Start over", out var startOverLabel);
            var camp = Pill(header.transform, "CampButton", "Camp", out var campLabel);

            var fieldObject = Node("Field", column.transform);
            var field = fieldObject.AddComponent<RawImage>();
            field.color = Color.white;
            field.raycastTarget = false;
            Le(fieldObject, minH: 300f, prefH: 680f, flexH: 0f);

            var hpRow = Node("HpRow", column.transform);
            Hlg(hpRow, 20f, new RectOffset(32, 32, 0, 0), TextAnchor.MiddleCenter);
            Le(hpRow, minH: 100f, prefH: 100f);
            var hpBar = Node("HpBar", hpRow.transform);
            Round(hpBar, 14f, ThemeRole.Text, 0.12f);
            hpBar.AddComponent<Mask>().showMaskGraphic = true;
            Le(hpBar, minW: 0f, flexW: 1f, minH: 28f, prefH: 28f);
            var hpFillObject = Node("Fill", hpBar.transform);
            Stretch(hpFillObject, 0f, 0f);
            var hpFill = hpFillObject.AddComponent<Image>();
            hpFill.sprite = pixel;
            hpFill.type = Image.Type.Filled;
            hpFill.fillMethod = Image.FillMethod.Horizontal;
            Theme(hpFillObject, ThemeRole.Positive, 1f);
            var hpText = Label(hpRow.transform, "HpText", "200 / 200", 34f, true, ThemeRole.Text, 1f, 22f, 44f);
            hpText.alignment = TextAlignmentOptions.Right;
            Le(hpText.gameObject, minW: 120f, prefW: 200f);

            var army = Node("ArmyArea", column.transform);
            var armyRect = (RectTransform)army.transform;
            Le(army, minH: 790f, flexH: 1f);
            var armyTitleObject = Label(armyRect, "ArmyTitle", "Army", 48f, true, ThemeRole.Text, 1f, 28f);
            var armyTitle = armyTitleObject;
            armyTitle.alignment = TextAlignmentOptions.Left;
            var titleRect = (RectTransform)armyTitle.transform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.offsetMin = new Vector2(40f, -96f);
            titleRect.offsetMax = new Vector2(-40f, 0f);
            var scroll = ScrollArea(armyRect, "Scroll", out var content, 32f, 16f);
            ((RectTransform)scroll.transform).offsetMax = new Vector2(0f, -96f);
            Vlg(content.gameObject, 24f, new RectOffset(32, 32, 8, 40), TextAnchor.UpperCenter, true, true, true, false);
            var rows = new UnitRowView[8];
            for (var i = 0; i < rows.Length; i++)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(rowPrefab, content);
                instance.name = $"UnitRow{i + 1}";
                rows[i] = instance.GetComponent<UnitRowView>();
                rows[i].Icon.sprite = units[i];
            }

            var banner = Node("Banner", column.transform);
            banner.AddComponent<LayoutElement>().ignoreLayout = true;
            var bannerRect = (RectTransform)banner.transform;
            bannerRect.anchorMin = bannerRect.anchorMax = new Vector2(0.5f, 1f);
            bannerRect.pivot = new Vector2(0.5f, 0.5f);
            bannerRect.sizeDelta = new Vector2(800f, 124f);
            bannerRect.anchoredPosition = new Vector2(0f, -150f - 340f);
            Round(banner, 62f, ThemeRole.Text, 0.85f);
            var bannerText = Label(banner.transform, "BannerText", "Wave 1 cleared!", 52f, true, ThemeRole.Surface, 1f, 26f);
            Stretch(bannerText.gameObject, 20f, 0f);
            bannerText.alignment = TextAlignmentOptions.Center;
            banner.SetActive(false);

            var fell = BuildFell(rootRect);
            var paywall = BuildPaywall(rootRect);
            var confirm = BuildConfirm(rootRect);
            var campView = BuildCamp(rootRect);
            var toast = BuildToast(rootRect);

            var screenSo = new SerializedObject(screen);
            screenSo.FindProperty("backButton").objectReferenceValue = back;
            screenSo.FindProperty("startOverButton").objectReferenceValue = startOver;
            screenSo.FindProperty("campButton").objectReferenceValue = camp;
            screenSo.FindProperty("backLabel").objectReferenceValue = backLabel;
            screenSo.FindProperty("startOverLabel").objectReferenceValue = startOverLabel;
            screenSo.FindProperty("campLabel").objectReferenceValue = campLabel;
            screenSo.FindProperty("waveText").objectReferenceValue = waveText;
            screenSo.FindProperty("enemiesText").objectReferenceValue = enemiesText;
            screenSo.FindProperty("field").objectReferenceValue = field;
            screenSo.FindProperty("hpFill").objectReferenceValue = hpFill;
            screenSo.FindProperty("hpText").objectReferenceValue = hpText;
            screenSo.FindProperty("bannerRoot").objectReferenceValue = banner;
            screenSo.FindProperty("bannerText").objectReferenceValue = bannerText;
            screenSo.FindProperty("armyTitle").objectReferenceValue = armyTitle;
            screenSo.FindProperty("armyArea").objectReferenceValue = armyRect;
            SetArray(screenSo.FindProperty("rows"), rows);
            screenSo.ApplyModifiedPropertiesWithoutUndo();

            var gameSo = new SerializedObject(game);
            gameSo.FindProperty("config").objectReferenceValue = AssetDatabase.LoadAssetAtPath<MythArmyConfig>(ConfigPath);
            gameSo.FindProperty("theme").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameTheme>($"{Root}/MythArmyTheme.asset");
            gameSo.FindProperty("batchMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            gameSo.FindProperty("atlasRects").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<MythArmyAtlasRects>($"{Root}/MythArmyAtlasRects.asset");
            gameSo.FindProperty("runScreen").objectReferenceValue = screen;
            gameSo.FindProperty("fellPanel").objectReferenceValue = fell;
            gameSo.FindProperty("paywallPanel").objectReferenceValue = paywall;
            gameSo.FindProperty("startOverConfirm").objectReferenceValue = confirm;
            gameSo.FindProperty("camp").objectReferenceValue = campView;
            gameSo.FindProperty("toast").objectReferenceValue = toast;
            gameSo.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, EntryPath);
            Object.DestroyImmediate(root);
        }

        static GameObject Overlay(string name, Transform parent, out RectTransform card)
        {
            var go = Node(name, parent);
            Stretch(go, 0f, 0f);
            var dim = go.AddComponent<Image>();
            dim.sprite = pixel;
            Theme(go, ThemeRole.Text, 0.55f);
            Hlg(go, 0f, new RectOffset(32, 32, 0, 0), TextAnchor.MiddleCenter, true, false, false, false);
            var cardObject = Node("Card", go.transform);
            card = (RectTransform)cardObject.transform;
            Card(cardObject, 56f, 1f);
            Vlg(cardObject, 24f, new RectOffset(56, 56, 56, 56), TextAnchor.UpperCenter, true, true, true, false);
            Le(cardObject, minW: 0f, prefW: 1000f, flexW: 0f);
            cardObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return go;
        }

        static FellPanelView BuildFell(Transform parent)
        {
            var go = Overlay("FellPanel", parent, out var card);
            var view = go.AddComponent<FellPanelView>();
            var hut = Node("Hut", card);
            var hutImage = hut.AddComponent<Image>();
            hutImage.sprite = hutSprite;
            hutImage.preserveAspect = true;
            hutImage.raycastTarget = false;
            Le(hut, minH: 170f, prefH: 170f);
            var title = Label(card, "Title", "The school fell", 58f, true, ThemeRole.Text, 1f);
            Le(title.gameObject, minH: 76f);
            var retry = WideButton(card, "RetryButton", "Try again", ButtonStyle.Primary, out var retryLabel);
            var startOver = WideButton(card, "StartOverButton", "Start over", ButtonStyle.Outline, out var startOverLabel);
            var unlock = WideButton(card, "UnlockButton", "Unlock", ButtonStyle.Text, out var unlockLabel);
            var so = new SerializedObject(view);
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("retryButton").objectReferenceValue = retry;
            so.FindProperty("retryLabel").objectReferenceValue = retryLabel;
            so.FindProperty("startOverButton").objectReferenceValue = startOver;
            so.FindProperty("startOverLabel").objectReferenceValue = startOverLabel;
            so.FindProperty("unlockButton").objectReferenceValue = unlock;
            so.FindProperty("unlockLabel").objectReferenceValue = unlockLabel;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        static PaywallPanelView BuildPaywall(Transform parent)
        {
            var go = Overlay("PaywallPanel", parent, out var card);
            var view = go.AddComponent<PaywallPanelView>();
            var strip = Node("Emblems", card);
            Round(strip, 36f, ThemeRole.Fixed, 1f);
            strip.GetComponent<ThemeColor>().Tint = new Color(0.98f, 0.92f, 0.78f, 1f);
            Hlg(strip, 10f, new RectOffset(24, 24, 14, 14), TextAnchor.MiddleCenter, false, false, false, false);
            Le(strip, minH: 108f, prefH: 108f);
            for (var i = 0; i < units.Length; i++)
            {
                var emblem = Node($"Emblem{i + 1}", strip.transform);
                var image = emblem.AddComponent<Image>();
                image.sprite = units[i];
                image.preserveAspect = true;
                image.raycastTarget = false;
                Le(emblem, minW: 64f, minH: 64f, prefW: 64f, prefH: 64f);
            }

            var title = Label(card, "Title", "Your army reached 100 levels", 54f, true, ThemeRole.Text, 1f);
            Le(title.gameObject, minH: 72f);
            var body = Label(card, "Body", "Unlock the full version", 32f, false, ThemeRole.Text, 0.7f);
            Le(body.gameObject, minH: 90f);
            var unlock = WideButton(card, "UnlockButton", "Unlock", ButtonStyle.Primary, out var unlockLabel);
            var hint = Label(card, "Hint", "Hint", 28f, false, ThemeRole.Text, 0.6f);
            Le(hint.gameObject, minH: 40f);
            var message = Label(card, "Message", "Message", 30f, true, ThemeRole.Negative, 1f);
            Le(message.gameObject, minH: 40f);
            var startOver = WideButton(card, "StartOverButton", "Start over", ButtonStyle.Outline, out var startOverLabel);
            var keep = WideButton(card, "KeepButton", "Keep fighting", ButtonStyle.Text, out var keepLabel);
            var so = new SerializedObject(view);
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("bodyText").objectReferenceValue = body;
            so.FindProperty("unlockButton").objectReferenceValue = unlock;
            so.FindProperty("unlockLabel").objectReferenceValue = unlockLabel;
            so.FindProperty("hintText").objectReferenceValue = hint;
            so.FindProperty("messageText").objectReferenceValue = message;
            so.FindProperty("startOverButton").objectReferenceValue = startOver;
            so.FindProperty("startOverLabel").objectReferenceValue = startOverLabel;
            so.FindProperty("keepButton").objectReferenceValue = keep;
            so.FindProperty("keepLabel").objectReferenceValue = keepLabel;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        static StartOverConfirmView BuildConfirm(Transform parent)
        {
            var go = Overlay("StartOverConfirm", parent, out var card);
            var view = go.AddComponent<StartOverConfirmView>();
            var body = Label(card, "Body", "Start over?", 38f, false, ThemeRole.Text, 0.85f);
            Le(body.gameObject, minH: 150f);
            var confirm = WideButton(card, "ConfirmButton", "Start over", ButtonStyle.Primary, out var confirmLabel);
            var cancel = WideButton(card, "CancelButton", "Cancel", ButtonStyle.Text, out var cancelLabel);
            var so = new SerializedObject(view);
            so.FindProperty("bodyText").objectReferenceValue = body;
            so.FindProperty("confirmButton").objectReferenceValue = confirm;
            so.FindProperty("confirmLabel").objectReferenceValue = confirmLabel;
            so.FindProperty("cancelButton").objectReferenceValue = cancel;
            so.FindProperty("cancelLabel").objectReferenceValue = cancelLabel;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        static CampView BuildCamp(Transform parent)
        {
            var go = Node("Camp", parent);
            Stretch(go, 0f, 0f);
            var bg = go.AddComponent<Image>();
            bg.sprite = pixel;
            Theme(go, ThemeRole.Surface, 1f);
            var shade = Node("Backdrop", go.transform);
            Stretch(shade, 0f, 0f);
            var shadeImage = shade.AddComponent<Image>();
            shadeImage.sprite = pixel;
            shadeImage.raycastTarget = false;
            Theme(shade, ThemeRole.Text, 0.08f);
            shade.AddComponent<LayoutElement>().ignoreLayout = true;
            Hlg(go, 0f, new RectOffset(0, 0, 0, 0), TextAnchor.UpperCenter, true, true, false, true);
            var view = go.AddComponent<CampView>();
            var column = Node("Column", go.transform);
            var columnImage = column.AddComponent<Image>();
            columnImage.sprite = pixel;
            Theme(column, ThemeRole.Surface, 1f);
            Vlg(column, 0f, new RectOffset(0, 0, 0, 0), TextAnchor.UpperCenter, true, true, true, false);
            Le(column, minW: 0f, prefW: Column, flexW: 0f);

            var header = Node("Header", column.transform);
            Hlg(header, 16f, new RectOffset(32, 32, 24, 16), TextAnchor.MiddleLeft);
            Le(header, minH: 150f, prefH: 150f);
            var back = Pill(header.transform, "BackButton", "Back", out var backLabel);
            var title = Label(header.transform, "Title", "Camp", 56f, true, ThemeRole.Text, 1f, 30f);
            title.alignment = TextAlignmentOptions.Left;
            Le(title.gameObject, minW: 0f, flexW: 1f);
            var pointsChip = Node("PointsChip", header.transform);
            Round(pointsChip, 36f, ThemeRole.Fixed, 1f);
            pointsChip.GetComponent<ThemeColor>().Tint = GoldSoft;
            Hlg(pointsChip, 0f, new RectOffset(28, 28, 12, 12), TextAnchor.MiddleCenter);
            Le(pointsChip, minW: 0f);
            var points = Label(pointsChip.transform, "Points", "0 points", 36f, true, ThemeRole.Text, 1f, 22f);
            Le(points.gameObject, minW: 0f);

            var scroll = ScrollArea(column.transform, "Scroll", out var content, 32f, 16f);
            Le(scroll.gameObject, minH: 0f, flexH: 1f);
            Vlg(content.gameObject, 20f, new RectOffset(32, 32, 8, 40), TextAnchor.UpperCenter, true, true, true, false);
            var ranks = Node("Ranks", content);
            Vlg(ranks, 18f, new RectOffset(0, 0, 0, 0), TextAnchor.UpperCenter, true, true, true, false);
            var achievementsTitle = Label(content, "AchievementsTitle", "Achievements", 46f, true, ThemeRole.Text, 1f, 28f);
            achievementsTitle.alignment = TextAlignmentOptions.Left;
            Le(achievementsTitle.gameObject, minH: 70f);
            var achievements = Node("AchievementRows", content);
            Card(achievements, 40f);
            Vlg(achievements, 4f, new RectOffset(28, 28, 20, 20), TextAnchor.UpperCenter, true, true, true, false);

            var rankTemplate = BuildRankRow(ranks.transform);
            var achievementTemplate = BuildAchievementRow(achievements.transform);
            rankTemplate.gameObject.SetActive(false);
            achievementTemplate.gameObject.SetActive(false);

            var footer = Node("Footer", column.transform);
            Vlg(footer, 12f, new RectOffset(32, 32, 16, 28), TextAnchor.MiddleCenter, true, true, true, false);
            var accountButton = WideButton(footer.transform, "AccountButton", "Sign out", ButtonStyle.Outline, out var accountLabel);
            footer.SetActive(false);

            var so = new SerializedObject(view);
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("pointsText").objectReferenceValue = points;
            so.FindProperty("backButton").objectReferenceValue = back;
            so.FindProperty("backLabel").objectReferenceValue = backLabel;
            so.FindProperty("ranksRoot").objectReferenceValue = ranks.transform;
            so.FindProperty("rankTemplate").objectReferenceValue = rankTemplate;
            so.FindProperty("achievementsTitle").objectReferenceValue = achievementsTitle;
            so.FindProperty("achievementsRoot").objectReferenceValue = achievements.transform;
            so.FindProperty("achievementTemplate").objectReferenceValue = achievementTemplate;
            so.FindProperty("footerRoot").objectReferenceValue = footer;
            so.FindProperty("accountButton").objectReferenceValue = accountButton;
            so.FindProperty("accountLabel").objectReferenceValue = accountLabel;
            SetArray(so.FindProperty("unitIcons"), units);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        static CampRankRowView BuildRankRow(Transform parent)
        {
            var row = Node("RankRow", parent);
            Card(row, 40f);
            Hlg(row, 24f, new RectOffset(24, 24, 18, 18), TextAnchor.MiddleLeft);
            Le(row, minH: 150f);
            var view = row.AddComponent<CampRankRowView>();
            var tile = Node("IconTile", row.transform);
            Round(tile, 24f, ThemeRole.Text, 0.07f);
            Le(tile, minW: 104f, minH: 104f, prefW: 104f, prefH: 104f);
            var icon = Node("Icon", tile.transform);
            Anchor(icon, Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -8f));
            var iconImage = icon.AddComponent<Image>();
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            var info = Node("Info", row.transform);
            Vlg(info, 4f, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleLeft);
            Le(info, minW: 0f, flexW: 1f);
            var nameRow = Node("NameRow", info.transform);
            Hlg(nameRow, 12f, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleLeft);
            Le(nameRow, minH: 46f);
            var nameText = Label(nameRow.transform, "Name", "Unit", 38f, true, ThemeRole.Text, 1f, 24f, 46f, true);
            Le(nameText.gameObject, minW: 0f);
            var thai = Label(nameRow.transform, "Thai", "Thai", 28f, false, ThemeRole.Text, 0.55f, 20f, 36f, true);
            Le(thai.gameObject, minW: 0f);
            var rank = Label(info.transform, "Rank", "Rank 0", 32f, true, ThemeRole.Accent, 1f, 22f, 40f, true);
            Le(rank.gameObject, minW: 0f, minH: 40f);
            var upgrade = Node("UpgradeButton", row.transform);
            Round(upgrade, 28f, ThemeRole.Accent, 1f);
            Hlg(upgrade, 0f, new RectOffset(16, 16, 0, 0), TextAnchor.MiddleCenter);
            Le(upgrade, minW: 240f, prefW: 280f, minH: 96f, prefH: 96f);
            var button = Btn(upgrade);
            var label = Label(upgrade.transform, "Label", "Upgrade", 36f, true, ThemeRole.Surface, 1f, 22f);
            Le(label.gameObject, minW: 0f);
            var so = new SerializedObject(view);
            so.FindProperty("icon").objectReferenceValue = iconImage;
            so.FindProperty("nameText").objectReferenceValue = nameText;
            so.FindProperty("thaiText").objectReferenceValue = thai;
            so.FindProperty("rankText").objectReferenceValue = rank;
            so.FindProperty("upgradeButton").objectReferenceValue = button;
            so.FindProperty("upgradeLabel").objectReferenceValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        static CampAchievementRowView BuildAchievementRow(Transform parent)
        {
            var row = Node("AchievementRow", parent);
            Hlg(row, 16f, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleLeft);
            Le(row, minH: 84f);
            var view = row.AddComponent<CampAchievementRowView>();
            var nameText = Label(row.transform, "Name", "Achievement", 36f, true, ThemeRole.Text, 1f, 22f, 44f, true);
            Le(nameText.gameObject, minW: 0f, flexW: 1f);
            var done = Label(row.transform, "Done", "Done", 28f, true, ThemeRole.Positive, 1f, 18f, 36f);
            Le(done.gameObject, minW: 0f);
            var points = Label(row.transform, "Points", "+0", 34f, true, ThemeRole.Fixed, 1f, 22f, 42f);
            points.GetComponent<ThemeColor>().Tint = Gold;
            points.alignment = TextAlignmentOptions.Right;
            Le(points.gameObject, minW: 90f, prefW: 110f);
            var so = new SerializedObject(view);
            so.FindProperty("nameText").objectReferenceValue = nameText;
            so.FindProperty("pointsText").objectReferenceValue = points;
            so.FindProperty("doneText").objectReferenceValue = done;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        static ToastView BuildToast(Transform parent)
        {
            var go = Node("Toast", parent);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(920f, 132f);
            rect.anchoredPosition = new Vector2(0f, -190f);
            Round(go, 66f, ThemeRole.Text, 0.96f);
            Hlg(go, 20f, new RectOffset(30, 44, 0, 0), TextAnchor.MiddleLeft);
            var group = go.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            var view = go.AddComponent<ToastView>();
            var medal = Node("Medal", go.transform);
            Round(medal, 36f, ThemeRole.Fixed, 1f);
            medal.GetComponent<ThemeColor>().Tint = Gold;
            Le(medal, minW: 72f, minH: 72f, prefW: 72f, prefH: 72f);
            var star = Node("Star", medal.transform);
            Anchor(star, Vector2.zero, Vector2.one, new Vector2(16f, 16f), new Vector2(-16f, -16f));
            var starImage = star.AddComponent<Image>();
            starImage.sprite = starSprite;
            starImage.preserveAspect = true;
            starImage.raycastTarget = false;
            var text = Label(go.transform, "Text", "Achievement", 36f, true, ThemeRole.Surface, 1f, 22f);
            text.alignment = TextAlignmentOptions.Left;
            Le(text.gameObject, minW: 0f, flexW: 1f);
            var so = new SerializedObject(view);
            so.FindProperty("text").objectReferenceValue = text;
            so.FindProperty("group").objectReferenceValue = group;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        static ScrollRect ScrollArea(Transform parent, string name, out RectTransform content, float bottomPad, float topPad)
        {
            var go = Node(name, parent);
            Anchor(go, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var scroll = go.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            var viewport = Node("Viewport", go.transform);
            Stretch(viewport, 0f, 0f);
            var viewportImage = viewport.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0.004f);
            viewport.AddComponent<RectMask2D>();
            var contentObject = Node("Content", viewport.transform);
            content = (RectTransform)contentObject.transform;
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            contentObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = (RectTransform)viewport.transform;
            scroll.content = content;
            return scroll;
        }

        enum ButtonStyle
        {
            Primary,
            Outline,
            Text
        }

        static Button WideButton(Transform parent, string name, string text, ButtonStyle style, out TMP_Text label)
        {
            var go = Node(name, parent);
            Le(go, minH: 112f, prefH: 112f);
            Hlg(go, 0f, new RectOffset(24, 24, 0, 0), TextAnchor.MiddleCenter);
            ThemeRole labelRole;
            if (style == ButtonStyle.Primary)
            {
                Round(go, 40f, ThemeRole.Accent, 1f);
                labelRole = ThemeRole.Surface;
            }
            else if (style == ButtonStyle.Outline)
            {
                Round(go, 40f, ThemeRole.Accent, 0.14f);
                labelRole = ThemeRole.Accent;
            }
            else
            {
                Round(go, 40f, ThemeRole.Accent, 0f);
                labelRole = ThemeRole.Accent;
            }

            var button = Btn(go);
            label = Label(go.transform, "Label", text, 44f, true, labelRole, 1f, 24f);
            Le(label.gameObject, minW: 0f);
            return button;
        }

        static Button Pill(Transform parent, string name, string text, out TMP_Text label)
        {
            var go = Node(name, parent);
            Card(go, 44f);
            Hlg(go, 0f, new RectOffset(32, 32, 0, 0), TextAnchor.MiddleCenter);
            Le(go, minW: 0f, minH: 88f, prefH: 88f);
            var button = Btn(go);
            label = Label(go.transform, "Label", text, 36f, true, ThemeRole.Accent, 1f, 22f);
            Le(label.gameObject, minW: 0f);
            return button;
        }

        static Button Btn(GameObject go)
        {
            var button = go.AddComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.5f);
            button.colors = colors;
            return button;
        }

        static void SetArray<T>(SerializedProperty property, T[] items) where T : Object
        {
            property.arraySize = items.Length;
            for (var i = 0; i < items.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }

        static GameObject Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }

            return go;
        }

        static void Stretch(GameObject go, float inset, float unused)
        {
            Anchor(go, Vector2.zero, Vector2.one, new Vector2(inset, 0f), new Vector2(-inset, 0f));
        }

        static void Anchor(GameObject go, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            var rect = (RectTransform)go.transform;
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        static void Theme(GameObject go, ThemeRole role, float alpha)
        {
            var theme = go.GetComponent<ThemeColor>();
            if (theme == null)
            {
                theme = go.AddComponent<ThemeColor>();
            }

            theme.Role = role;
            theme.Alpha = alpha;
        }

        static void Fixed(GameObject go, Color color)
        {
            Theme(go, ThemeRole.Fixed, 1f);
            go.GetComponent<ThemeColor>().Tint = color;
        }

        static void Round(GameObject go, float radius, ThemeRole role, float alpha)
        {
            var image = go.AddComponent<Image>();
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 14f / radius;
            Theme(go, role, alpha);
        }

        static void Card(GameObject go, float radius, float alpha = 0.9f)
        {
            Round(go, radius, ThemeRole.Fixed, alpha);
            go.GetComponent<ThemeColor>().Tint = Color.white;
        }

        static TMP_Text Label(Transform parent, string name, string text, float size, bool bold, ThemeRole role, float alpha,
            float minSize = 0f, float height = 0f, bool left = false)
        {
            var go = Node(name, parent);
            var label = go.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.alignment = left ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.raycastTarget = false;
            if (minSize > 0f)
            {
                label.enableAutoSizing = true;
                label.fontSizeMin = minSize;
                label.fontSizeMax = size;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Ellipsis;
            }
            else
            {
                label.textWrappingMode = TextWrappingModes.Normal;
            }

            Theme(go, role, alpha);
            if (height > 0f)
            {
                Le(go, minH: height, prefH: height);
            }

            return label;
        }

        static void Hlg(GameObject go, float spacing, RectOffset padding, TextAnchor align, bool controlW = true,
            bool controlH = true, bool expandW = false, bool expandH = false)
        {
            var layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding;
            layout.childAlignment = align;
            layout.childControlWidth = controlW;
            layout.childControlHeight = controlH;
            layout.childForceExpandWidth = expandW;
            layout.childForceExpandHeight = expandH;
        }

        static void Vlg(GameObject go, float spacing, RectOffset padding, TextAnchor align, bool controlW = true,
            bool controlH = true, bool expandW = false, bool expandH = false)
        {
            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding;
            layout.childAlignment = align;
            layout.childControlWidth = controlW;
            layout.childControlHeight = controlH;
            layout.childForceExpandWidth = expandW;
            layout.childForceExpandHeight = expandH;
        }

        static void Le(GameObject go, float minW = -1f, float minH = -1f, float prefW = -1f, float prefH = -1f,
            float flexW = -1f, float flexH = -1f)
        {
            var element = go.GetComponent<LayoutElement>();
            if (element == null)
            {
                element = go.AddComponent<LayoutElement>();
            }

            if (minW >= 0f) element.minWidth = minW;
            if (minH >= 0f) element.minHeight = minH;
            if (prefW >= 0f) element.preferredWidth = prefW;
            if (prefH >= 0f) element.preferredHeight = prefH;
            if (flexW >= 0f) element.flexibleWidth = flexW;
            if (flexH >= 0f) element.flexibleHeight = flexH;
        }

        static void BuildQuestionPanel()
        {
            var root = Node("QuestionPanel", null);
            Stretch(root, 0f, 0f);
            var bg = root.AddComponent<Image>();
            bg.sprite = pixel;
            Theme(root, ThemeRole.Surface, 0.98f);
            Vlg(root, 20f, new RectOffset(28, 28, 24, 24), TextAnchor.UpperCenter, true, true, true, false);
            var view = root.AddComponent<QuestionPanelView>();

            var header = Node("Header", root.transform);
            Hlg(header, 16f, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleLeft);
            Le(header, minH: 88f, prefH: 88f);
            var kindText = Label(header.transform, "Kind", "Translate the word", 38f, true, ThemeRole.Text, 1f, 22f, 64f, true);
            Le(kindText.gameObject, minW: 0f, flexW: 1f);
            var playButton = Pill(header.transform, "PlayButton", ">", out var playLabel);
            Le(playButton.gameObject, minW: 96f, prefW: 96f, minH: 80f, prefH: 80f);
            var closeButton = Pill(header.transform, "CloseButton", "X", out _);
            Le(closeButton.gameObject, minW: 88f, prefW: 88f, minH: 80f, prefH: 80f);

            var loadingGroup = Node("Loading", root.transform);
            Vlg(loadingGroup, 16f, new RectOffset(0, 0, 40, 40), TextAnchor.MiddleCenter);
            Le(loadingGroup, minH: 200f, flexH: 1f);
            var loadingText = Label(loadingGroup.transform, "LoadingText", "Preparing a question...", 38f, false, ThemeRole.Text, 0.7f, 24f);

            var selectWordGroup = Node("SelectWord", root.transform);
            Vlg(selectWordGroup, 20f, new RectOffset(0, 0, 0, 0), TextAnchor.UpperCenter, true, true, true, false);
            Le(selectWordGroup, minH: 300f, flexH: 1f);

            var promptGroup = Node("Prompt", selectWordGroup.transform);
            Card(promptGroup, 32f);
            Vlg(promptGroup, 8f, new RectOffset(24, 24, 20, 20), TextAnchor.MiddleCenter, true, true, true, false);
            Le(promptGroup, minH: 140f, prefH: 156f);
            var promptText = Label(promptGroup.transform, "PromptText", "Thai", 54f, true, ThemeRole.Text, 1f, 28f, 70f);
            var promptPhonetics = Label(promptGroup.transform, "PromptPhonetics", "phonetics", 30f, false, ThemeRole.Text, 0.65f, 20f, 40f);

            var optionsRoot = Node("Options", selectWordGroup.transform);
            Vlg(optionsRoot, 16f, new RectOffset(0, 0, 0, 0), TextAnchor.UpperCenter, true, true, true, true);
            Le(optionsRoot, minH: 240f, flexH: 1f);
            var optionButtons = new Button[6];
            var optionTexts = new TMP_Text[6];
            var optionPhonetics = new TMP_Text[6];
            var optionBgs = new Image[6];
            for (var r = 0; r < 3; r++)
            {
                var row = Node($"OptionRow{r}", optionsRoot.transform);
                Hlg(row, 16f, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleCenter, true, true, true, true);
                Le(row, minH: 108f, flexH: 1f);
                for (var c = 0; c < 2; c++)
                {
                    var idx = r * 2 + c;
                    var go = Node($"Option{idx}", row.transform);
                    Card(go, 28f);
                    Vlg(go, 4f, new RectOffset(16, 16, 12, 12), TextAnchor.MiddleCenter, true, true, true, false);
                    Le(go, minW: 0f, minH: 104f, flexW: 1f, flexH: 1f);
                    optionBgs[idx] = go.GetComponent<Image>();
                    optionButtons[idx] = Btn(go);
                    optionTexts[idx] = Label(go.transform, "Text", $"Option {idx + 1}", 36f, true, ThemeRole.Text, 1f, 20f, 46f);
                    optionPhonetics[idx] = Label(go.transform, "Phonetics", string.Empty, 24f, false, ThemeRole.Text, 0.6f, 16f, 30f);
                    optionPhonetics[idx].gameObject.SetActive(false);
                }
            }

            var sentenceGroup = Node("Sentence", root.transform);
            Vlg(sentenceGroup, 20f, new RectOffset(0, 0, 0, 0), TextAnchor.UpperCenter, true, true, true, false);
            Le(sentenceGroup, minH: 300f, flexH: 1f);
            var sentenceTranslation = Label(sentenceGroup.transform, "Translation", "Translation", 36f, false, ThemeRole.Text, 0.85f, 22f, 56f);

            var displayRow = Node("DisplayRow", sentenceGroup.transform);
            Hlg(displayRow, 12f, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleCenter, true, true, true, true);
            Le(displayRow, minH: 112f, prefH: 120f);
            var displayButtons = new Button[6];
            var displayTexts = new TMP_Text[6];
            var displayPhonetics = new TMP_Text[6];
            var displayBgs = new Image[6];
            for (var i = 0; i < 6; i++)
            {
                var go = Node($"Display{i}", displayRow.transform);
                Card(go, 22f);
                Vlg(go, 2f, new RectOffset(8, 8, 8, 8), TextAnchor.MiddleCenter, true, true, true, false);
                Le(go, minW: 0f, minH: 96f, flexW: 1f, flexH: 1f);
                displayBgs[i] = go.GetComponent<Image>();
                displayButtons[i] = Btn(go);
                displayTexts[i] = Label(go.transform, "Text", "___", 32f, true, ThemeRole.Text, 1f, 18f, 44f);
                displayPhonetics[i] = Label(go.transform, "Phonetics", string.Empty, 20f, false, ThemeRole.Text, 0.6f, 14f, 26f);
                displayPhonetics[i].gameObject.SetActive(false);
            }

            var mixRoot = Node("Mix", sentenceGroup.transform);
            Vlg(mixRoot, 14f, new RectOffset(0, 0, 0, 0), TextAnchor.UpperCenter, true, true, true, true);
            Le(mixRoot, minH: 200f, flexH: 1f);
            var mixButtons = new Button[8];
            var mixTexts = new TMP_Text[8];
            var mixPhonetics = new TMP_Text[8];
            var mixBgs = new Image[8];
            for (var r = 0; r < 2; r++)
            {
                var row = Node($"MixRow{r}", mixRoot.transform);
                Hlg(row, 12f, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleCenter, true, true, true, true);
                Le(row, minH: 96f, flexH: 1f);
                for (var c = 0; c < 4; c++)
                {
                    var idx = r * 4 + c;
                    var go = Node($"Mix{idx}", row.transform);
                    Card(go, 22f);
                    Vlg(go, 2f, new RectOffset(8, 8, 8, 8), TextAnchor.MiddleCenter, true, true, true, false);
                    Le(go, minW: 0f, minH: 92f, flexW: 1f, flexH: 1f);
                    mixBgs[idx] = go.GetComponent<Image>();
                    mixButtons[idx] = Btn(go);
                    mixTexts[idx] = Label(go.transform, "Text", $"Word {idx + 1}", 32f, true, ThemeRole.Text, 1f, 18f, 44f);
                    mixPhonetics[idx] = Label(go.transform, "Phonetics", string.Empty, 20f, false, ThemeRole.Text, 0.6f, 14f, 26f);
                    mixPhonetics[idx].gameObject.SetActive(false);
                }
            }

            var checkButton = WideButton(root.transform, "CheckButton", "Check", ButtonStyle.Primary, out var checkLabel);

            var feedbackGroup = Node("Feedback", root.transform);
            Round(feedbackGroup, 28f, ThemeRole.Positive, 0.2f);
            Vlg(feedbackGroup, 10f, new RectOffset(24, 24, 18, 18), TextAnchor.MiddleCenter, true, true, true, false);
            Le(feedbackGroup, minH: 140f);
            var feedbackBg = feedbackGroup.GetComponent<Image>();
            var feedbackTitle = Label(feedbackGroup.transform, "Title", "Right!", 38f, true, ThemeRole.Text, 1f, 24f, 48f);
            var feedbackAnswer = Label(feedbackGroup.transform, "Answer", string.Empty, 30f, false, ThemeRole.Text, 0.8f, 20f);
            var continueButton = WideButton(feedbackGroup.transform, "ContinueButton", "Continue", ButtonStyle.Primary, out var continueLabel);

            var so = new SerializedObject(view);
            so.FindProperty("kindText").objectReferenceValue = kindText;
            so.FindProperty("playButton").objectReferenceValue = playButton;
            so.FindProperty("playLabel").objectReferenceValue = playLabel;
            so.FindProperty("closeButton").objectReferenceValue = closeButton;
            so.FindProperty("loadingGroup").objectReferenceValue = loadingGroup;
            so.FindProperty("loadingText").objectReferenceValue = loadingText;
            so.FindProperty("selectWordGroup").objectReferenceValue = selectWordGroup;
            so.FindProperty("promptGroup").objectReferenceValue = promptGroup;
            so.FindProperty("promptText").objectReferenceValue = promptText;
            so.FindProperty("promptPhoneticsText").objectReferenceValue = promptPhonetics;
            SetArray(so.FindProperty("optionButtons"), optionButtons);
            SetArray(so.FindProperty("optionTexts"), optionTexts);
            SetArray(so.FindProperty("optionPhonetics"), optionPhonetics);
            SetArray(so.FindProperty("optionBackgrounds"), optionBgs);
            so.FindProperty("sentenceGroup").objectReferenceValue = sentenceGroup;
            so.FindProperty("sentenceTranslationText").objectReferenceValue = sentenceTranslation;
            SetArray(so.FindProperty("displayButtons"), displayButtons);
            SetArray(so.FindProperty("displayTexts"), displayTexts);
            SetArray(so.FindProperty("displayPhonetics"), displayPhonetics);
            SetArray(so.FindProperty("displayBackgrounds"), displayBgs);
            SetArray(so.FindProperty("mixButtons"), mixButtons);
            SetArray(so.FindProperty("mixTexts"), mixTexts);
            SetArray(so.FindProperty("mixPhonetics"), mixPhonetics);
            SetArray(so.FindProperty("mixBackgrounds"), mixBgs);
            so.FindProperty("checkButton").objectReferenceValue = checkButton;
            so.FindProperty("checkLabel").objectReferenceValue = checkLabel;
            so.FindProperty("feedbackGroup").objectReferenceValue = feedbackGroup;
            so.FindProperty("feedbackBackground").objectReferenceValue = feedbackBg;
            so.FindProperty("feedbackTitleText").objectReferenceValue = feedbackTitle;
            so.FindProperty("feedbackAnswerText").objectReferenceValue = feedbackAnswer;
            so.FindProperty("continueButton").objectReferenceValue = continueButton;
            so.FindProperty("continueLabel").objectReferenceValue = continueLabel;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, QuestionPanelPath);
            Object.DestroyImmediate(root);
        }

        static void BuildApp()
        {
            var root = Node("MythArmyApp", null);
            Stretch(root, 0f, 0f);
            var view = root.AddComponent<MythArmyAppView>();

            var overlay = Node("Overlay", root.transform);
            Stretch(overlay, 0f, 0f);
            var overlayBg = overlay.AddComponent<Image>();
            overlayBg.sprite = pixel;
            Theme(overlay, ThemeRole.Surface, 1f);
            Hlg(overlay, 0f, new RectOffset(40, 40, 40, 40), TextAnchor.MiddleCenter, true, true, false, false);

            var column = Node("Column", overlay.transform);
            Vlg(column, 24f, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleCenter, true, true, true, false);
            Le(column, minW: 0f, prefW: 880f, flexW: 0f);

            var splash = AppCard(column.transform, "SplashPanel");
            AddAppIcon(splash.transform);
            var splashTitle = Label(splash.transform, "Title", "Myth Army", 56f, true, ThemeRole.Text, 1f, 32f, 72f);
            var splashStatus = Label(splash.transform, "Status", "Loading...", 34f, false, ThemeRole.Text, 0.7f, 22f, 48f);

            var waiting = AppCard(column.transform, "WaitingPanel");
            AddAppIcon(waiting.transform);
            var waitingText = Label(waiting.transform, "Text", "Connecting to KruChaang...", 38f, true, ThemeRole.Text, 1f, 24f);

            var noHost = AppCard(column.transform, "NoHostPanel");
            var noHostTitle = Label(noHost.transform, "Title", "KruChaang did not answer", 46f, true, ThemeRole.Text, 1f, 28f);
            var noHostText = Label(noHost.transform, "Text", "Open Myth Army from the KruChaang app, or sign in here.", 32f, false, ThemeRole.Text, 0.75f);
            var noHostGoogle = WideButton(noHost.transform, "GoogleButton", "Continue with Google", ButtonStyle.Primary, out var noHostGoogleLabel);
            var noHostGuest = WideButton(noHost.transform, "GuestButton", "Play as guest", ButtonStyle.Outline, out var noHostGuestLabel);
            var noHostGuestHint = Label(noHost.transform, "GuestHint", "A guest is kept only in this browser", 26f, false, ThemeRole.Text, 0.6f);
            var noHostAuthError = Label(noHost.transform, "AuthError", string.Empty, 28f, false, ThemeRole.Negative, 1f);
            noHostAuthError.gameObject.SetActive(false);
            var noHostPreview = WideButton(noHost.transform, "PreviewButton", "Preview (dev)", ButtonStyle.Text, out var noHostPreviewLabel);

            var login = AppCard(column.transform, "LoginPanel");
            var loginTitle = Label(login.transform, "Title", "Sign in to play", 48f, true, ThemeRole.Text, 1f, 28f);
            var loginGoogle = WideButton(login.transform, "GoogleButton", "Continue with Google", ButtonStyle.Primary, out var loginGoogleLabel);
            var loginGuest = WideButton(login.transform, "GuestButton", "Play as guest", ButtonStyle.Outline, out var loginGuestLabel);
            var loginGuestHint = Label(login.transform, "GuestHint", "A guest is kept only in this browser", 26f, false, ThemeRole.Text, 0.6f);
            var loginAuthError = Label(login.transform, "AuthError", string.Empty, 28f, false, ThemeRole.Negative, 1f);
            loginAuthError.gameObject.SetActive(false);
            var loginPreview = WideButton(login.transform, "PreviewButton", "Preview (dev)", ButtonStyle.Text, out var loginPreviewLabel);

            var loading = AppCard(column.transform, "LoadingPanel");
            var loadingText = Label(loading.transform, "Text", "Loading...", 40f, true, ThemeRole.Text, 1f, 24f);

            var error = AppCard(column.transform, "ErrorPanel");
            var errorText = Label(error.transform, "Text", "Could not connect. Check the internet and try again.", 34f, false, ThemeRole.Text, 0.85f);
            var retryButton = WideButton(error.transform, "RetryButton", "Try again", ButtonStyle.Primary, out var retryLabel);

            var debugRoot = Node("DebugLabel", root.transform);
            var debugRect = (RectTransform)debugRoot.transform;
            debugRect.anchorMin = Vector2.zero;
            debugRect.anchorMax = new Vector2(1f, 0f);
            debugRect.pivot = new Vector2(0f, 0f);
            debugRect.offsetMin = new Vector2(16f, 16f);
            debugRect.offsetMax = new Vector2(-16f, 64f);
            var debugBg = debugRoot.AddComponent<Image>();
            debugBg.sprite = pixel;
            debugBg.raycastTarget = false;
            Fixed(debugRoot, new Color(0.08f, 0.08f, 0.12f, 0.78f));
            var debugText = Label(debugRoot.transform, "Text", string.Empty, 24f, false, ThemeRole.Fixed, 1f, 14f, 0f, true);
            debugText.GetComponent<ThemeColor>().Tint = Color.white;
            Stretch(debugText.gameObject, 12f, 0f);
            debugRoot.SetActive(false);

            var so = new SerializedObject(view);
            so.FindProperty("overlayRoot").objectReferenceValue = overlay;
            so.FindProperty("splashPanel").objectReferenceValue = splash;
            so.FindProperty("splashTitle").objectReferenceValue = splashTitle;
            so.FindProperty("splashStatus").objectReferenceValue = splashStatus;
            so.FindProperty("waitingPanel").objectReferenceValue = waiting;
            so.FindProperty("waitingText").objectReferenceValue = waitingText;
            so.FindProperty("noHostPanel").objectReferenceValue = noHost;
            so.FindProperty("noHostTitle").objectReferenceValue = noHostTitle;
            so.FindProperty("noHostText").objectReferenceValue = noHostText;
            so.FindProperty("noHostGoogleButton").objectReferenceValue = noHostGoogle;
            so.FindProperty("noHostGoogleLabel").objectReferenceValue = noHostGoogleLabel;
            so.FindProperty("noHostGuestButton").objectReferenceValue = noHostGuest;
            so.FindProperty("noHostGuestLabel").objectReferenceValue = noHostGuestLabel;
            so.FindProperty("noHostGuestHint").objectReferenceValue = noHostGuestHint;
            so.FindProperty("noHostAuthError").objectReferenceValue = noHostAuthError;
            so.FindProperty("noHostPreviewButton").objectReferenceValue = noHostPreview;
            so.FindProperty("noHostPreviewLabel").objectReferenceValue = noHostPreviewLabel;
            so.FindProperty("loginPanel").objectReferenceValue = login;
            so.FindProperty("loginTitle").objectReferenceValue = loginTitle;
            so.FindProperty("loginGoogleButton").objectReferenceValue = loginGoogle;
            so.FindProperty("loginGoogleLabel").objectReferenceValue = loginGoogleLabel;
            so.FindProperty("loginGuestButton").objectReferenceValue = loginGuest;
            so.FindProperty("loginGuestLabel").objectReferenceValue = loginGuestLabel;
            so.FindProperty("loginGuestHint").objectReferenceValue = loginGuestHint;
            so.FindProperty("loginAuthError").objectReferenceValue = loginAuthError;
            so.FindProperty("loginPreviewButton").objectReferenceValue = loginPreview;
            so.FindProperty("loginPreviewLabel").objectReferenceValue = loginPreviewLabel;
            so.FindProperty("loadingPanel").objectReferenceValue = loading;
            so.FindProperty("loadingText").objectReferenceValue = loadingText;
            so.FindProperty("errorPanel").objectReferenceValue = error;
            so.FindProperty("errorText").objectReferenceValue = errorText;
            so.FindProperty("retryButton").objectReferenceValue = retryButton;
            so.FindProperty("retryLabel").objectReferenceValue = retryLabel;
            so.FindProperty("debugLabelRoot").objectReferenceValue = debugRoot;
            so.FindProperty("debugLabelText").objectReferenceValue = debugText;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, AppPath);
            Object.DestroyImmediate(root);
        }

        static GameObject AppCard(Transform parent, string name)
        {
            var card = Node(name, parent);
            Card(card, 40f, 0.96f);
            Vlg(card, 24f, new RectOffset(40, 40, 44, 44), TextAnchor.MiddleCenter, true, true, true, false);
            return card;
        }

        static void AddAppIcon(Transform parent)
        {
            var icon = Node("Icon", parent);
            Le(icon, minW: 160f, minH: 160f, prefW: 160f, prefH: 160f);
            var image = icon.AddComponent<Image>();
            image.sprite = hutSprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }
    }
}
