using UnityEngine;

namespace MythArmy
{
    public class PackedAtlas : IBattleAtlas
    {
        static readonly int[] ProjectileOfUnit = { -1, 0, -1, 1, 2, 3, -1, 4 };

        readonly MythArmyAtlasRects rects;

        public PackedAtlas(MythArmyAtlasRects rects)
        {
            this.rects = rects;
        }

        public Texture Texture
        {
            get { return rects.Atlas; }
        }

        public Rect Puff
        {
            get { return rects.Puff; }
        }

        public Rect Wisp
        {
            get { return rects.Wisp; }
        }

        public Rect RoadJoint
        {
            get { return rects.RoadJoint; }
        }

        public Texture GrassTile
        {
            get { return rects.GrassTile; }
        }

        public Texture RoadTile
        {
            get { return rects.RoadTile; }
        }

        public Rect Hut
        {
            get { return rects.Hut; }
        }

        public Rect Gate
        {
            get { return rects.Gate; }
        }

        public int PropCount
        {
            get { return rects.Props.Length; }
        }

        public Rect Prop(int index)
        {
            return rects.Props[index];
        }

        public Rect Unit(int kind)
        {
            return rects.Units[Mathf.Clamp(kind, 0, rects.Units.Length - 1)];
        }

        public Rect Enemy(int kind)
        {
            return rects.Enemies[Mathf.Clamp(kind, 0, rects.Enemies.Length - 1)];
        }

        public Rect Projectile(int unitKind)
        {
            int index = unitKind >= 0 && unitKind < ProjectileOfUnit.Length ? ProjectileOfUnit[unitKind] : -1;
            return index < 0 ? rects.Star : rects.Projectiles[index];
        }
    }
}
