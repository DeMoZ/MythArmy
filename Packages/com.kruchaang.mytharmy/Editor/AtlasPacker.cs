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
        public const int Padding = 2;

        static readonly string[] Projectiles = { "Arrow", "Spear", "Net", "Dart", "Rocket" };
        static readonly string[] Props = { "Tree", "Bush", "Rock", "Flowers", "BambooClump", "Fence", "Crate" };

        class Cell
        {
            public string Key;
            public string Path;
            public Texture2D Pixels;
            public int X;
            public int Y;
        }

        [MenuItem("MythArmy/Art/Pack Atlas")]
        public static void Pack()
        {
            var cells = new List<Cell>();
            AddKinds(cells, "Units", "Unit", 8);
            AddKinds(cells, "Enemies", "Enemy", 5);
            foreach (string name in Projectiles)
            {
                AddCell(cells, $"fx.{name}", $"{ArtDir}/Fx/{name}.png");
            }

            foreach (string name in new[] { "Star", "Pip", "Puff" })
            {
                AddCell(cells, $"fx.{name}", $"{ArtDir}/Fx/{name}.png");
            }

            foreach (string name in new[] { "Road", "Hut", "Gate" })
            {
                AddCell(cells, $"prop.{name}", $"{ArtDir}/Props/{name}.png");
            }

            foreach (string name in Props)
            {
                AddCell(cells, $"prop.{name}", $"{ArtDir}/Props/{name}.png");
            }

            int size = Layout(cells);
            var atlas = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var clear = new Color32[size * size];
            atlas.SetPixels32(clear);
            foreach (Cell c in cells)
            {
                Blit(atlas, c);
            }

            File.WriteAllBytes(AtlasPath, atlas.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(atlas);
            AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceUpdate);
            ConfigureAtlas();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
            WriteRects(cells, texture, size);
            foreach (Cell c in cells)
            {
                UnityEngine.Object.DestroyImmediate(c.Pixels);
                ConfigureSource(c.Path);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"MythArmy atlas packed: {cells.Count} cells into {size}x{size}");
        }

        public static void PackBatch()
        {
            Pack();
            AssetDatabase.Refresh();
        }

        static void AddKinds(List<Cell> cells, string folder, string prefix, int count)
        {
            string dir = $"{ArtDir}/{folder}";
            for (int i = 0; i < count; i++)
            {
                string[] files = Directory.GetFiles(dir, $"{prefix}{i}_*.png");
                if (files.Length != 1)
                {
                    throw new InvalidOperationException($"Expected one {prefix}{i}_*.png in {dir}");
                }

                AddCell(cells, $"{prefix.ToLowerInvariant()}.{i}", files[0].Replace('\\', '/'));
            }
        }

        static void AddCell(List<Cell> cells, string key, string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!File.Exists(path) || !texture.LoadImage(File.ReadAllBytes(path)))
            {
                throw new InvalidOperationException($"Cannot read {path}");
            }

            cells.Add(new Cell { Key = key, Path = path, Pixels = texture });
        }

        static int Layout(List<Cell> cells)
        {
            var order = new List<Cell>(cells);
            order.Sort((a, b) =>
            {
                int byHeight = b.Pixels.height.CompareTo(a.Pixels.height);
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
                    int w = c.Pixels.width + Padding * 2;
                    int h = c.Pixels.height + Padding * 2;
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

        static void Blit(Texture2D atlas, Cell c)
        {
            Texture2D src = c.Pixels;
            for (int y = -Padding; y < src.height + Padding; y++)
            {
                for (int x = -Padding; x < src.width + Padding; x++)
                {
                    int sx = Mathf.Clamp(x, 0, src.width - 1);
                    int sy = Mathf.Clamp(y, 0, src.height - 1);
                    atlas.SetPixel(c.X + x, c.Y + y, src.GetPixel(sx, sy));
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

        static void ConfigureSource(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            bool dirty = importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled
                || importer.textureCompression != TextureImporterCompression.Uncompressed;
            if (!dirty)
            {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        static Rect UvOf(Cell c, int size)
        {
            return new Rect((float)c.X / size, (float)c.Y / size, (float)c.Pixels.width / size, (float)c.Pixels.height / size);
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
            asset.Units = new Rect[8];
            for (int i = 0; i < 8; i++)
            {
                asset.Units[i] = UvOf(byKey[$"unit.{i}"], size);
            }

            asset.Enemies = new Rect[5];
            for (int i = 0; i < 5; i++)
            {
                asset.Enemies[i] = UvOf(byKey[$"enemy.{i}"], size);
            }

            asset.Projectiles = new Rect[Projectiles.Length];
            for (int i = 0; i < Projectiles.Length; i++)
            {
                asset.Projectiles[i] = UvOf(byKey[$"fx.{Projectiles[i]}"], size);
            }

            asset.Star = UvOf(byKey["fx.Star"], size);
            asset.Pip = UvOf(byKey["fx.Pip"], size);
            asset.Puff = UvOf(byKey["fx.Puff"], size);
            asset.Road = UvOf(byKey["prop.Road"], size);
            asset.Hut = UvOf(byKey["prop.Hut"], size);
            asset.Gate = UvOf(byKey["prop.Gate"], size);
            asset.Props = new Rect[Props.Length];
            for (int i = 0; i < Props.Length; i++)
            {
                asset.Props[i] = UvOf(byKey[$"prop.{Props[i]}"], size);
            }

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
