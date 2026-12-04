using System;
using UnityEngine;

namespace MythArmy
{
    public class PlaceholderAtlas : IBattleAtlas, IDisposable
    {
        const int Columns = 4;
        const int Cell = 16;
        const int UnitCells = 8;
        const int EnemyStart = 8;
        const int EnemyCells = 5;
        const int ProjectileCell = 13;
        const int PuffCell = 14;
        const int RoadCell = 15;

        static readonly Color32[] UnitColors =
        {
            new Color32(60, 120, 220, 255), new Color32(60, 190, 90, 255), new Color32(40, 200, 200, 255),
            new Color32(230, 190, 40, 255), new Color32(240, 140, 40, 255), new Color32(150, 220, 60, 255),
            new Color32(240, 240, 240, 255), new Color32(240, 80, 120, 255)
        };

        static readonly Color32[] EnemyColors =
        {
            new Color32(190, 170, 240, 255), new Color32(150, 60, 160, 255), new Color32(110, 40, 40, 255),
            new Color32(90, 90, 110, 255), new Color32(200, 40, 40, 255)
        };

        readonly Texture2D texture;
        readonly Rect[] rects = new Rect[Columns * Columns];

        public PlaceholderAtlas()
        {
            int size = Columns * Cell;
            texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "MythArmyPlaceholderAtlas",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[size * size];
            for (int c = 0; c < rects.Length; c++)
            {
                int cx = c % Columns;
                int cy = c / Columns;
                Color32 color = ColorOf(c);
                bool solid = c == RoadCell;
                for (int y = 0; y < Cell; y++)
                {
                    for (int x = 0; x < Cell; x++)
                    {
                        float dx = x + 0.5f - Cell * 0.5f;
                        float dy = y + 0.5f - Cell * 0.5f;
                        bool inside = solid || dx * dx + dy * dy <= (Cell * 0.45f) * (Cell * 0.45f);
                        pixels[(cy * Cell + y) * size + cx * Cell + x] = inside ? color : new Color32(0, 0, 0, 0);
                    }
                }

                float half = 0.5f / size;
                rects[c] = new Rect((float)cx / Columns + half, (float)cy / Columns + half, 1f / Columns - 2f * half,
                    1f / Columns - 2f * half);
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
        }

        public Texture Texture
        {
            get { return texture; }
        }

        public Rect Projectile
        {
            get { return rects[ProjectileCell]; }
        }

        public Rect Puff
        {
            get { return rects[PuffCell]; }
        }

        public Rect Road
        {
            get { return rects[RoadCell]; }
        }

        public Rect Unit(int kind)
        {
            return rects[Mathf.Clamp(kind, 0, UnitCells - 1)];
        }

        public Rect Enemy(int kind)
        {
            return rects[EnemyStart + Mathf.Clamp(kind, 0, EnemyCells - 1)];
        }

        public void Dispose()
        {
            if (texture != null)
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        static Color32 ColorOf(int cell)
        {
            if (cell < UnitCells)
            {
                return UnitColors[cell];
            }

            if (cell < EnemyStart + EnemyCells)
            {
                return EnemyColors[cell - EnemyStart];
            }

            if (cell == ProjectileCell)
            {
                return new Color32(255, 255, 255, 255);
            }

            if (cell == PuffCell)
            {
                return new Color32(255, 255, 255, 255);
            }

            if (cell == RoadCell)
            {
                return new Color32(150, 120, 80, 255);
            }

            return new Color32(0, 0, 0, 0);
        }
    }
}
