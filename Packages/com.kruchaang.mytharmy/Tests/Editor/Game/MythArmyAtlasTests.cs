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
            all.Add(atlas.Wisp);
            all.Add(atlas.RoadJoint);
            all.Add(atlas.Hut);
            all.Add(atlas.Gate);
            Assert.AreEqual(5, atlas.PropCount);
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
                AssertVisible(t, atlas.Wisp, "wisp");
                AssertVisible(t, atlas.RoadJoint, "road joint");
                AssertVisible(t, atlas.Hut, "hut");
                AssertVisible(t, atlas.Gate, "gate");
                for (int i = 0; i < atlas.PropCount; i++)
                {
                    AssertVisible(t, atlas.Prop(i), $"prop {i}");
                }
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
        public void TheTilesStayOutsideTheAtlasAndRepeat()
        {
            Assert.NotNull(rects.GrassTile);
            Assert.NotNull(rects.RoadTile);
            Assert.AreNotSame(rects.Atlas, rects.GrassTile);
            Assert.AreNotSame(rects.Atlas, rects.RoadTile);
            Assert.AreNotEqual(rects.GrassTile, rects.RoadTile);
            Assert.AreEqual(TextureWrapMode.Repeat, rects.GrassTile.wrapMode);
            Assert.AreEqual(TextureWrapMode.Repeat, rects.RoadTile.wrapMode);
            Assert.AreSame(rects.GrassTile, atlas.GrassTile);
            Assert.AreSame(rects.RoadTile, atlas.RoadTile);
            Assert.AreEqual(64, rects.GrassTile.width);
            Assert.AreEqual(64, rects.RoadTile.width);
        }

        [Test]
        public void TheCellsAreExtrudedAndTheTransparentRimKeepsTheColorOfItsNeighbours()
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Assert.IsTrue(t.LoadImage(File.ReadAllBytes("Packages/com.kruchaang.mytharmy/Content/MythArmyAtlas.png")));
            try
            {
                Color32[] px = t.GetPixels32();
                int w = t.width;
                int dark = 0;
                int bleeding = 0;
                var cells = new List<Rect>();
                for (int i = 0; i < 8; i++)
                {
                    cells.Add(atlas.Unit(i));
                }

                for (int i = 0; i < 5; i++)
                {
                    cells.Add(atlas.Enemy(i));
                    cells.Add(rects.Projectiles[i]);
                }

                cells.Add(atlas.Hut);
                cells.Add(atlas.Gate);
                cells.Add(atlas.Puff);
                cells.Add(atlas.Wisp);
                cells.Add(rects.Star);
                for (int i = 0; i < atlas.PropCount; i++)
                {
                    cells.Add(atlas.Prop(i));
                }

                foreach (Rect uv in cells)
                {
                    int x0 = Mathf.RoundToInt(uv.xMin * w);
                    int y0 = Mathf.RoundToInt(uv.yMin * w);
                    int cw = Mathf.RoundToInt(uv.width * w);
                    int ch = Mathf.RoundToInt(uv.height * w);
                    for (int y = y0 - 2; y < y0 + ch + 2; y++)
                    {
                        for (int x = x0 - 2; x < x0 + cw + 2; x++)
                        {
                            Color32 p = px[y * w + x];
                            if (p.a != 0 || !NextToColor(px, w, x, y))
                            {
                                continue;
                            }

                            bleeding++;
                            if (p.r == 0 && p.g == 0 && p.b == 0)
                            {
                                dark++;
                            }
                        }
                    }
                }

                Assert.Greater(bleeding, 100);
                Assert.AreEqual(0, dark);
                AssertExtruded(px, w, atlas.Unit(0));
                AssertExtruded(px, w, atlas.Hut);
                AssertExtruded(px, w, rects.Star);
            }
            finally
            {
                Object.DestroyImmediate(t);
            }
        }

        static bool NextToColor(Color32[] px, int w, int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    Color32 q = px[(y + dy) * w + x + dx];
                    if (q.a > 0 && Mathf.Max(q.r, Mathf.Max(q.g, q.b)) > 80)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        static void AssertExtruded(Color32[] px, int w, Rect uv)
        {
            int x0 = Mathf.RoundToInt(uv.xMin * w);
            int y0 = Mathf.RoundToInt(uv.yMin * w);
            int cw = Mathf.RoundToInt(uv.width * w);
            int ch = Mathf.RoundToInt(uv.height * w);
            for (int i = 1; i <= 2; i++)
            {
                for (int x = 0; x < cw; x++)
                {
                    Assert.AreEqual(px[y0 * w + x0 + x].a, px[(y0 - i) * w + x0 + x].a, $"bottom extrusion {i} at {x}");
                    Assert.AreEqual(px[(y0 + ch - 1) * w + x0 + x].a, px[(y0 + ch - 1 + i) * w + x0 + x].a, $"top extrusion {i} at {x}");
                }
            }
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
