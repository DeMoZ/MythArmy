using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using KruChaang.Games;
using NUnit.Framework;
using UnityEngine;
using GameContentBase = MythArmy.ContentBase;

namespace MythArmy.Game.Tests
{
    public class ContentQuestionSourceTests
    {
        const string ContentUrl = "https://content.kruchaang.win/dev/";
        const string SampleBasePath = "Packages/com.kruchaang.mytharmy/Content/Dev/sample-base.json";

        class FakeContentHttp : IHttpTransport
        {
            readonly string baseJson;
            public bool Fail;
            public int Requests;

            public FakeContentHttp(string baseJson)
            {
                this.baseJson = baseJson;
            }

            public Task<HttpResponse> SendAsync(HttpRequest request)
            {
                Requests++;
                if (Fail)
                {
                    return Task.FromResult(new HttpResponse { Status = 500, Body = string.Empty });
                }

                if (request.Url.EndsWith("/manifest.json", StringComparison.Ordinal))
                {
                    return Task.FromResult(new HttpResponse
                    {
                        Status = 200,
                        Body = "{\"contentVersion\":\"v1\",\"publishedAt\":\"2026-12-19T00:00:00Z\"}"
                    });
                }

                if (request.Url.EndsWith("/v1/base.json", StringComparison.Ordinal))
                {
                    return Task.FromResult(new HttpResponse { Status = 200, Body = baseJson });
                }

                return Task.FromResult(new HttpResponse { Status = 404, Body = string.Empty });
            }
        }

        class FakeClipLoader : IAudioClipLoader
        {
            public List<string> RequestedUrls { get; } = new List<string>();
            public AudioClip Clip { get; set; }

            public Task<AudioClip> LoadAsync(string url)
            {
                RequestedUrls.Add(url);
                return Task.FromResult(Clip);
            }
        }

        string sampleJson;
        AudioClip testClip;
        GameObject areaObject;
        MythArmyConfig config;

        [SetUp]
        public void SetUp()
        {
            sampleJson = File.ReadAllText(SampleBasePath);
            testClip = AudioClip.Create("test", 1024, 1, 44100, false);
            areaObject = new GameObject("Area", typeof(RectTransform));
            config = ScriptableObject.CreateInstance<MythArmyConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            if (testClip != null)
            {
                UnityEngine.Object.DestroyImmediate(testClip);
            }

            if (areaObject != null)
            {
                UnityEngine.Object.DestroyImmediate(areaObject);
            }

            if (config != null)
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void MapsWordsAndSentences()
        {
            var expected = GameContentBase.Parse(sampleJson);
            var http = new FakeContentHttp(sampleJson);
            var loader = new FakeClipLoader { Clip = testClip };
            var client = new ContentClient(ContentUrl, http, loader);
            var source = new ContentQuestionSource(client, new ProgressLog());

            var loaded = source.LoadAsync().GetAwaiter().GetResult();

            Assert.IsTrue(loaded);
            Assert.IsTrue(source.IsLoaded);
            Assert.AreEqual(expected.ContentVersion, source.ContentVersion);
            Assert.AreEqual(expected.Words.Count, source.Content.Words.Count);
            Assert.AreEqual(expected.Sentences.Count, source.Content.Sentences.Count);
            for (var i = 0; i < expected.Words.Count; i++)
            {
                Assert.AreEqual(expected.Words[i].Key, source.Content.Words[i].Key);
                Assert.AreEqual(expected.Words[i].Section, source.Content.Words[i].Section);
                Assert.AreEqual(expected.Words[i].SoundPath, source.Content.Words[i].SoundPath);
            }

            for (var i = 0; i < expected.Sentences.Count; i++)
            {
                Assert.AreEqual(expected.Sentences[i].Key, source.Content.Sentences[i].Key);
                Assert.AreEqual(expected.Sentences[i].Words.Count, source.Content.Sentences[i].Words.Count);
            }

            var soundWord = source.Content.Words[0];
            var clip = source.Content.LoadSoundAsync(soundWord.SoundPath).GetAwaiter().GetResult();
            Assert.AreSame(testClip, clip);
            Assert.AreEqual(1, loader.RequestedUrls.Count);
        }

        [Test]
        public void MissingTranslation_English()
        {
            var http = new FakeContentHttp(sampleJson);
            var client = new ContentClient(ContentUrl, http, new FakeClipLoader());
            var source = new ContentQuestionSource(client, new ProgressLog());
            source.LoadAsync().GetAwaiter().GetResult();

            var word = source.Content.Words[0];
            Assert.AreEqual(word.Translations["ru"], word.Translation("Russian"));
            Assert.AreEqual(word.Translations["en"], word.Translation("German"));

            var sentence = source.Content.Sentences[0];
            Assert.AreEqual(sentence.Translations["ru"], sentence.Translation("Russian"));
            Assert.AreEqual(sentence.Translations["en"], sentence.Translation("Japanese"));
        }

        [Test]
        public void LoadFails_RowsSayNoContent()
        {
            var http = new FakeContentHttp(sampleJson) { Fail = true };
            var client = new ContentClient(ContentUrl, http, new FakeClipLoader());
            var source = new ContentQuestionSource(client, new ProgressLog());
            var loaded = source.LoadAsync().GetAwaiter().GetResult();
            Assert.IsFalse(loaded);
            Assert.IsFalse(source.IsLoaded);

            var services = new FakeGameServices();
            services.QuestionsOverride = new QuestionService(
                new FakeQuestionPanel(),
                source,
                services.Player,
                services.Texts,
                services.Audio,
                50,
                0.8f);
            var controller = new RunController(services, config);
            var row = controller.GetRow(0);
            Assert.AreEqual(RowStatus.Locked, row.Status);
            Assert.AreEqual(LockReason.NoContent, row.Reason);
            controller.Dispose();
        }

        [Test]
        public void RetryOnOpen_Loads()
        {
            var http = new FakeContentHttp(sampleJson) { Fail = true };
            var client = new ContentClient(ContentUrl, http, new FakeClipLoader());
            var source = new ContentQuestionSource(client, new ProgressLog());
            source.LoadAsync().GetAwaiter().GetResult();
            Assert.IsFalse(source.IsLoaded);

            var audio = new LocalAudio();
            var questionService = new QuestionService(
                new FakeQuestionPanel(),
                source,
                new LocalPlayerInfo(),
                new LocalTexts(),
                audio,
                50,
                0.8f);
            var preset = new QuestionPreset { Kind = QuestionKind.SelectWord, Prompt = PromptMode.LearnWord, Options = 4 };
            Assert.AreEqual(QuestionAvailabilityState.NoContent, questionService.GetAvailability(preset).State);

            var availabilityEvents = 0;
            questionService.AvailabilityChanged += () => availabilityEvents++;
            http.Fail = false;

            var session = questionService.Open(preset, (RectTransform)areaObject.transform);

            Assert.IsTrue(source.IsLoaded);
            Assert.IsNotNull(session);
            Assert.AreEqual(1, availabilityEvents);
            Assert.AreEqual(QuestionAvailabilityState.Available, questionService.GetAvailability(preset).State);
            session.Close();
            audio.Dispose();
        }
    }
}
