using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace MythArmy.Game.Tests
{
    public class RunControllerTests
    {
        FakeGameServices host;
        MythArmyConfig config;
        GameObject area;
        RunController controller;
        int paywalls;
        int fells;
        int camps;
        readonly List<string> achievements = new List<string>();
        readonly List<PurchaseOutcome> purchases = new List<PurchaseOutcome>();

        [SetUp]
        public void SetUp()
        {
            host = new FakeGameServices();
            config = ScriptableObject.CreateInstance<MythArmyConfig>();
            area = new GameObject("Area", typeof(RectTransform));
            paywalls = 0;
            fells = 0;
            camps = 0;
            achievements.Clear();
            purchases.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            if (controller != null)
            {
                controller.Dispose();
                controller = null;
            }

            Object.DestroyImmediate(area);
            Object.DestroyImmediate(config);
        }

        void Start(int[] levels, int wave = 1, int bestWave = 0)
        {
            var save = new MythArmySave();
            for (var i = 0; i < levels.Length; i++)
            {
                save.Run.UnitLevels[i] = levels[i];
            }

            save.Run.Wave = wave;
            save.Run.BestWaveInRun = bestWave;
            Preload(save);
            Create();
        }

        void Preload(MythArmySave save)
        {
            host.FakeSave.Preload(save);
        }

        void Create()
        {
            controller = new RunController(host, config);
            controller.SetArmyArea((RectTransform)area.transform);
            controller.PaywallRequested += () => paywalls++;
            controller.Fell += () => fells++;
            controller.CampRequested += () => camps++;
            controller.AchievementGranted += (id, points) => achievements.Add(id);
            controller.PurchaseFinished += purchases.Add;
        }

        static int[] Levels(params int[] levels)
        {
            return levels;
        }

        MythArmySave Stored()
        {
            return host.FakeSave.Load();
        }

        [Test]
        public void CorrectAnswerOnTier2RaisesItsLevelAndHeals()
        {
            Start(Levels(3, 1));
            controller.World.BaseHp = 100f;
            controller.OpenQuestion(1);
            Assert.IsNotNull(host.FakeQuestions.LastSession);
            host.FakeQuestions.AnswerNext(true);
            Assert.AreEqual(2, controller.Save.Run.UnitLevels[1]);
            Assert.AreEqual(2, controller.World.UnitLevels[1]);
            Assert.AreEqual(110f, controller.World.BaseHp, 0.001f);
            Assert.AreEqual(1, controller.Save.Run.CorrectInRun);
            Assert.AreEqual(1, controller.Save.Meta.TotalCorrect);
        }

        [Test]
        public void WrongAnswerDamagesTheBaseAndKeepsTheLevel()
        {
            Start(Levels(3, 1));
            controller.OpenQuestion(1);
            host.FakeQuestions.AnswerNext(false);
            Assert.AreEqual(1, controller.Save.Run.UnitLevels[1]);
            Assert.AreEqual(180f, controller.World.BaseHp, 0.001f);
            Assert.AreEqual(0, controller.Save.Run.Streak);
        }

        [Test]
        public void SentenceAnswerCountsAsSentence()
        {
            Start(Levels(3, 3, 3, 1));
            controller.OpenQuestion(3);
            host.FakeQuestions.AnswerNext(true);
            Assert.AreEqual(1, controller.Save.Meta.TotalSentenceCorrect);
        }

        [Test]
        public void LockedRowReasonFollowsPreviousLevelThenAvailability()
        {
            Start(Levels(2));
            var row = controller.GetRow(1);
            Assert.AreEqual(RowStatus.Locked, row.Status);
            Assert.AreEqual(LockReason.PreviousLevel, row.Reason);
            Assert.AreEqual(0, row.PreviousTier);
            Assert.AreEqual(3, row.RequiredLevel);
            controller.OpenQuestion(1);
            Assert.IsNull(host.FakeQuestions.LastSession);
        }

        [Test]
        public void LockedRowReasonFollowsTheHostAvailability()
        {
            Start(Levels(3, 3, 3, 3, 3, 3, 3, 0));
            Assert.AreEqual(RowStatus.Available, controller.GetRow(6).Status);
            host.FakeQuestions.SetAvailability(config.Presets[6],
                new QuestionAvailability(QuestionAvailabilityState.NeedsPlayedSentences, 4));
            var row = controller.GetRow(6);
            Assert.AreEqual(RowStatus.Locked, row.Status);
            Assert.AreEqual(LockReason.NeedsPlayedSentences, row.Reason);
            Assert.AreEqual(4, row.MinWords);
            host.FakeQuestions.SetAvailability(config.Presets[1],
                new QuestionAvailability(QuestionAvailabilityState.NeedsPlayedWords));
            Assert.AreEqual(LockReason.NeedsPlayedWords, controller.GetRow(1).Reason);
            host.FakeQuestions.SetAvailability(config.Presets[1],
                new QuestionAvailability(QuestionAvailabilityState.Unsupported));
            Assert.AreEqual(LockReason.Unsupported, controller.GetRow(1).Reason);
            controller.OpenQuestion(6);
            Assert.IsNull(host.FakeQuestions.LastSession);
            host.FakeQuestions.SetAvailability(config.Presets[6],
                new QuestionAvailability(QuestionAvailabilityState.Available));
            Assert.AreEqual(RowStatus.Available, controller.GetRow(6).Status);
        }

        [Test]
        public void ReachingTheCapUpgradesClosesTheSessionAndRequestsThePaywallOnce()
        {
            Start(Levels(50, 49));
            controller.OpenQuestion(1);
            var session = host.FakeQuestions.LastSession;
            host.FakeQuestions.AnswerNext(true);
            Assert.AreEqual(50, controller.Save.Run.UnitLevels[1]);
            Assert.AreEqual(100, RunRules.LevelSum(controller.Save.Run));
            Assert.IsFalse(session.IsOpen);
            Assert.AreEqual(1, paywalls);
            host.FakeQuestions.AnswerNext(true);
            Assert.AreEqual(1, paywalls);
            Assert.AreEqual(50, controller.Save.Run.UnitLevels[1]);
        }

        [Test]
        public void CappedRowsOpenThePaywallInsteadOfAQuestion()
        {
            Start(Levels(50, 50));
            Assert.IsTrue(controller.IsCapped);
            Assert.AreEqual(RowStatus.Capped, controller.GetRow(1).Status);
            controller.OpenQuestion(1);
            Assert.AreEqual(1, paywalls);
            Assert.IsNull(host.FakeQuestions.LastSession);
            controller.OpenQuestion(0);
            Assert.AreEqual(2, paywalls);
        }

        [Test]
        public void GrantingTheProductRemovesTheCapAndAnswersGoPast100()
        {
            Start(Levels(50, 50));
            host.FakeEntitlements.Grant(RunController.ProductId);
            Assert.IsFalse(controller.IsCapped);
            Assert.IsTrue(controller.IsUnlocked);
            Assert.AreEqual(RowStatus.Available, controller.GetRow(1).Status);
            controller.OpenQuestion(1);
            host.FakeQuestions.AnswerNext(true);
            host.FakeQuestions.AnswerNext(true);
            Assert.AreEqual(52, controller.Save.Run.UnitLevels[1]);
            Assert.AreEqual(102, RunRules.LevelSum(controller.Save.Run));
            Assert.AreEqual(0, paywalls);
        }

        [Test]
        public void PurchaseSuccessRemovesTheCap()
        {
            Start(Levels(50, 50));
            controller.RequestUnlock();
            Assert.AreEqual(PurchaseOutcome.Success, purchases[0]);
            Assert.IsFalse(controller.IsCapped);
            Assert.IsTrue(host.FakeEntitlements.Has(RunController.ProductId));
        }

        [Test]
        public void Purchase_SuccessOwned_Unlocks()
        {
            Start(Levels(50, 50));
            controller.RequestUnlock();
            Assert.AreEqual(new[] { PurchaseOutcome.Success }, purchases.ToArray());
            Assert.IsTrue(controller.IsUnlocked);
            Assert.IsFalse(controller.IsCapped);
        }

        [Test]
        public void Purchase_SuccessNotOwned_StaysCapped()
        {
            Start(Levels(50, 50));
            host.FakeEntitlements.GrantOnSuccess = false;
            controller.RequestUnlock();
            Assert.AreEqual(new[] { PurchaseOutcome.Failed }, purchases.ToArray());
            Assert.IsFalse(controller.IsUnlocked);
            Assert.IsTrue(controller.IsCapped);
        }

        [Test]
        public void Purchase_SignInNeeded_SwitchesToSignIn()
        {
            Start(Levels(50, 50));
            host.FakeEntitlements.OutcomeToReturn = PurchaseOutcome.SignInNeeded;
            Assert.AreEqual(UnlockMode.Unlock, controller.GetPaywall().Mode);
            controller.RequestUnlock();
            Assert.AreEqual(new[] { PurchaseOutcome.SignInNeeded }, purchases.ToArray());
            Assert.AreEqual(UnlockMode.SignIn, controller.GetPaywall().Mode);
            Assert.IsTrue(controller.IsCapped);
        }

        [Test]
        public void SaveReloaded_RebuildsRunFromLoadedSave()
        {
            Start(Levels(3, 1), 2, 1);
            controller.OpenQuestion(1);
            var session = host.FakeQuestions.LastSession;
            var loaded = new MythArmySave();
            loaded.Run.UnitLevels[0] = 9;
            loaded.Run.UnitLevels[1] = 4;
            loaded.Run.Wave = 5;
            loaded.Meta.Points = 30;
            var waves = new List<int>();
            controller.WaveStarted += waves.Add;
            host.FakeSave.RaiseReloaded(loaded);
            Assert.AreEqual(5, controller.Wave);
            Assert.AreEqual(5, controller.World.Wave);
            Assert.AreEqual(0f, controller.World.Time);
            Assert.AreEqual(9, controller.Save.Run.UnitLevels[0]);
            Assert.AreEqual(9, controller.World.UnitLevels[0]);
            Assert.AreEqual(4, controller.World.UnitLevels[1]);
            Assert.AreEqual(30, controller.Save.Meta.Points);
            Assert.AreEqual(RunPhase.Playing, controller.Phase);
            Assert.AreEqual(new[] { 5 }, waves.ToArray());
            Assert.IsFalse(session.IsOpen);
        }

        [Test]
        public void CancelledAndFailedPurchasesKeepTheCap()
        {
            Start(Levels(50, 50));
            host.FakeEntitlements.OutcomeToReturn = PurchaseOutcome.Cancelled;
            controller.RequestUnlock();
            host.FakeEntitlements.OutcomeToReturn = PurchaseOutcome.Failed;
            controller.RequestUnlock();
            Assert.AreEqual(new[] { PurchaseOutcome.Cancelled, PurchaseOutcome.Failed }, purchases.ToArray());
            Assert.IsTrue(controller.IsCapped);
        }

        [Test]
        public void CannotPurchaseReportsComingSoonAndStartsNothing()
        {
            Start(Levels(50, 50));
            host.FakeEntitlements.CanPurchase = false;
            Assert.AreEqual(UnlockMode.ComingSoon, controller.GetPaywall().Mode);
            host.FakePlayer.IsGuest = true;
            Assert.AreEqual(UnlockMode.ComingSoon, controller.GetPaywall().Mode);
            var signIns = 0;
            host.SignInRequested += () => signIns++;
            controller.RequestUnlock();
            Assert.AreEqual(0, signIns);
            Assert.AreEqual(0, purchases.Count);
            Assert.IsTrue(controller.IsCapped);
        }

        [Test]
        public void PaywallOffersUnlockToASignedInPlayer()
        {
            Start(Levels(50, 50));
            Assert.AreEqual(UnlockMode.Unlock, controller.GetPaywall().Mode);
        }

        [Test]
        public void GuestUnlockFlushesTheSlotAndRequestsSignInWithoutPurchase()
        {
            Start(Levels(50, 50));
            host.FakePlayer.IsGuest = true;
            Assert.AreEqual(UnlockMode.SignIn, controller.GetPaywall().Mode);
            var flushesAtSignIn = -1;
            host.SignInRequested += () => flushesAtSignIn = host.FakeSave.FlushCount;
            controller.RequestUnlock();
            Assert.GreaterOrEqual(flushesAtSignIn, 1);
            Assert.AreEqual(0, purchases.Count);
            Assert.IsFalse(host.FakeEntitlements.Has(RunController.ProductId));
            Assert.AreEqual(100, RunRules.LevelSum(Stored().Run));
        }

        [Test]
        public void NoContent_AnswerTapRetriesAndRowsRefresh()
        {
            var content = new TestContent();
            content.AddWords(5);
            var progress = new ProgressLog();
            progress.Set(false, TestContent.Entry(TestContent.Key(0), 0));
            var source = new FakeContentSource { Progress = progress, LoadOnRetry = content };
            host.QuestionsOverride = new QuestionService(new FakeQuestionPanel(), source, host.FakePlayer, host.FakeTexts, host.FakeAudio, 50, 1f);
            Start(Levels(3));
            var row = controller.GetRow(0);
            Assert.AreEqual(RowStatus.Locked, row.Status);
            Assert.AreEqual(LockReason.NoContent, row.Reason);
            controller.OpenQuestion(0);
            Assert.AreEqual(1, source.RetryCount);
            Assert.AreEqual(RowStatus.Available, controller.GetRow(0).Status);
            Assert.AreEqual(0, controller.OpenTier);
        }

        [Test]
        public void NoContent_Capped_OpensPaywallNotQuestion()
        {
            var content = new TestContent();
            content.AddWords(5);
            var progress = new ProgressLog();
            progress.Set(false, TestContent.Entry(TestContent.Key(0), 0));
            var source = new FakeContentSource { Progress = progress, LoadOnRetry = content };
            host.QuestionsOverride = new QuestionService(new FakeQuestionPanel(), source, host.FakePlayer, host.FakeTexts, host.FakeAudio, 50, 1f);
            Start(Levels(50, 50));
            controller.OpenQuestion(0);
            Assert.AreEqual(1, paywalls);
            Assert.AreEqual(-1, controller.OpenTier);
            Assert.AreEqual(0, source.RetryCount);
        }

        [Test]
        public void NoContent_LoadedEventRefreshesRows()
        {
            var source = new FakeContentSource { Progress = new ProgressLog() };
            host.QuestionsOverride = new QuestionService(new FakeQuestionPanel(), source, host.FakePlayer, host.FakeTexts, host.FakeAudio, 50, 1f);
            Start(Levels(3));
            var changes = 0;
            controller.Changed += () => changes++;
            Assert.AreEqual(LockReason.NoContent, controller.GetRow(0).Reason);
            var content = new TestContent();
            content.AddWords(5);
            source.Load(content);
            Assert.GreaterOrEqual(changes, 1);
            Assert.AreEqual(RowStatus.Available, controller.GetRow(0).Status);
        }

        [Test]
        public void NoContent_StillFailing_KeepsTheRowRetryable()
        {
            var source = new FakeContentSource { Progress = new ProgressLog() };
            host.QuestionsOverride = new QuestionService(new FakeQuestionPanel(), source, host.FakePlayer, host.FakeTexts, host.FakeAudio, 50, 1f);
            Start(Levels(3));
            controller.OpenQuestion(0);
            controller.OpenQuestion(0);
            Assert.AreEqual(2, source.RetryCount);
            Assert.AreEqual(LockReason.NoContent, controller.GetRow(0).Reason);
            Assert.AreEqual(-1, controller.OpenTier);
        }

        [Test]
        public void RequestUnlock_WhilePending_IgnoresSecondTap()
        {
            Start(Levels(50, 50));
            host.FakeEntitlements.DeferPurchase = true;

            controller.RequestUnlock();
            controller.RequestUnlock();
            Assert.AreEqual(1, host.FakeEntitlements.PurchaseCount);

            host.FakeEntitlements.CompletePendingPurchase();
            Assert.IsTrue(controller.IsUnlocked);
        }

        [Test]
        public void OnPurchased_AfterDispose_DoesNothing()
        {
            Start(Levels(50, 50));
            host.FakeEntitlements.DeferPurchase = true;
            var finished = 0;
            controller.PurchaseFinished += _ => finished++;

            controller.RequestUnlock();
            controller.Dispose();
            host.FakeEntitlements.CompletePendingPurchase();

            Assert.AreEqual(0, finished);
        }

        [Test]
        public void GuestUnlock_WaitsForFlushThenRequestsSignIn()
        {
            Start(Levels(50, 50));
            host.FakePlayer.IsGuest = true;
            var exit = new GameExit(host.FakeSave, _ => { });
            controller.FlushThen = exit.FlushThen;
            var signIns = 0;
            host.SignInRequested += () => signIns++;
            host.FakeSave.IsFlushing = true;
            controller.RequestUnlock();
            Assert.AreEqual(0, signIns);
            exit.Tick(0.5f);
            Assert.AreEqual(0, signIns);
            host.FakeSave.IsFlushing = false;
            exit.Tick(0.1f);
            Assert.AreEqual(1, signIns);
            exit.Tick(5f);
            Assert.AreEqual(1, signIns);
        }

        [Test]
        public void GuestUnlock_SlowFlush_RequestsSignInAfterTimeout()
        {
            Start(Levels(50, 50));
            host.FakePlayer.IsGuest = true;
            var exit = new GameExit(host.FakeSave, _ => { });
            controller.FlushThen = exit.FlushThen;
            var signIns = 0;
            host.SignInRequested += () => signIns++;
            host.FakeSave.IsFlushing = true;
            controller.RequestUnlock();
            exit.Tick(1.4f);
            Assert.AreEqual(0, signIns);
            exit.Tick(0.2f);
            Assert.AreEqual(1, signIns);
        }

        [Test]
        public void StartOverAddsThePointsFlushesAndResetsTheRun()
        {
            Start(Levels(40, 1), 12, 10);
            controller.OpenQuestion(1);
            var session = host.FakeQuestions.LastSession;
            var expected = controller.StartOverPoints;
            Assert.AreEqual(51, expected);
            var flushes = host.FakeSave.FlushCount;
            var points = controller.StartOver();
            Assert.AreEqual(51, points);
            Assert.AreEqual(61, controller.Save.Meta.Points);
            Assert.Contains(Achievements.FirstRestart, achievements);
            Assert.AreEqual(1, controller.Save.Meta.Restarts);
            Assert.AreEqual(1, controller.Save.Run.Wave);
            Assert.AreEqual(1, controller.World.Wave);
            Assert.AreEqual(1, controller.Save.Run.UnitLevels[0]);
            Assert.AreEqual(0, controller.Save.Run.UnitLevels[1]);
            Assert.IsFalse(session.IsOpen);
            Assert.Greater(host.FakeSave.FlushCount, flushes);
            Assert.AreEqual(1, camps);
            Assert.AreEqual(61, Stored().Meta.Points);
        }

        [Test]
        public void BuyRankSpendsPointsAppliesToNextSpawnsAndFlushes()
        {
            var save = new MythArmySave();
            save.Meta.Points = 25;
            Preload(save);
            Create();
            var before = controller.World.UnitKinds.Rows[0].Damage;
            var flushes = host.FakeSave.FlushCount;
            Assert.IsTrue(controller.BuyRank(0));
            Assert.AreEqual(15, controller.Save.Meta.Points);
            Assert.AreEqual(1, controller.Save.Meta.Ranks[0]);
            Assert.AreEqual(before * config.Meta.RankMultiplier, controller.World.UnitKinds.Rows[0].Damage, 0.001f);
            Assert.AreEqual(flushes + 1, host.FakeSave.FlushCount);
            Assert.IsTrue(controller.BuyRank(0));
            Assert.IsFalse(controller.BuyRank(0));
            Assert.AreEqual(2, controller.Save.Meta.Ranks[0]);
            Assert.AreEqual(2, Stored().Meta.Ranks[0]);
        }

        [Test]
        public void FallingClosesTheOpenSessionAndRaisesFell()
        {
            Start(Levels(3, 1));
            controller.OpenQuestion(1);
            var session = host.FakeQuestions.LastSession;
            controller.World.BaseHp = 10f;
            host.FakeQuestions.AnswerNext(false);
            Assert.IsFalse(session.IsOpen);
            Assert.AreEqual(1, fells);
            Assert.AreEqual(RunPhase.Fell, controller.Phase);
        }

        [Test]
        public void FallingDuringTheBattleClosesTheSessionToo()
        {
            Start(Levels(3, 1));
            controller.OpenQuestion(1);
            var session = host.FakeQuestions.LastSession;
            controller.World.BaseHp = 0f;
            controller.Tick(0.1f);
            Assert.IsFalse(session.IsOpen);
            Assert.AreEqual(1, fells);
            Assert.AreEqual(-1, controller.OpenTier);
        }

        [Test]
        public void RetryRestartsTheSameWaveWithFullHpAndKeepsLevels()
        {
            Start(Levels(7, 2), 4, 3);
            controller.World.BaseHp = 0f;
            controller.Tick(0.1f);
            Assert.AreEqual(RunPhase.Fell, controller.Phase);
            controller.Retry();
            Assert.AreEqual(RunPhase.Playing, controller.Phase);
            Assert.AreEqual(4, controller.World.Wave);
            Assert.AreEqual(controller.World.MaxBaseHp, controller.World.BaseHp);
            Assert.AreEqual(7, controller.Save.Run.UnitLevels[0]);
        }

        [Test]
        public void EveryAnswerStoresTheSlot()
        {
            Start(Levels(3, 1));
            controller.OpenQuestion(1);
            host.FakeQuestions.AnswerNext(true);
            Assert.AreEqual(2, Stored().Run.UnitLevels[1]);
            Assert.AreEqual(1, Stored().Meta.TotalCorrect);
            host.FakeQuestions.AnswerNext(true);
            Assert.AreEqual(3, Stored().Run.UnitLevels[1]);
            host.FakeQuestions.AnswerNext(false);
            Assert.AreEqual(0, Stored().Run.Streak);
            Assert.AreEqual(2, Stored().Run.CorrectInRun);
            Assert.AreEqual(Stored().MergeRank, host.FakeSave.Load().MergeRank);
        }

        [Test]
        public void ClearingAWaveShowsTheBannerThenStartsTheNextWaveWithFullHpAndTheSessionOpen()
        {
            Start(Levels(3, 1));
            controller.OpenQuestion(1);
            var session = host.FakeQuestions.LastSession;
            controller.World.BaseHp = 90f;
            var firstMap = controller.CurrentMap.Name;
            controller.World.Result = BattleResult.Cleared;
            controller.Tick(0.05f);
            Assert.AreEqual(RunPhase.Banner, controller.Phase);
            Assert.AreEqual(1, controller.BannerWave);
            Assert.AreEqual(1, controller.Save.Run.BestWaveInRun);
            Assert.AreEqual(2, controller.Save.Run.Wave);
            Assert.Contains(Achievements.Wave1, achievements);
            Assert.AreEqual(2, Stored().Run.Wave);
            controller.Tick(config.Battle.WaveBannerSeconds * 0.5f);
            Assert.AreEqual(RunPhase.Banner, controller.Phase);
            controller.Tick(config.Battle.WaveBannerSeconds);
            Assert.AreEqual(RunPhase.Playing, controller.Phase);
            Assert.AreEqual(2, controller.World.Wave);
            Assert.AreEqual(controller.World.MaxBaseHp, controller.World.BaseHp);
            Assert.AreNotEqual(firstMap, controller.CurrentMap.Name);
            Assert.IsTrue(session.IsOpen);
            Assert.AreEqual(1, controller.OpenTier);
        }

        [Test]
        public void AnswersDuringTheBannerStillCountAndCarryIntoTheNextWave()
        {
            Start(Levels(3, 1));
            controller.OpenQuestion(1);
            controller.World.Result = BattleResult.Cleared;
            controller.Tick(0.05f);
            host.FakeQuestions.AnswerNext(true);
            controller.Tick(config.Battle.WaveBannerSeconds + 0.1f);
            Assert.AreEqual(2, controller.Save.Run.UnitLevels[1]);
            Assert.AreEqual(2, controller.World.UnitLevels[1]);
        }

        [Test]
        public void ComingBackStartsTheSavedWaveFromItsBeginning()
        {
            Start(Levels(5, 2), 7, 6);
            controller.Tick(1f);
            controller.Dispose();
            Create();
            Assert.AreEqual(7, controller.Wave);
            Assert.AreEqual(7, controller.World.Wave);
            Assert.AreEqual(0f, controller.World.Time);
            Assert.AreEqual(5, controller.Save.Run.UnitLevels[0]);
        }

        [Test]
        public void FirstStarAndCorrectAnswerAchievementsAreGrantedWithPoints()
        {
            Start(Levels(3, 9));
            controller.OpenQuestion(1);
            host.FakeQuestions.AnswerNext(true);
            Assert.Contains(Achievements.FirstStar, achievements);
            Assert.AreEqual(10, controller.Save.Meta.Points);
        }

        [Test]
        public void UnlockedEventFiresOnceWhenTheProductIsGranted()
        {
            Start(Levels(50, 50));
            var unlocked = 0;
            controller.Unlocked += () => unlocked++;
            host.FakeEntitlements.Grant(RunController.ProductId);
            host.FakeEntitlements.Grant(RunController.ProductId);
            Assert.AreEqual(1, unlocked);
            host.FakeEntitlements.Revoke(RunController.ProductId);
            Assert.IsTrue(controller.IsCapped);
        }

        [Test]
        public void PaywallAppearsAgainAfterStartOverAndANewCap()
        {
            Start(Levels(50, 49));
            controller.OpenQuestion(1);
            host.FakeQuestions.AnswerNext(true);
            Assert.AreEqual(1, paywalls);
            controller.StartOver();
            var save = controller.Save;
            save.Run.UnitLevels[0] = 50;
            save.Run.UnitLevels[1] = 49;
            controller.OpenQuestion(1);
            host.FakeQuestions.AnswerNext(true);
            Assert.AreEqual(2, paywalls);
        }

        [Test]
        public void ARightAnswerFromTheFakePanelRaisesTheTierLevelThroughTheRealPanelButtons()
        {
            Start(Levels(3, 1));
            controller.OpenQuestion(1);
            var buttons = area.GetComponentsInChildren<UnityEngine.UI.Button>(true);
            Assert.GreaterOrEqual(buttons.Length, 3);
            buttons[0].onClick.Invoke();
            Assert.AreEqual(2, controller.Save.Run.UnitLevels[1]);
        }
    }
}
