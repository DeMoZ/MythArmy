using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using KruChaang.Games;
using KruChaang.Games.Testing;
using Newtonsoft.Json;
using NUnit.Framework;
using SdkProgressLog = KruChaang.Games.ProgressLog;

namespace MythArmy.Game.Tests
{
    public class ProgressStoreTests
    {
        const string ApiUrl = "https://dev-api.kruchaang.win";
        const string Token = "test-token";

        class StaticTokenSource : IAccessTokenSource
        {
            public Task<string> GetTokenAsync(bool forceRefresh) => Task.FromResult(Token);
            public void ReportUnauthorized() { }
        }

        class InterceptingTransport : IHttpTransport
        {
            readonly IHttpTransport inner;
            public List<ProgressLogs> PostedBatches { get; } = new List<ProgressLogs>();
            public Queue<TaskCompletionSource<bool>> Gates { get; } = new Queue<TaskCompletionSource<bool>>();
            public int InFlight { get; private set; }
            public int MaxInFlight { get; private set; }

            public InterceptingTransport(IHttpTransport inner)
            {
                this.inner = inner;
            }

            public async Task<HttpResponse> SendAsync(HttpRequest request)
            {
                if (request.Method == "POST")
                {
                    PostedBatches.Add(JsonConvert.DeserializeObject<ProgressLogs>(request.Body));
                    InFlight++;
                    if (InFlight > MaxInFlight)
                    {
                        MaxInFlight = InFlight;
                    }

                    try
                    {
                        if (Gates.Count > 0)
                        {
                            await Gates.Dequeue().Task;
                        }

                        return await inner.SendAsync(request);
                    }
                    finally
                    {
                        InFlight--;
                    }
                }

                return await inner.SendAsync(request);
            }
        }

        FakeBackend fakeBackend;
        InterceptingTransport transport;
        BackendClient backend;
        DateTimeOffset now;

        [SetUp]
        public void SetUp()
        {
            fakeBackend = new FakeBackend(Token);
            transport = new InterceptingTransport(fakeBackend);
            backend = new BackendClient(ApiUrl, transport, new StaticTokenSource(), delay: new ImmediateDelay());
            now = new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
        }

        ProgressStore CreateStore()
        {
            return new ProgressStore(backend, "Thai", () => now);
        }

        void SeedWord(string key, int mark, int successSequence = 0)
        {
            backend.PostChangedLogsAsync("Thai", new[]
            {
                new SdkProgressLog
                {
                    Key = key,
                    Mark = mark,
                    SuccessSequence = successSequence,
                    UtcTime = "2026-12-18T12:00:00.000Z",
                    Answers = new List<LogAnswer>()
                }
            }, null).GetAwaiter().GetResult();
            transport.PostedBatches.Clear();
        }

        void SeedSentence(string key, int mark)
        {
            backend.PostChangedLogsAsync("Thai", null, new[]
            {
                new SdkProgressLog
                {
                    Key = key,
                    Mark = mark,
                    SuccessSequence = mark,
                    UtcTime = "2026-12-18T12:00:00.000Z",
                    Answers = new List<LogAnswer>()
                }
            }).GetAwaiter().GetResult();
            transport.PostedBatches.Clear();
        }

        [Test]
        public void RightAnswer_RaisesMarkByRules()
        {
            SeedWord("w1", 2, 2);
            var store = CreateStore();
            store.LoadAsync().GetAwaiter().GetResult();

            store.RecordWordAnswer("w1", true);
            store.FlushAsync().GetAwaiter().GetResult();

            Assert.AreEqual(3f, store.Words["w1"].Mark);
            Assert.AreEqual(3, store.Words["w1"].SuccessSequence);
            Assert.AreEqual(1, store.Words["w1"].Answers.Count);
            Assert.IsTrue(store.Words["w1"].Answers[0]);

            var remote = backend.GetProgressAsync("Thai").GetAwaiter().GetResult();
            Assert.AreEqual(3, remote.Words[0].Mark);
            Assert.AreEqual(3, remote.Words[0].SuccessSequence);
        }

        [Test]
        public void UnplayedPoolWord_FirstAnswerCreatesLog()
        {
            var store = CreateStore();
            store.LoadAsync().GetAwaiter().GetResult();
            Assert.IsFalse(store.Words.ContainsKey("new_word"));

            store.RecordWordAnswer("new_word", true);
            store.FlushAsync().GetAwaiter().GetResult();

            Assert.IsTrue(store.Words.ContainsKey("new_word"));
            Assert.AreEqual(1f, store.Words["new_word"].Mark);
            Assert.AreEqual(1, store.Words["new_word"].SuccessSequence);
            Assert.AreEqual(1, store.Words["new_word"].Answers.Count);
            Assert.IsTrue(store.Words["new_word"].Answers[0]);
        }

