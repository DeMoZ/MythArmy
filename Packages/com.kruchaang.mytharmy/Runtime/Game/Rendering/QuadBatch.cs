using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace MythArmy
{
    [StructLayout(LayoutKind.Sequential)]
    public struct BatchVertex
    {
        public Vector3 Position;
        public Color32 Color;
        public Vector2 Uv;
    }

    public class QuadBatch
    {
        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2)
        };

        const MeshUpdateFlags Flags = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices |
                                      MeshUpdateFlags.DontNotifyMeshUsers;

        readonly BatchVertex[] vertices;
        readonly ushort[] indices;
        readonly Bounds bounds;
        Mesh prepared;

        public readonly int Capacity;

        public int Count { get; private set; }

        public QuadBatch(int capacity, Bounds bounds)
        {
            if (capacity < 1 || capacity * 4 > ushort.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            Capacity = capacity;
            this.bounds = bounds;
            vertices = new BatchVertex[capacity * 4];
            indices = new ushort[capacity * 6];
            for (int q = 0; q < capacity; q++)
            {
                int v = q * 4;
                int i = q * 6;
                indices[i] = (ushort)v;
                indices[i + 1] = (ushort)(v + 1);
                indices[i + 2] = (ushort)(v + 2);
                indices[i + 3] = (ushort)v;
                indices[i + 4] = (ushort)(v + 2);
                indices[i + 5] = (ushort)(v + 3);
            }
        }

        public void Begin()
        {
            Count = 0;
        }

        public bool Add(Vector2 position, Vector2 size, Rect uv, Color32 color)
        {
            if (Count >= Capacity)
            {
                return false;
            }

            float hx = size.x * 0.5f;
            float hy = size.y * 0.5f;
            int v = Count * 4;
            Set(v, position.x - hx, position.y - hy, uv.xMin, uv.yMin, color);
            Set(v + 1, position.x - hx, position.y + hy, uv.xMin, uv.yMax, color);
            Set(v + 2, position.x + hx, position.y + hy, uv.xMax, uv.yMax, color);
            Set(v + 3, position.x + hx, position.y - hy, uv.xMax, uv.yMin, color);
            Count++;
            return true;
        }

        public bool AddRotated(Vector2 position, Vector2 size, Vector2 direction, Rect uv, Color32 color)
        {
            if (Count >= Capacity)
            {
                return false;
            }

            float hx = size.x * 0.5f;
            float hy = size.y * 0.5f;
            Vector2 right = new Vector2(direction.y, -direction.x);
            int v = Count * 4;
            Set(v, position.x - right.x * hx - direction.x * hy, position.y - right.y * hx - direction.y * hy, uv.xMin, uv.yMin, color);
            Set(v + 1, position.x - right.x * hx + direction.x * hy, position.y - right.y * hx + direction.y * hy, uv.xMin, uv.yMax, color);
            Set(v + 2, position.x + right.x * hx + direction.x * hy, position.y + right.y * hx + direction.y * hy, uv.xMax, uv.yMax, color);
            Set(v + 3, position.x + right.x * hx - direction.x * hy, position.y + right.y * hx - direction.y * hy, uv.xMax, uv.yMin, color);
            Count++;
            return true;
        }

        public bool AddSegment(Vector2 from, Vector2 to, float width, Rect uv, Color32 color)
        {
            if (Count >= Capacity)
            {
                return false;
            }

            Vector2 d = to - from;
            float len = d.magnitude;
            Vector2 n = len > 0f ? new Vector2(-d.y, d.x) * (width * 0.5f / len) : new Vector2(0f, width * 0.5f);
            int v = Count * 4;
            Set(v, from.x - n.x, from.y - n.y, uv.xMin, uv.yMin, color);
            Set(v + 1, from.x + n.x, from.y + n.y, uv.xMin, uv.yMax, color);
            Set(v + 2, to.x + n.x, to.y + n.y, uv.xMax, uv.yMax, color);
            Set(v + 3, to.x - n.x, to.y - n.y, uv.xMax, uv.yMin, color);
            Count++;
            return true;
        }

        public bool AddRoadSegment(Vector2 from, Vector2 to, float width, float uMin, float uMax, float lengthInTiles, Color32 color)
        {
            if (Count >= Capacity)
            {
                return false;
            }

            Vector2 d = to - from;
            float len = d.magnitude;
            Vector2 n = len > 0f ? new Vector2(-d.y, d.x) * (width * 0.5f / len) : new Vector2(0f, width * 0.5f);
            int v = Count * 4;
            Set(v, from.x - n.x, from.y - n.y, uMin, 0f, color);
            Set(v + 1, from.x + n.x, from.y + n.y, uMax, 0f, color);
            Set(v + 2, to.x + n.x, to.y + n.y, uMax, lengthInTiles, color);
            Set(v + 3, to.x - n.x, to.y - n.y, uMin, lengthInTiles, color);
            Count++;
            return true;
        }

        public void Upload(Mesh mesh)
        {
            if (prepared != mesh)
            {
                mesh.SetVertexBufferParams(vertices.Length, Layout);
                mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt16);
                mesh.SetIndexBufferData(indices, 0, 0, indices.Length, Flags);
                mesh.subMeshCount = 1;
                mesh.bounds = bounds;
                prepared = mesh;
            }

            if (Count > 0)
            {
                mesh.SetVertexBufferData(vertices, 0, 0, Count * 4, 0, Flags);
            }

            mesh.SetSubMesh(0, new SubMeshDescriptor(0, Count * 6), Flags);
        }

        void Set(int index, float x, float y, float u, float v, Color32 color)
        {
            vertices[index] = new BatchVertex { Position = new Vector3(x, y, 0f), Color = color, Uv = new Vector2(u, v) };
        }
    }
}
