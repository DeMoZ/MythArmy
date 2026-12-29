using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace MythArmy.Game.Tests
{
    public class GameExitTests
    {
        class FakeLink : IHostLink
        {
            public HostMode Mode { get; set; }

#pragma warning disable CS0067
            public event Action<HostLaunch> Started;
#pragma warning restore CS0067
            public event Action Paused;
            public event Action Resumed;
            public event Action BackRequested;

            public void Tick(float now)
            {
            }

            public void Exit(string reason)
            {
            }

            public void RaisePaused() => Paused?.Invoke();
            public void RaiseResumed() => Resumed?.Invoke();
            public void RaiseBack() => BackRequested?.Invoke();
        }

        FakeSaveStore save;
        readonly List<string> exits = new List<string>();
        readonly List<string> order = new List<string>();

        [SetUp]
        public void SetUp()
        {
            save = new FakeSaveStore();
            exits.Clear();
            order.Clear();
        }

        GameExit Exit()
        {
            return new GameExit(save, reason =>
            {
                exits.Add(reason);
                order.Add($"exit:{save.FlushCount}");
            });
        }

        [Test]
        public void Exit_FlushesBeforeExit()
        {
            Exit().Request("player");
            Assert.AreEqual(1, save.FlushCount);
            Assert.AreEqual(new[] { "player" }, exits.ToArray());
            Assert.AreEqual(new[] { "exit:1" }, order.ToArray());
        }

        [Test]
        public void SlowFlush_ExitsAfterTimeout()
        {
            save.IsFlushing = true;
            var exit = Exit();
            exit.Request("player");
            Assert.IsTrue(exit.Pending);
            Assert.AreEqual(0, exits.Count);
            exit.Tick(1.4f);
            Assert.AreEqual(0, exits.Count);
            exit.Tick(0.2f);
            Assert.AreEqual(new[] { "player" }, exits.ToArray());
            Assert.IsFalse(exit.Pending);
            exit.Tick(5f);
            Assert.AreEqual(1, exits.Count);
        }

        [Test]
        public void SlowFlush_ExitsAsSoonAsItEnds()
        {
            save.IsFlushing = true;
            var exit = Exit();
            exit.Request("back");
            exit.Tick(0.3f);
            save.IsFlushing = false;
            exit.Tick(0.1f);
            Assert.AreEqual(new[] { "back" }, exits.ToArray());
        }

        [Test]
        public void Exit_Twice_SendsOnce()
        {
            var exit = Exit();
            exit.Request("player");
            exit.Request("back");
            Assert.AreEqual(new[] { "player" }, exits.ToArray());
            save.IsFlushing = true;
            var slow = Exit();
            slow.Request("player");
            slow.Request("back");
            slow.Tick(2f);
            slow.Request("player");
            Assert.AreEqual(new[] { "player", "player" }, exits.ToArray());
        }

        [Test]
        public void ExitDuringPendingSignIn_StillExits()
        {
            save.IsFlushing = true;
            var exit = Exit();
            var signIns = 0;
            exit.FlushThen(() => signIns++);
            exit.Request("back");
            exit.Tick(0.5f);
            save.IsFlushing = false;
            exit.Tick(0.1f);
            Assert.AreEqual(1, signIns);
            Assert.AreEqual(new[] { "back" }, exits.ToArray());
            exit.Tick(5f);
            Assert.AreEqual(1, signIns);
            Assert.AreEqual(1, exits.Count);
        }

        [Test]
        public void FlushThen_WaitsThenRuns()
        {
            save.IsFlushing = true;
            var exit = Exit();
            var ran = 0;
            exit.FlushThen(() => ran++);
            Assert.AreEqual(0, ran);
            exit.Tick(0.5f);
            save.IsFlushing = false;
            exit.Tick(0.1f);
            Assert.AreEqual(1, ran);
        }

        [Test]
        public void Back_FlushesAndExits()
        {
            var link = new FakeLink();
            var exit = Exit();
            new GameHostEvents(link, save, () => { }, _ => { }, exit.Request);
            link.RaiseBack();
            Assert.AreEqual(1, save.FlushCount);
            Assert.AreEqual(new[] { "back" }, exits.ToArray());
        }

        [Test]
        public void Pause_StopsTicking()
        {
            var config = ScriptableObject.CreateInstance<MythArmyConfig>();
            var services = new FakeGameServices();
            var controller = new RunController(services, config);
            var link = new FakeLink();
            new GameHostEvents(link, services.FakeSave, controller.Store, paused => controller.Paused = paused, _ => { });
            controller.Tick(1f);
            var before = controller.World.Time;
            Assert.Greater(before, 0f);
            link.RaisePaused();
            controller.Tick(60f);
            Assert.AreEqual(before, controller.World.Time);
            Assert.AreEqual(1, services.FakeSave.FlushCount);
            controller.Dispose();
            UnityEngine.Object.DestroyImmediate(config);
        }

        [Test]
        public void Pause_StoresBeforeFlush()
        {
            var link = new FakeLink();
            var calls = new List<string>();
            var fakeSave = new FakeSaveStore();
            new GameHostEvents(link, fakeSave, () => calls.Add($"store:{fakeSave.FlushCount}"), _ => calls.Add("pause"), _ => { });
            link.RaisePaused();
            Assert.AreEqual(new[] { "pause", "store:0" }, calls.ToArray());
            Assert.AreEqual(1, fakeSave.FlushCount);
        }

        [Test]
        public void Exit_WaitsForPendingProgressFlushBeforeExit()
        {
            var progressFlushing = true;
            var progressFlushes = 0;
            var exit = new GameExit(save, reason => exits.Add(reason), () => progressFlushes++, () => progressFlushing);

            exit.Request("player");
            Assert.AreEqual(1, save.FlushCount);
            Assert.AreEqual(1, progressFlushes);
            Assert.IsTrue(exit.Pending);
            Assert.AreEqual(0, exits.Count);

            exit.Tick(0.5f);
            Assert.AreEqual(0, exits.Count);

            progressFlushing = false;
            exit.Tick(0.1f);
            Assert.AreEqual(new[] { "player" }, exits.ToArray());
        }

        [Test]
        public void Pause_Resume_And_Teardown_ResetTimeScaleAndAudio()
        {
            var originalScale = Time.timeScale;
            var originalPause = AudioListener.pause;
            var go = new GameObject("BootstrapTest");
            try
            {
                var bootstrap = go.AddComponent<AppBootstrap>();
                var onPaused = typeof(AppBootstrap).GetMethod("OnPaused", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var teardown = typeof(AppBootstrap).GetMethod("TeardownGame", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

                onPaused.Invoke(bootstrap, new object[] { true });
                Assert.AreEqual(0f, Time.timeScale);
                Assert.IsTrue(AudioListener.pause);

                onPaused.Invoke(bootstrap, new object[] { false });
                Assert.AreEqual(1f, Time.timeScale);
                Assert.IsFalse(AudioListener.pause);

                onPaused.Invoke(bootstrap, new object[] { true });
                teardown.Invoke(bootstrap, null);
                Assert.AreEqual(1f, Time.timeScale);
                Assert.IsFalse(AudioListener.pause);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                Time.timeScale = originalScale;
                AudioListener.pause = originalPause;
            }
        }

        [Test]
        public void Resume_NoFastForward()
        {
            var config = ScriptableObject.CreateInstance<MythArmyConfig>();
            var services = new FakeGameServices();
            var controller = new RunController(services, config);
            var link = new FakeLink();
            new GameHostEvents(link, services.FakeSave, controller.Store, paused => controller.Paused = paused, _ => { });
            link.RaisePaused();
            link.RaiseResumed();
            var before = controller.World.Time;
            controller.Tick(60f);
            Assert.LessOrEqual(controller.World.Time - before, 0.25f + 0.001f);
            Assert.Greater(controller.World.Time, before);
            controller.Dispose();
            UnityEngine.Object.DestroyImmediate(config);
        }
    }
}
