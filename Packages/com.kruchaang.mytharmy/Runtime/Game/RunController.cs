using System;
using UnityEngine;

namespace MythArmy
{
    public enum RunPhase
    {
        Playing,
        Banner,
        Fell
    }

    public enum RowStatus
    {
        Available,
        Locked,
        Capped
    }

    public enum LockReason
    {
        None,
        PreviousLevel,
        NeedsPlayedWords,
        NeedsPlayedSentences,
        Unsupported,
        NoContent
    }

    public struct RowState
    {
        public RowStatus Status;
        public LockReason Reason;
        public int PreviousTier;
        public int RequiredLevel;
        public int MinWords;
    }

    public enum UnlockMode
    {
        Unlock,
        ComingSoon,
        SignIn
    }

    public struct PaywallInfo
    {
        public UnlockMode Mode;
    }

    public class RunController : IDisposable
    {
        public const string ProductId = "mytharmy.full";

        readonly IGameServices services;
        readonly MythArmyConfig config;
        MythArmySave save;
        IQuestionSession session;
        int sessionTier = -1;
        RectTransform armyArea;
        bool unlocked;
        bool paywallRaised;
        bool signInNeeded;
        bool purchasing;
        float bannerTimer;
        int bannerWave;
        bool disposed;

        public Action<Action> FlushThen;
        public bool Paused { get; set; }
        public BattleWorld World { get; private set; }
        public RunPhase Phase { get; private set; }
        public MythArmySave Save { get { return save; } }
        public MythArmyConfig Config { get { return config; } }
        public int Wave { get { return save.Run.Wave; } }
        public int BannerWave { get { return bannerWave; } }
        public bool IsUnlocked { get { return unlocked; } }
        public int OpenTier { get { return session != null && session.IsOpen ? sessionTier : -1; } }
        public int TierCount { get { return config.Units.Length; } }

        public bool IsCapped
        {
            get { return RunRules.IsCapped(save.Run, config.Meta.RunLevelCap, unlocked); }
        }

        public MapSettings CurrentMap
        {
            get { return config.Maps[(save.Run.Wave - 1) % config.Maps.Length]; }
        }

        public int StartOverPoints
        {
            get { return RunRules.PointsFor(save.Run, config.Meta); }
        }

        public event Action Changed;
        public event Action<int> WaveStarted;
        public event Action<int> WaveCleared;
        public event Action Fell;
        public event Action PaywallRequested;
        public event Action<string, int> AchievementGranted;
        public event Action Unlocked;
        public event Action<PurchaseOutcome> PurchaseFinished;
        public event Action Reloaded;
        public event Action CampRequested;

        public RunController(IGameServices services, MythArmyConfig config)
        {
            this.services = services;
            FlushThen = then =>
            {
                services.Save.Flush();
                then();
            };
            this.config = config;
            save = services.Save.Load();
            unlocked = services.Entitlements.Has(ProductId);
            services.Entitlements.Changed += OnEntitlementChanged;
            services.Save.Reloaded += OnSaveReloaded;
            services.Questions.AvailabilityChanged += OnAvailabilityChanged;
            StartWave(save.Run.Wave);
        }

        public void SetArmyArea(RectTransform area)
        {
            armyArea = area;
        }

        public void Tick(float deltaTime)
        {
            if (disposed || Paused || Phase == RunPhase.Fell)
            {
                return;
            }

            if (Phase == RunPhase.Banner)
            {
                bannerTimer -= deltaTime;
                if (bannerTimer <= 0f)
                {
                    StartWave(save.Run.Wave);
                    Changed?.Invoke();
                }

                return;
            }

            World.Step(deltaTime);
            for (var i = 0; i < World.EventCount; i++)
            {
                if (World.EventAt(i).Type == BattleEventType.BossKilled)
                {
                    Grant(Achievements.Evaluate(save.Run, save.Meta, AchievementEvent.BossKilled()));
                }
            }

            if (World.Result == BattleResult.Cleared)
            {
                OnWaveCleared();
            }
            else if (World.Result == BattleResult.Fell)
            {
                OnFell();
            }
        }

