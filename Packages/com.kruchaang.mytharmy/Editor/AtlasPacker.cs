using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MythArmy.Editor
{
    public static class AtlasPacker
    {
        public const string ContentDir = "Packages/com.kruchaang.mytharmy/Content";
        public const string ArtDir = ContentDir + "/Art";
        public const string AtlasPath = ContentDir + "/MythArmyAtlas.png";
        public const string RectsPath = ContentDir + "/MythArmyAtlasRects.asset";
        public const int Padding = 4;

        public const int BleedPasses = 6;

        static readonly string[] Units = { "guard", "archer", "twin_blades", "spear_thrower", "net_caster", "blowgun_hunter", "war_drummer", "rocketeer" };
        static readonly string[] Enemies = { "will_o_wisp", "krasue", "phi_pop", "pret", "yak" };
        static readonly string[] Projectiles = { "arrow", "spear", "net", "dart", "rocket" };
        static readonly string[] Props = { "prop_banana_tree", "prop_bush", "prop_rock", "prop_haystack", "prop_bamboo" };

        class Cell
        {
            public string Key;
            public Color32[] Source;
            public int Width;
            public int Height;
            public int X;
            public int Y;
        }

        [MenuItem("MythArmy/Art/Pack Atlas")]
        public static void Pack()
        {
            var cells = new List<Cell>();
            foreach (string name in Units)
            {
                AddCell(cells, name, "Units");
            }

            foreach (string name in Enemies)
            {
                AddCell(cells, name, "Enemies");
            }

            foreach (string name in Projectiles)
            {
                AddCell(cells, name, "Projectiles");
            }

            AddCell(cells, "puff", "Effects");
            AddCell(cells, "wisp", "Effects");
            AddCell(cells, "star", "UI");
            AddCell(cells, "rank_pip", "UI");
            AddCell(cells, "school_hut", "World");
            AddCell(cells, "bamboo_gate", "World");
            AddCell(cells, "road_joint", "World");
            foreach (string name in Props)
            {
                AddCell(cells, name, "World");
            }

            int size = Layout(cells);
            var pixels = new Color32[size * size];
            foreach (Cell c in cells)
            {
                Blit(pixels, size, c);
            }

            var atlas = new Texture2D(size, size, TextureFormat.RGBA32, false);
            atlas.SetPixels32(pixels);
            File.WriteAllBytes(AtlasPath, atlas.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(atlas);
            AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceUpdate);
            ConfigureAtlas();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
            WriteRects(cells, texture, size);
            WriteIcon();
            AssetDatabase.SaveAssets();
            Debug.Log($"MythArmy atlas packed: {cells.Count} cells into {size}x{size}");
        }

        public static void PackBatch()
        {
            Pack();
            AssetDatabase.Refresh();
        }

        static Sprite LoadSprite(string name, string folder)
        {
            string path = $"{ArtDir}/{folder}/{name}.svg";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new InvalidOperationException($"Cannot load the sprite {path}");
            }

            return sprite;
        }

        static void AddCell(List<Cell> cells, string name, string folder)
        {
            Texture2D texture = LoadSprite(name, folder).texture;
            cells.Add(new Cell { Key = name, Source = texture.GetPixels32(), Width = texture.width, Height = texture.height });
        }

        static void WriteIcon()
        {
            var definition = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>($"{ContentDir}/MythArmyDefinition.asset");
            if (definition == null)
            {
                return;
            }

            var so = new SerializedObject(definition);
            so.FindProperty("Icon").objectReferenceValue = LoadSprite("game_icon", "UI");
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
        }

        static int Layout(List<Cell> cells)
        {
            var order = new List<Cell>(cells);
            order.Sort((a, b) =>
            {
                int byHeight = b.Height.CompareTo(a.Height);
                return byHeight != 0 ? byHeight : string.CompareOrdinal(a.Key, b.Key);
            });
            for (int size = 128; size <= 2048; size *= 2)
            {
                int x = 0;
                int y = 0;
                int rowHeight = 0;
                bool fits = true;
                foreach (Cell c in order)
                {
                    int w = c.Width + Padding * 2;
                    int h = c.Height + Padding * 2;
                    if (x + w > size)
                    {
                        x = 0;
                        y += rowHeight;
                        rowHeight = 0;
                    }

                    if (y + h > size || w > size)
                    {
                        fits = false;
                        break;
                    }

                    c.X = x + Padding;
                    c.Y = y + Padding;
                    x += w;
                    rowHeight = Math.Max(rowHeight, h);
                }

                if (fits)
                {
                    return size;
                }
            }

            throw new InvalidOperationException("The art does not fit into 2048x2048");
        }

        static void Blit(Color32[] atlas, int atlasSize, Cell c)
        {
            int w = c.Width + Padding * 2;
            int h = c.Height + Padding * 2;
            var padded = new Color32[w * h];
            var filled = new bool[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int sx = Mathf.Clamp(x - Padding, 0, c.Width - 1);
                    int sy = Mathf.Clamp(y - Padding, 0, c.Height - 1);
                    Color32 p = c.Source[sy * c.Width + sx];
                    padded[y * w + x] = p;
                    filled[y * w + x] = p.a > 0;
                }
            }

            for (int pass = 0; pass < BleedPasses; pass++)
            {
                var next = (bool[])filled.Clone();
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        if (filled[y * w + x])
                        {
                            continue;
                        }

                        int r = 0;
                        int g = 0;
                        int b = 0;
                        int n = 0;
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int nx = x + dx;
                                int ny = y + dy;
                                if (nx < 0 || ny < 0 || nx >= w || ny >= h || !filled[ny * w + nx])
                                {
                                    continue;
                                }

                                Color32 q = padded[ny * w + nx];
                                r += q.r;
                                g += q.g;
                                b += q.b;
                                n++;
                            }
                        }

                        if (n > 0)
                        {
                            padded[y * w + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 0);
                            next[y * w + x] = true;
                        }
                    }
                }

                filled = next;
            }

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    atlas[(c.Y - Padding + y) * atlasSize + c.X - Padding + x] = padded[y * w + x];
                }
            }
        }

        static void ConfigureAtlas()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(AtlasPath);
            importer.textureType = TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            foreach (string platform in new[] { "WebGL", "Android", "iPhone", "Standalone" })
            {
                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                {
                    name = platform,
                    overridden = true,
                    maxTextureSize = 2048,
                    format = TextureImporterFormat.RGBA32,
                    textureCompression = TextureImporterCompression.Uncompressed
                });
            }

            importer.SaveAndReimport();
        }

        static Rect UvOf(Cell c, int size)
        {
            return new Rect((float)c.X / size, (float)c.Y / size, (float)c.Width / size, (float)c.Height / size);
        }

        static void WriteRects(List<Cell> cells, Texture2D texture, int size)
        {
            var byKey = new Dictionary<string, Cell>();
            foreach (Cell c in cells)
            {
                byKey[c.Key] = c;
            }

            var asset = AssetDatabase.LoadAssetAtPath<MythArmyAtlasRects>(RectsPath);
            bool created = asset == null;
            if (created)
            {
                asset = ScriptableObject.CreateInstance<MythArmyAtlasRects>();
            }

            asset.Atlas = texture;
            asset.Units = new Rect[Units.Length];
            for (int i = 0; i < Units.Length; i++)
            {
                asset.Units[i] = UvOf(byKey[Units[i]], size);
            }

            asset.Enemies = new Rect[Enemies.Length];
            for (int i = 0; i < Enemies.Length; i++)
            {
                asset.Enemies[i] = UvOf(byKey[Enemies[i]], size);
            }

            asset.Projectiles = new Rect[Projectiles.Length];
            for (int i = 0; i < Projectiles.Length; i++)
            {
                asset.Projectiles[i] = UvOf(byKey[Projectiles[i]], size);
            }

            asset.Star = UvOf(byKey["star"], size);
            asset.Pip = UvOf(byKey["rank_pip"], size);
            asset.Puff = UvOf(byKey["puff"], size);
            asset.Wisp = UvOf(byKey["wisp"], size);
            asset.RoadJoint = UvOf(byKey["road_joint"], size);
            asset.Hut = UvOf(byKey["school_hut"], size);
            asset.Gate = UvOf(byKey["bamboo_gate"], size);
            asset.Props = new Rect[Props.Length];
            for (int i = 0; i < Props.Length; i++)
            {
                asset.Props[i] = UvOf(byKey[Props[i]], size);
            }

            asset.GrassTile = LoadSprite("grass_tile", "World").texture;
            asset.RoadTile = LoadSprite("road_tile", "World").texture;

            if (created)
            {
                AssetDatabase.CreateAsset(asset, RectsPath);
            }
            else
            {
                EditorUtility.SetDirty(asset);
            }
        }
    }
}
