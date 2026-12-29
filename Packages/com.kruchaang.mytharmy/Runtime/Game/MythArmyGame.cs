using UnityEngine;

namespace MythArmy
{
    public class MythArmyGame : MonoBehaviour
    {
        [SerializeField] MythArmyConfig config;
        [SerializeField] GameTheme theme;
        [SerializeField] Material batchMaterial;
        [SerializeField] MythArmyAtlasRects atlasRects;
        [SerializeField] RunScreenView runScreen;
        [SerializeField] FellPanelView fellPanel;
        [SerializeField] PaywallPanelView paywallPanel;
        [SerializeField] StartOverConfirmView startOverConfirm;
        [SerializeField] CampView camp;
        [SerializeField] ToastView toast;

        IGameServices services;
        GameUi ui;
        RunController controller;
        PackedAtlas atlas;
        BattleRenderer battleRenderer;
        GameExit gameExit;
        Canvas canvas;
        int fieldWidth;
        int fieldHeight;

        public bool FillCaps { get; set; }

        public RunController Controller
        {
            get { return controller; }
        }

        public RunScreenView RunScreen
        {
            get { return runScreen; }
        }

        public PaywallPanelView PaywallPanel
        {
            get { return paywallPanel; }
        }

        public FellPanelView FellPanel
        {
            get { return fellPanel; }
        }

        public StartOverConfirmView StartOverConfirm
        {
            get { return startOverConfirm; }
        }

        public CampView Camp
        {
            get { return camp; }
        }

        public ToastView Toast
        {
            get { return toast; }
        }

        public BattleRenderer Renderer
        {
            get { return battleRenderer; }
        }

        public void Launch(IGameServices services, RectTransform root)
        {
            this.services = services;
            var rect = (RectTransform)transform;
            if (rect.parent != root)
            {
                rect.SetParent(root, false);
            }

            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            ui = new GameUi(services.Texts, theme);
            controller = new RunController(services, config);
            controller.SetArmyArea(runScreen.ArmyArea);
            atlas = new PackedAtlas(atlasRects);
            battleRenderer = new BattleRenderer(config.Battle, atlas, batchMaterial);
            battleRenderer.SetMap(controller.CurrentMap);
            runScreen.Bind(controller, ui, OnBack, OpenStartOver, OpenCamp, controller.OpenQuestion);
            fellPanel.Bind(controller, ui, OnRetry, OpenStartOver, controller.RequestUnlock);
            paywallPanel.Bind(controller, ui, controller.RequestUnlock, OpenStartOver, paywallPanel.Hide);
            startOverConfirm.Bind(controller, ui, OnConfirmStartOver, startOverConfirm.Hide);
            camp.Bind(controller, ui, camp.Hide);
            toast.Bind(ui);
            controller.Changed += OnChanged;
            controller.WaveStarted += OnWaveStarted;
            controller.Fell += OnFell;
            controller.PaywallRequested += OnPaywallRequested;
            controller.AchievementGranted += OnAchievement;
            controller.Unlocked += OnUnlocked;
            controller.Reloaded += OnReloaded;
            controller.PurchaseFinished += OnPurchaseFinished;
            controller.CampRequested += OpenCamp;
            services.Texts.Changed += OnLanguageChanged;
            gameExit = new GameExit(services.Save, services.Exit, services.FlushProgress, () => services.IsFlushingProgress);
            controller.FlushThen = gameExit.FlushThen;
            canvas = runScreen.GetComponentInParent<Canvas>();
            RefreshHosted();
            ResizeField();
        }

        public void SetPaused(bool value)
        {
            if (controller != null)
            {
                controller.Paused = value;
            }
        }

        public void RequestExit(string reason)
        {
            if (controller != null)
            {
                controller.Store();
                gameExit.Request(reason);
            }
        }

        public void Store()
        {
            if (controller != null)
            {
                controller.Store();
            }
        }

        public void RefreshHosted()
        {
            runScreen.SetBackVisible(services.IsHosted);
        }

