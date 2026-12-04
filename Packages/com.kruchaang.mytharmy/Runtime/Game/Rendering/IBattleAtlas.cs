using UnityEngine;

namespace MythArmy
{
    public interface IBattleAtlas
    {
        Texture Texture { get; }
        Rect Unit(int kind);
        Rect Enemy(int kind);
        Rect Projectile { get; }
        Rect Puff { get; }
        Rect Road { get; }
    }
}