        [Test]
        public void SentenceWrong_UpdatesMisplacedWords()
        {
            SeedSentence("s1", 5);
            SeedWord("w1", 4, 4);
            SeedWord("w2", 6, 6);
            SeedWord("w3", 5, 5);
            var store = CreateStore();
            store.LoadAsync().GetAwaiter().GetResult();

            store.RecordSentenceAnswer("s1", false, new[] { "w1", "w2", "w1" });
            store.FlushAsync().GetAwaiter().GetResult();

            Assert.AreEqual(2f, store.Sentences["s1"].Mark);
            Assert.AreEqual(0, store.Sentences["s1"].SuccessSequence);
            Assert.AreEqual(1f, store.Words["w1"].Mark);
            Assert.AreEqual(0, store.Words["w1"].SuccessSequence);
            Assert.AreEqual(3f, store.Words["w2"].Mark);
            Assert.AreEqual(0, store.Words["w2"].SuccessSequence);
            Assert.AreEqual(5f, store.Words["w3"].Mark);
        }

        [Test]
        public void PostsOnlyChangedKeys()
        {
            SeedWord("w1", 1);
            SeedWord("w2", 2);
            SeedWord("w3", 3);
            var store = CreateStore();
            store.LoadAsync().GetAwaiter().GetResult();

            store.RecordWordAnswer("w2", true);
            store.FlushAsync().GetAwaiter().GetResult();

            Assert.AreEqual(1, transport.PostedBatches.Count);
            Assert.AreEqual(1, transport.PostedBatches[0].Words.Count);
            Assert.AreEqual("w2", transport.PostedBatches[0].Words[0].Key);
            Assert.AreEqual(0, transport.PostedBatches[0].Sentences.Count);
        }

        [Test]
        public void SecondAnswerWhilePosting_SentNext()
        {
            var gate = new TaskCompletionSource<bool>();
            transport.Gates.Enqueue(gate);
            var store = CreateStore();
            store.LoadAsync().GetAwaiter().GetResult();

            store.RecordWordAnswer("w1", true);
            Assert.AreEqual(1, transport.InFlight);
            Assert.AreEqual(1, transport.PostedBatches.Count);

            now = now.AddSeconds(5);
            store.RecordWordAnswer("w2", true);
            Assert.AreEqual(1, transport.InFlight);
            Assert.AreEqual(1, transport.PostedBatches.Count);

            gate.SetResult(true);
            store.FlushAsync().GetAwaiter().GetResult();

            Assert.AreEqual(1, transport.MaxInFlight);
            Assert.AreEqual(2, transport.PostedBatches.Count);
            Assert.AreEqual("w1", transport.PostedBatches[0].Words[0].Key);
            Assert.AreEqual("w2", transport.PostedBatches[1].Words[0].Key);
        }

        [Test]
        public void PostFails_KeptAndRetried()
        {
            var store = CreateStore();
            store.LoadAsync().GetAwaiter().GetResult();

            for (var i = 0; i < 4; i++)
            {
                fakeBackend.FailNext(500);
            }

            store.RecordWordAnswer("w1", true);
            Assert.IsTrue(store.HasPending);

            now = now.AddSeconds(2);
            store.RecordWordAnswer("w2", true);
            store.FlushAsync().GetAwaiter().GetResult();

            Assert.IsFalse(store.HasPending);
            var remote = backend.GetProgressAsync("Thai").GetAwaiter().GetResult();
            Assert.AreEqual(2, remote.Words.Count);
        }

        [Test]
        public void AbandonDuringInFlightFailure_DoesNotRequeueOrApply()
        {
            var gate = new TaskCompletionSource<bool>();
            transport.Gates.Enqueue(gate);
            var store = CreateStore();
            store.LoadAsync().GetAwaiter().GetResult();

            fakeBackend.FailNext(400);

            store.RecordWordAnswer("w1", true);
            Assert.AreEqual(1, transport.InFlight);

            store.Abandon();
            gate.SetResult(true);
            store.FlushAsync().GetAwaiter().GetResult();

            Assert.IsFalse(store.HasPending);
            Assert.AreEqual(1, transport.PostedBatches.Count);
        }

        [Test]
        public void Flush_SendsPending()
        {
            var store = CreateStore();
            store.LoadAsync().GetAwaiter().GetResult();

            for (var i = 0; i < 4; i++)
            {
                fakeBackend.FailNext(500);
            }

            store.RecordWordAnswer("w1", true);
            Assert.IsTrue(store.HasPending);

            store.FlushAsync().GetAwaiter().GetResult();

            Assert.IsFalse(store.HasPending);
            var remote = backend.GetProgressAsync("Thai").GetAwaiter().GetResult();
            Assert.AreEqual(1, remote.Words.Count);
            Assert.AreEqual("w1", remote.Words[0].Key);
        }
    }
}
