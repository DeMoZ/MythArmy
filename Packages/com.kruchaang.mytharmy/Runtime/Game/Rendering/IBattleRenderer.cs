using System;
using UnityEngine;

namespace MythArmy
{
    public interface IBattleRenderer : IDisposable
    {
        RenderTexture Target { get; }
        void Resize(int width, int height);
        void SetMap(MapSettings map);
        void Render(BattleWorld world, float deltaTime);
    }
}
