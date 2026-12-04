using UnityEngine;

namespace MythArmy
{
    [CreateAssetMenu(fileName = "MythArmyAtlasRects", menuName = "MythArmy/Atlas Rects")]
    public class MythArmyAtlasRects : ScriptableObject
    {
        public Texture2D Atlas;
        public Rect[] Units = new Rect[8];
        public Rect[] Enemies = new Rect[5];
        public Rect[] Projectiles = new Rect[5];
        public Rect Star;
        public Rect Pip;
        public Rect Puff;
        public Rect Road;
        public Rect Hut;
        public Rect Gate;
        public Rect[] Props = new Rect[0];
    }
}