        public void End()
        {
            if (controller == null)
            {
                return;
            }

            services.Texts.Changed -= OnLanguageChanged;
            controller.Store();
            services.Save.Flush();
            controller.Dispose();
            controller = null;
            battleRenderer.Dispose();
            battleRenderer = null;
            atlas = null;
        }

        void Update()
        {
            if (controller == null)
            {
                return;
            }

            var dt = Time.unscaledDeltaTime;
            gameExit.Tick(dt);
            if (controller.Paused)
            {
                return;
            }

            if (FillCaps)
            {
                TopUp();
            }

            controller.Tick(dt);
            ResizeField();
            battleRenderer.Render(controller.World, dt);
            runScreen.SetField(battleRenderer.Target);
            runScreen.RefreshLive();
            toast.Tick(dt);
        }

        void OnDestroy()
        {
            if (controller != null)
            {
                End();
            }
        }

        void TopUp()
        {
            var world = controller.World;
            var battle = config.Battle;
            world.BaseHp = 1e9f;
            for (var i = 0; world.Units.Count < battle.MaxUnits; i++)
            {
                world.AddUnit(i % 8, 40f + (i * 7919 % 6000) * 0.01f);
            }

            for (var i = 0; world.Enemies.Count < battle.MaxEnemies; i++)
            {
                world.AddEnemy(i % 4, (i * 104729 % 4000) * 0.01f);
            }
        }

        void ResizeField()
        {
            var rect = runScreen.FieldRect.rect;
            var scale = canvas != null ? canvas.scaleFactor : 1f;
            var width = Mathf.Max(1, Mathf.RoundToInt(rect.width * scale));
            var height = Mathf.Max(1, Mathf.RoundToInt(rect.height * scale));
            if (width != fieldWidth || height != fieldHeight)
            {
                fieldWidth = width;
                fieldHeight = height;
                battleRenderer.Resize(width, height);
            }
        }

        void OnBack()
        {
            RequestExit("player");
        }

        void OpenStartOver()
        {
            startOverConfirm.Show();
        }

        void OpenCamp()
        {
            camp.Show();
        }

        void OnConfirmStartOver()
        {
            startOverConfirm.Hide();
            fellPanel.Hide();
            paywallPanel.Hide();
            controller.StartOver();
        }

        void OnRetry()
        {
            fellPanel.Hide();
            controller.Retry();
        }

        void OnChanged()
        {
            runScreen.RefreshRows();
            RefreshPanel(fellPanel);
            RefreshPanel(paywallPanel);
            RefreshPanel(startOverConfirm);
            RefreshPanel(camp);
        }

        static void RefreshPanel(PanelView panel)
        {
            if (panel.IsShown)
            {
                panel.Refresh();
            }
        }

        void OnWaveStarted(int wave)
        {
            if (battleRenderer != null)
            {
                battleRenderer.SetMap(controller.CurrentMap);
            }
        }

        void OnFell()
        {
            fellPanel.Show();
        }

        void OnPaywallRequested()
        {
            paywallPanel.Show();
        }

        void OnAchievement(string id, int points)
        {
            toast.Show(ui.Text(MythArmyTexts.AchievementToast, ui.Text(MythArmyTexts.AchievementKey(id)), points));
        }

        void OnUnlocked()
        {
            toast.Show(ui.Text(MythArmyTexts.Unlocked));
            paywallPanel.Hide();
        }

        void OnPurchaseFinished(PurchaseOutcome result)
        {
            if (result == PurchaseOutcome.Success)
            {
                return;
            }

            if (paywallPanel.IsShown)
            {
                paywallPanel.ShowResult(result);
            }
            else if (fellPanel.IsShown && PaywallPanelView.MessageKey(result) != null)
            {
                toast.Show(ui.Text(PaywallPanelView.MessageKey(result)));
            }
        }

        void OnReloaded()
        {
            fellPanel.Hide();
            paywallPanel.Hide();
            startOverConfirm.Hide();
        }

        void OnLanguageChanged()
        {
            runScreen.RefreshAll();
            RefreshPanel(fellPanel);
            RefreshPanel(paywallPanel);
            RefreshPanel(startOverConfirm);
            RefreshPanel(camp);
        }
    }
}
