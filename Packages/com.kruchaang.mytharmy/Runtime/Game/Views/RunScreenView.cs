using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythArmy
{
    public class RunScreenView : MonoBehaviour
    {
        [SerializeField] Button backButton;
        [SerializeField] Button startOverButton;
        [SerializeField] Button campButton;
        [SerializeField] TMP_Text backLabel;
        [SerializeField] TMP_Text startOverLabel;
        [SerializeField] TMP_Text campLabel;
        [SerializeField] TMP_Text waveText;
        [SerializeField] TMP_Text enemiesText;
        [SerializeField] RawImage field;
        [SerializeField] Image hpFill;
        [SerializeField] TMP_Text hpText;
        [SerializeField] GameObject bannerRoot;
        [SerializeField] TMP_Text bannerText;
        [SerializeField] TMP_Text armyTitle;
        [SerializeField] RectTransform armyArea;
        [SerializeField] UnitRowView[] rows;

        RunController controller;
        GameUi ui;
        int shownWave = -1;
        int shownEnemies = -1;
        int shownHp = -1;
        int shownBanner = -1;

        public RectTransform ArmyArea
        {
            get { return armyArea; }
        }

        public RectTransform FieldRect
        {
            get { return (RectTransform)field.transform; }
        }

        public UnitRowView[] Rows
        {
            get { return rows; }
        }

        public void Bind(RunController controller, GameUi ui, Action onBack, Action onStartOver, Action onCamp,
            Action<int> onAnswer)
        {
            this.controller = controller;
            this.ui = ui;
            ui.Style(transform);
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(() => onBack());
            startOverButton.onClick.RemoveAllListeners();
            startOverButton.onClick.AddListener(() => onStartOver());
            campButton.onClick.RemoveAllListeners();
            campButton.onClick.AddListener(() => onCamp());
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i].Bind(controller, ui, i, onAnswer);
            }

            RefreshAll();
        }

        public void SetBackVisible(bool visible)
        {
            backButton.gameObject.SetActive(visible);
        }

        public void SetField(Texture texture)
        {
            if (field.texture != texture)
            {
                field.texture = texture;
            }
        }

        public void RefreshAll()
        {
            backLabel.text = ui.Text(MythArmyTexts.ButtonBack);
            startOverLabel.text = ui.Text(MythArmyTexts.StartOver);
            campLabel.text = ui.Text(MythArmyTexts.CampTitle);
            armyTitle.text = ui.Text(MythArmyTexts.Army);
            shownWave = -1;
            shownEnemies = -1;
            shownHp = -1;
            shownBanner = -1;
            RefreshRows();
            RefreshLive();
        }

        public void RefreshRows()
        {
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i].Refresh();
            }
        }

        public void RefreshLive()
        {
            var world = controller.World;
            var wave = controller.Wave;
            if (wave != shownWave)
            {
                shownWave = wave;
                waveText.text = ui.Text(MythArmyTexts.Wave, wave);
            }

            var left = world.EnemiesLeft;
            if (left != shownEnemies)
            {
                shownEnemies = left;
                enemiesText.text = ui.Text(MythArmyTexts.EnemiesLeft, left);
            }

            var hp = (int)Math.Ceiling(world.BaseHp);
            if (hp != shownHp)
            {
                shownHp = hp;
                hpText.text = $"{hp} / {(int)world.MaxBaseHp}";
            }

            hpFill.fillAmount = world.MaxBaseHp > 0f ? world.BaseHp / world.MaxBaseHp : 0f;
            var banner = controller.Phase == RunPhase.Banner;
            if (bannerRoot.activeSelf != banner)
            {
                bannerRoot.SetActive(banner);
            }

            if (banner && shownBanner != controller.BannerWave)
            {
                shownBanner = controller.BannerWave;
                bannerText.text = ui.Text(MythArmyTexts.WaveCleared, controller.BannerWave);
            }
        }
    }
}
