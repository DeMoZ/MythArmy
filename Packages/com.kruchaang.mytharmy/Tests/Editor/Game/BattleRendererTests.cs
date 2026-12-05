using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace MythArmy.Game.Tests
{
    public class BattleRendererTests
    {
        const string MaterialPath = "Packages/com.kruchaang.mytharmy/Content/MythArmyBatch.mat";
        const string RectsPath = "Packages/com.kruchaang.mytharmy/Content/MythArmyAtlasRects.asset";
        const string ShaderPath = "Packages/com.kruchaang.mytharmy/Runtime/Shaders/MythArmyBatch.shader";

        PackedAtlas atlas;
        BattleRenderer renderer;
        BattleWorld world;
        BattleSettings battle;

        [SetUp]
        public void SetUp()
        {
            battle = MythArmyConfig.DefaultBattle();
            battle.BaseHp = 1e9f;
            var rects = AssetDatabase.LoadAssetAtPath<MythArmyAtlasRects>(RectsPath);
            Assert.NotNull(rects);
            atlas = new PackedAtlas(rects);
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            Assert.NotNull(material);
            renderer = new BattleRenderer(battle, atlas, material);
            renderer.Resize(540, 1080);
            renderer.SetMap(MythArmyConfig.DefaultMaps()[0]);
            world = new BattleWorld(battle, MythArmyConfig.DefaultUnits(), MythArmyConfig.DefaultEnemies(),
                MythArmyConfig.DefaultWaves(), MythArmyConfig.DefaultMeta(), 12,
                new[] { 4, 4, 4, 4, 4, 4, 4, 4 }, new int[8]);
        }

        [TearDown]
        public void TearDown()
        {
            renderer.Dispose();
        }

        [Test]
        public void TheShaderCompilesWithoutErrors()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            Assert.NotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
            Assert.AreEqual(0, ShaderUtil.GetShaderMessageCount(shader));
            Assert.IsTrue(shader.isSupported);
        }

        [Test]
        public void TheRenderTextureIsCappedAtTheMaximumHeight()
        {
            renderer.Resize(1080, 2160);
            Assert.AreEqual(1024, renderer.Target.height);
            Assert.AreEqual(512, renderer.Target.width);
            renderer.Resize(300, 200);
            Assert.AreEqual(200, renderer.Target.height);
            Assert.AreEqual(300, renderer.Target.width);
        }

        [Test]
        public void TheRoadIsDrawnAlongTheMapAndTheFieldUsesFourDrawCalls()
        {
            renderer.Render(world, 0.016f);
            Assert.AreEqual(4, renderer.DrawCalls);
            Assert.AreEqual(5 + 6, renderer.RoadQuads);
            var tex = new Texture2D(renderer.Target.width, renderer.Target.height, TextureFormat.RGBA32, false);
            var previous = RenderTexture.active;
            try
            {
                RenderTexture.active = renderer.Target;
                tex.ReadPixels(new Rect(0, 0, renderer.Target.width, renderer.Target.height), 0, 0);
                Color onRoad = tex.GetPixel((int)(0.75f * tex.width), (int)(0.86f * tex.height));
                Color offRoad = tex.GetPixel((int)(0.1f * tex.width), (int)(0.9f * tex.height));
                Assert.Greater(onRoad.r, 0.5f);
                Assert.Greater(onRoad.r, onRoad.b + 0.2f);
                Assert.AreEqual(207f / 255f, onRoad.r, 0.12f);
                Assert.AreEqual(169f / 255f, onRoad.g, 0.12f);
                Assert.AreEqual(113f / 255f, onRoad.b, 0.12f);
                Assert.Greater(offRoad.g, offRoad.r + 0.15f);
                Assert.Greater(offRoad.g, offRoad.b + 0.3f);
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(tex);
            }
        }

        [Test]
        public void ABattleRendersBodiesProjectilesAndPuffsWithoutGcAfterTheFirstFrame()
        {
            float dt = battle.FixedStep;
            int maxEnemies = 0;
            int maxShots = 0;
            int maxPuffs = 0;
            for (int frame = 0; frame < 300; frame++)
            {
                world.Step(dt);
                renderer.Render(world, dt);
                Assert.AreEqual(world.Units.Count + world.Enemies.Count, renderer.BodyQuads);
                maxEnemies = Mathf.Max(maxEnemies, world.Enemies.Count);
                maxShots = Mathf.Max(maxShots, renderer.ProjectileQuads);
                maxPuffs = Mathf.Max(maxPuffs, renderer.PuffQuads);
            }

            Assert.Greater(maxEnemies, 0);
            Assert.AreEqual(BattleResult.None, world.Result);
            Assert.Greater(maxShots, 0);
            Assert.Greater(maxPuffs, 0);
            Assert.LessOrEqual(maxShots, battle.MaxProjectiles);
            Assert.LessOrEqual(maxPuffs, battle.MaxPuffs);
            Assert.That(() =>
            {
                world.Step(dt);
                renderer.Render(world, dt);
            }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void BodiesAtFullCapsRenderEveryBodyWithoutGc()
        {
            for (int i = 0; world.Units.Count < battle.MaxUnits; i++)
            {
                world.AddUnit(i % 8, 40f + (i * 7919 % 6000) * 0.01f);
            }

            for (int i = 0; world.Enemies.Count < battle.MaxEnemies; i++)
            {
                world.AddEnemy(i % 4, (i * 104729 % 4000) * 0.01f);
            }

            world.Step(battle.FixedStep);
            renderer.Render(world, 0.016f);
            Assert.AreEqual(world.Units.Count + world.Enemies.Count, renderer.BodyQuads);
            Assert.Greater(renderer.BodyQuads, 2900);
            Assert.That(() => renderer.Render(world, 0.016f), Is.Not.AllocatingGCMemory());
        }
    }
}
