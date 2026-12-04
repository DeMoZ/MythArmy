using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MythArmy.Game.Tests
{
    public class MythArmyAtlasTests
    {
        const string RectsPath = "Packages/com.kruchaang.mytharmy/Content/MythArmyAtlasRects.asset";
        const string MaterialPath = "Packages/com.kruchaang.mytharmy/Content/MythArmyBatch.mat";

        MythArmyAtlasRects rects;
        PackedAtlas atlas;

        [SetUp]
        public void SetUp()
        {
            rects = AssetDatabase.LoadAssetAtPath<MythArmyAtlasRects>(RectsPath);
            Assert.NotNull(rects);
            Assert.NotNull(rects.Atlas);
            atlas = new PackedAtlas(rects);
        }

        [Test]
        public void TheAtlasIsAPowerOfTwoWithoutMipmaps()
        {
            Texture2D t = rects.Atlas;
            Assert.IsTrue(Mathf.IsPowerOfTwo(t.width) && Mathf.IsPowerOfTwo(t.height));
            Assert.AreEqual(1, t.mipmapCount);
        }

        [Test]
        public void EveryKindMapsToANonEmptyDistinctRectInsideTheAtlas()
        {
            var all = new List<Rect>();
            for (int i = 0; i < 8; i++)
            {
                all.Add(atlas.Unit(i));
            }

            for (int i = 0; i < 5; i++)
            {
                all.Add(atlas.Enemy(i));
            }

            for (int i = 0; i < 5; i++)
            {
                all.Add(rects.Projectiles[i]);
            }

            all.Add(rects.Star);
            all.Add(rects.Pip);
            all.Add(atlas.Puff);
            all.Add(atlas.Road);
            all.Add(atlas.Hut);
            all.Add(atlas.Gate);
            Assert.AreEqual(7, atlas.PropCount);
            for (int i = 0; i < atlas.PropCount; i++)
            {
                all.Add(atlas.Prop(i));
            }

            for (int i = 0; i < all.Count; i++)
            {
                Rect a = all[i];
                Assert.Greater(a.width, 0f, $"rect {i}");
                Assert.Greater(a.height, 0f, $"rect {i}");
                Assert.GreaterOrEqual(a.xMin, 0f);
                Assert.GreaterOrEqual(a.yMin, 0f);
                Assert.LessOrEqual(a.xMax, 1f);
                Assert.LessOrEqual(a.yMax, 1f);
                for (int j = i + 1; j < all.Count; j++)
                {
                    Assert.IsFalse(a.Overlaps(all[j]), $"rects {i} and {j} overlap");
                }
            }
        }

        [Test]
        public void EveryCellHasVisiblePixelsAndRangedUnitsShootTheirOwnProjectile()
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Assert.IsTrue(t.LoadImage(File.ReadAllBytes("Packages/com.kruchaang.mytharmy/Content/MythArmyAtlas.png")));
            try
            {
                for (int i = 0; i < 8; i++)
                {
                    AssertVisible(t, atlas.Unit(i), $"unit {i}");
                }

                for (int i = 0; i < 5; i++)
                {
                    AssertVisible(t, atlas.Enemy(i), $"enemy {i}");
                    AssertVisible(t, rects.Projectiles[i], $"projectile {i}");
                }

                AssertVisible(t, rects.Star, "star");
                AssertVisible(t, rects.Pip, "pip");
                AssertVisible(t, atlas.Puff, "puff");
            }
            finally
            {
                Object.DestroyImmediate(t);
            }

            Assert.AreEqual(rects.Projectiles[0], atlas.Projectile(1));
            Assert.AreEqual(rects.Projectiles[1], atlas.Projectile(3));
            Assert.AreEqual(rects.Projectiles[2], atlas.Projectile(4));
            Assert.AreEqual(rects.Projectiles[3], atlas.Projectile(5));
            Assert.AreEqual(rects.Projectiles[4], atlas.Projectile(7));
            Assert.AreEqual(rects.Star, atlas.Projectile(0));
            Assert.AreEqual(rects.Star, atlas.Projectile(-1));
        }

        [Test]
        public void ABattleWithAllEightUnitsAndFiveEnemiesRendersAFrame()
        {
            var battle = MythArmyConfig.DefaultBattle();
            battle.BaseHp = 1e9f;
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            var renderer = new BattleRenderer(battle, atlas, material);
            renderer.Resize(540, 1080);
            renderer.SetMap(MythArmyConfig.DefaultMaps()[0]);
            var world = new BattleWorld(battle, MythArmyConfig.DefaultUnits(), MythArmyConfig.DefaultEnemies(),
                MythArmyConfig.DefaultWaves(), MythArmyConfig.DefaultMeta(), 12,
                new[] { 4, 4, 4, 4, 4, 4, 4, 4 }, new int[8]);
            for (int i = 0; i < 8; i++)
            {
                world.AddUnit(i, 30f + i * 4f);
            }

            for (int i = 0; i < 5; i++)
            {
                world.AddEnemy(i, 10f + i * 5f);
            }

            for (int i = 0; i < 20; i++)
            {
                world.Step(battle.FixedStep);
            }

            renderer.Render(world, 0.016f);
            Assert.GreaterOrEqual(renderer.BodyQuads, 13);
            string output = System.Environment.GetEnvironmentVariable("MYTHARMY_FRAME_OUT");
            if (!string.IsNullOrEmpty(output))
            {
                var tex = new Texture2D(renderer.Target.width, renderer.Target.height, TextureFormat.RGBA32, false);
                var previous = RenderTexture.active;
                RenderTexture.active = renderer.Target;
                tex.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
                RenderTexture.active = previous;
                File.WriteAllBytes(output, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }

            renderer.Dispose();
        }

        static void AssertVisible(Texture2D t, Rect uv, string label)
        {
            int x0 = Mathf.RoundToInt(uv.xMin * t.width);
            int y0 = Mathf.RoundToInt(uv.yMin * t.height);
            int w = Mathf.RoundToInt(uv.width * t.width);
            int h = Mathf.RoundToInt(uv.height * t.height);
            int visible = 0;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (t.GetPixel(x0 + x, y0 + y).a > 0.5f)
                    {
                        visible++;
                    }
                }
            }

            Assert.Greater(visible, w * h / 20, label);
        }
    }
}