        public RowState GetRow(int tier)
        {
            var row = new RowState { PreviousTier = tier - 1, RequiredLevel = config.Battle.UnlockLevel };
            var preset = config.Presets[tier];
            if (tier > 0 && save.Run.UnitLevels[tier - 1] < config.Battle.UnlockLevel)
            {
                row.Status = RowStatus.Locked;
                row.Reason = LockReason.PreviousLevel;
                return row;
            }

            var availability = services.Questions.GetAvailability(preset);
            if (!availability.IsAvailable)
            {
                row.Status = RowStatus.Locked;
                row.MinWords = availability.MinWords;
                row.Reason = availability.State == QuestionAvailabilityState.NeedsPlayedWords
                    ? LockReason.NeedsPlayedWords
                    : availability.State == QuestionAvailabilityState.NeedsPlayedSentences
                        ? LockReason.NeedsPlayedSentences
                        : availability.State == QuestionAvailabilityState.NoContent
                            ? LockReason.NoContent
                            : LockReason.Unsupported;
                return row;
            }

            row.Status = IsCapped ? RowStatus.Capped : RowStatus.Available;
            return row;
        }

        public PaywallInfo GetPaywall()
        {
            var offer = services.Entitlements.GetUnlock(ProductId);
            var mode = !offer.CanPurchase
                ? UnlockMode.ComingSoon
                : offer.NeedsSignIn || signInNeeded || services.Player.IsGuest ? UnlockMode.SignIn : UnlockMode.Unlock;
            return new PaywallInfo { Mode = mode };
        }

        public void OpenQuestion(int tier)
        {
            if (disposed || Phase == RunPhase.Fell || tier < 0 || tier >= TierCount)
            {
                return;
            }

            var row = GetRow(tier);
            if (row.Status == RowStatus.Capped)
            {
                PaywallRequested?.Invoke();
                return;
            }

            if (row.Status != RowStatus.Available && row.Reason != LockReason.NoContent)
            {
                return;
            }

            if (row.Reason == LockReason.NoContent && IsCapped)
            {
                PaywallRequested?.Invoke();
                return;
            }

            var opened = services.Questions.Open(config.Presets[tier], armyArea);
            if (opened == null)
            {
                if (row.Reason == LockReason.NoContent)
                {
                    Changed?.Invoke();
                }

                return;
            }

            session = opened;
            sessionTier = tier;
            opened.Answered += OnAnswered;
            opened.Closed += OnSessionClosed;
            Changed?.Invoke();
        }

        public void RequestUnlock()
        {
            var info = GetPaywall();
            if (info.Mode == UnlockMode.ComingSoon)
            {
                return;
            }

            if (info.Mode == UnlockMode.SignIn)
            {
                Store();
                FlushThen(services.RequestSignIn);
                return;
            }

            if (purchasing)
            {
                return;
            }

            purchasing = true;
            services.Entitlements.Purchase(ProductId, OnPurchased);
        }

        public int StartOver()
        {
            CloseSession();
            var points = RunRules.StartOver(save.Run, save.Meta, config.Meta);
            Grant(Achievements.Evaluate(save.Run, save.Meta, AchievementEvent.StartedOver()));
            paywallRaised = false;
            StartWave(1);
            Store();
            services.Save.Flush();
            Changed?.Invoke();
            CampRequested?.Invoke();
            return points;
        }

        public void Retry()
        {
            if (Phase != RunPhase.Fell)
            {
                return;
            }

            StartWave(save.Run.Wave);
            Changed?.Invoke();
        }

        public bool BuyRank(int tier)
        {
            if (tier < 0 || tier >= TierCount || !MetaRules.BuyRank(save.Meta, config.Meta, tier))
            {
                return false;
            }

            World.SetUnit(tier, save.Run.UnitLevels[tier], save.Meta.Ranks[tier]);
            Store();
            services.Save.Flush();
            Changed?.Invoke();
            return true;
        }

        public bool HasStandaloneAccount => services.HasStandaloneAccount;
        public bool IsGuest => services.Player.IsGuest;

        public void ContinueWithGoogle()
        {
            services.ContinueWithGoogle();
        }

        public void SignOut()
        {
            services.SignOut();
        }

        public void RefreshAccount()
        {
            Changed?.Invoke();
        }

        public void Store()
        {
            services.Save.MarkChanged(save);
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            purchasing = false;
            services.Entitlements.Changed -= OnEntitlementChanged;
            services.Save.Reloaded -= OnSaveReloaded;
            services.Questions.AvailabilityChanged -= OnAvailabilityChanged;
            CloseSession();
        }

