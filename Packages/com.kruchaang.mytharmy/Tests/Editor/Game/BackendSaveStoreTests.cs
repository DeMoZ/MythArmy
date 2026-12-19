using System.Collections.Generic;
using System.Threading.Tasks;
using KruChaang.Games;
using KruChaang.Games.Testing;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace MythArmy.Game.Tests
{
    public class BackendSaveStoreTests
    {
        const string ApiUrl = "https://dev-api.kruchaang.win";
        const string Token = "test-token";

        class StaticTokenSource : IAccessTokenSource
        {
            public Task<string> GetTokenAsync(bool forceRefresh) => Task.FromResult(Token);
            public void ReportUnauthorized() { }
        }

        class RecordingTransport : IHttpTransport
        {
            readonly IHttpTransport inner;
            public List<int> PutBaseRevisions { get; } = new List<int>();

            public RecordingTransport(IHttpTransport inner)
            {
                this.inner = inner;
            }

            public Task<HttpResponse> SendAsync(HttpRequest request)
            {
                if (request.Method == "PUT")
                {
                    var obj = JObject.Parse(request.Body);
                    PutBaseRevisions.Add((int)obj["baseRevision"]);
                }

                return inner.SendAsync(request);
            }
        }

        FakeBackend fakeBackend;
        RecordingTransport transport;
        BackendClient backend;
        float now;

        [SetUp]
        public void SetUp()
        {
            fakeBackend = new FakeBackend(Token);
            transport = new RecordingTransport(fakeBackend);
            backend = new BackendClient(ApiUrl, transport, new StaticTokenSource(), delay: new ImmediateDelay());
            now = 0f;
        }

        BackendSaveStore CreateStore()
        {
            return new BackendSaveStore(backend, () => now);
        }

        static MythArmySave SaveWith(int wave, int lifetimePoints, int unitLevel = 0)
        {
            var save = new MythArmySave();
            save.Run.Wave = wave;
            save.Run.UnitLevels[0] = unitLevel;
            save.Meta.LifetimePoints = lifetimePoints;
            return save;
        }

        [Test]
        public void NoSave_NewRun()
        {
            var store = CreateStore();
            store.LoadAsync().GetAwaiter().GetResult();

            var loaded = store.Load();
            Assert.AreEqual(0, store.Revision);
            Assert.AreEqual(1, loaded.Run.Wave);
            Assert.AreEqual(0, loaded.Meta.LifetimePoints);
        }

        [Test]
        public void Changed_WritesAfter10s()
        {
            var store = CreateStore();
            store.LoadAsync().GetAwaiter().GetResult();

            now = 10f;
            store.MarkChanged(SaveWith(3, 5));
            now = 19.9f;
            store.Tick();
            Assert.AreEqual(0, transport.PutBaseRevisions.Count);
            Assert.IsTrue(store.IsDirty);

            now = 20f;
            store.Tick();
            Assert.AreEqual(1, transport.PutBaseRevisions.Count);
            Assert.AreEqual(1, store.Revision);
            Assert.IsFalse(store.IsDirty);
        }

        [Test]
        public void Flush_WritesAtOnce()
        {
            var store = CreateStore();
            store.LoadAsync().GetAwaiter().GetResult();

            now = 5f;
            store.MarkChanged(SaveWith(4, 10));
            store.FlushAsync().GetAwaiter().GetResult();

            Assert.AreEqual(1, transport.PutBaseRevisions.Count);
            Assert.AreEqual(1, store.Revision);
            var remote = backend.GetSaveAsync(BackendSaveStore.DefaultGameId).GetAwaiter().GetResult();
            Assert.AreEqual(4, MythArmySave.FromJson(remote.DataJson).Run.Wave);
        }

        [Test]
        public void Conflict_TheirsHigher_Reloads()
        {
            var store = CreateStore();
            store.LoadAsync().GetAwaiter().GetResult();

            backend.PutSaveAsync(BackendSaveStore.DefaultGameId, 0, SaveWith(7, 50).ToJson()).GetAwaiter().GetResult();
            transport.PutBaseRevisions.Clear();

            MythArmySave reloaded = null;
            store.Reloaded += save => reloaded = save;

            store.MarkChanged(SaveWith(2, 5));
            store.FlushAsync().GetAwaiter().GetResult();

            Assert.IsNotNull(reloaded);
            Assert.AreEqual(7, reloaded.Run.Wave);
            Assert.AreEqual(50, reloaded.Meta.LifetimePoints);
            Assert.AreEqual(1, store.Revision);
            Assert.AreEqual(7, store.Load().Run.Wave);
            Assert.IsFalse(store.IsDirty);
        }

        [Test]
        public void Conflict_OursHigher_WritesOverCurrent()
        {
            var store = CreateStore();
            store.LoadAsync().GetAwaiter().GetResult();

            backend.PutSaveAsync(BackendSaveStore.DefaultGameId, 0, SaveWith(2, 5).ToJson()).GetAwaiter().GetResult();
            transport.PutBaseRevisions.Clear();

            var reloadedCount = 0;
            store.Reloaded += _ => reloadedCount++;

            store.MarkChanged(SaveWith(9, 100));
            store.FlushAsync().GetAwaiter().GetResult();

            Assert.AreEqual(0, reloadedCount);
            Assert.AreEqual(2, store.Revision);
            Assert.AreEqual(new[] { 0, 1 }, transport.PutBaseRevisions.ToArray());
            var remote = backend.GetSaveAsync(BackendSaveStore.DefaultGameId).GetAwaiter().GetResult();
            Assert.AreEqual(9, MythArmySave.FromJson(remote.DataJson).Run.Wave);
            Assert.AreEqual(100, MythArmySave.FromJson(remote.DataJson).Meta.LifetimePoints);
        }

        [Test]
        public void NetworkError_KeptAndRetried()
        {
            var store = CreateStore();
            store.LoadAsync().GetAwaiter().GetResult();

            for (var i = 0; i < 4; i++)
            {
                fakeBackend.FailNext(500);
            }

            now = 0f;
            store.MarkChanged(SaveWith(5, 20));
            store.FlushAsync().GetAwaiter().GetResult();

            Assert.IsTrue(store.IsDirty);
            Assert.AreEqual(0, store.Revision);

            now = 10f;
            store.Tick();

            Assert.IsFalse(store.IsDirty);
            Assert.AreEqual(1, store.Revision);
        }

        [Test]
        public void Write_NamesBaseRevision()
        {
            var store = CreateStore();
            store.LoadAsync().GetAwaiter().GetResult();

            store.MarkChanged(SaveWith(2, 1));
            store.FlushAsync().GetAwaiter().GetResult();

            store.MarkChanged(SaveWith(3, 2));
            store.FlushAsync().GetAwaiter().GetResult();

            Assert.AreEqual(new[] { 0, 1 }, transport.PutBaseRevisions.ToArray());
            Assert.AreEqual(2, store.Revision);
        }
    }
}
