using UnityEngine;

namespace MythArmy
{
    public interface IBattleAtlas
    {
        Texture Texture { get; }
        Rect Unit(int kind);
        Rect Enemy(int kind);
        Rect Projectile(int unitKind);
        Rect Puff { get; }
        Rect Wisp { get; }
        Rect RoadJoint { get; }
        Texture GrassTile { get; }
        Texture RoadTile { get; }
        Rect Hut { get; }
        Rect Gate { get; }
        int PropCount { get; }
        Rect Prop(int index);
    }
}