        void StartWave(int wave)
        {
            save.Run.Wave = wave;
            World = new BattleWorld(config.Battle, config.Units, config.Enemies, config.Waves, config.Meta, wave,
                save.Run.UnitLevels, save.Meta.Ranks);
            Phase = RunPhase.Playing;
            WaveStarted?.Invoke(wave);
        }

        void OnWaveCleared()
        {
            var wave = World.Wave;
            RunRules.WaveCleared(save.Run, save.Meta, wave);
            Grant(Achievements.Evaluate(save.Run, save.Meta, AchievementEvent.WaveCleared(wave)));
            Store();
            bannerWave = wave;
            bannerTimer = config.Battle.WaveBannerSeconds;
            Phase = RunPhase.Banner;
            WaveCleared?.Invoke(wave);
            Changed?.Invoke();
        }

        void OnFell()
        {
            CloseSession();
            Phase = RunPhase.Fell;
            Store();
            Fell?.Invoke();
            Changed?.Invoke();
        }

        void OnAnswered(AnswerResult result)
        {
            if (disposed || Phase == RunPhase.Fell)
            {
                return;
            }

            var run = save.Run;
            var meta = save.Meta;
            var tier = sessionTier;
            var isSentence = result.Kind == QuestionKind.BuildSentence;
            var wasCapped = IsCapped;
            RunRules.RecordAnswer(run, meta, result.IsCorrect, isSentence);
            if (result.IsCorrect)
            {
                if (!wasCapped)
                {
                    RunRules.Upgrade(run, tier);
                    World.SetUnit(tier, run.UnitLevels[tier], meta.Ranks[tier]);
                    Grant(Achievements.Evaluate(run, meta,
                        AchievementEvent.LevelUp(Stats.Stars(config.Battle, run.UnitLevels[tier]))));
                }

                World.ApplyAnswer(true);
                Grant(Achievements.Evaluate(run, meta, AchievementEvent.CorrectAnswer(isSentence)));
            }
            else
            {
                World.ApplyAnswer(false);
            }

            Store();
            if (World.Result == BattleResult.Fell)
            {
                OnFell();
                return;
            }

            if (IsCapped && !paywallRaised)
            {
                paywallRaised = true;
                CloseSession();
                PaywallRequested?.Invoke();
            }

            Changed?.Invoke();
        }

        void OnSessionClosed()
        {
            if (session != null && !session.IsOpen)
            {
                session = null;
                sessionTier = -1;
                Changed?.Invoke();
            }
        }

        void CloseSession()
        {
            var current = session;
            if (current == null)
            {
                return;
            }

            current.Answered -= OnAnswered;
            current.Closed -= OnSessionClosed;
            session = null;
            sessionTier = -1;
            current.Close();
        }

        void OnPurchased(PurchaseOutcome result)
        {
            purchasing = false;
            if (disposed)
            {
                return;
            }

            if (result == PurchaseOutcome.Success)
            {
                RefreshEntitlement();
                if (unlocked)
                {
                    Store();
                    services.Save.Flush();
                }
                else
                {
                    result = PurchaseOutcome.Failed;
                }
            }
            else if (result == PurchaseOutcome.SignInNeeded)
            {
                signInNeeded = true;
            }

            PurchaseFinished?.Invoke(result);
            Changed?.Invoke();
        }

        void OnAvailabilityChanged()
        {
            if (!disposed)
            {
                Changed?.Invoke();
            }
        }

        void OnSaveReloaded(MythArmySave loaded)
        {
            if (disposed)
            {
                return;
            }

            CloseSession();
            save = loaded;
            paywallRaised = false;
            StartWave(save.Run.Wave);
            Reloaded?.Invoke();
            Changed?.Invoke();
        }

        void OnEntitlementChanged(string productId)
        {
            if (productId == ProductId)
            {
                RefreshEntitlement();
                Changed?.Invoke();
            }
        }

        void RefreshEntitlement()
        {
            var has = services.Entitlements.Has(ProductId);
            if (has == unlocked)
            {
                return;
            }

            unlocked = has;
            paywallRaised = false;
            if (has)
            {
                Unlocked?.Invoke();
            }
        }

        void Grant(System.Collections.Generic.List<string> ids)
        {
            for (var i = 0; i < ids.Count; i++)
            {
                AchievementGranted?.Invoke(ids[i], Achievements.PointsOf(ids[i]));
            }
        }
    }
}
