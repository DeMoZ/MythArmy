using System;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;

namespace MythArmy
{
    public class BattleRenderer : IBattleRenderer
    {
        public const int MaxHeight = 1024;
        public const int Buckets = 64;
        public const float ProjectileSeconds = 0.2f;
        public const float PuffSeconds = 0.3f;
        const float RoadWidthFactor = 0.14f;
        const float BodyFactor = 0.5f;
        const float BossScale = 2.2f;
        const float SidewaysFactor = 0.4f;
        const float TileFactor = 1.4f;
        const float RoadUMin = 0.14f;
        const float RoadUMax = 0.86f;
        const int MaxDecor = 256;

        static readonly Color32 White = new Color32(255, 255, 255, 255);
        static readonly Color32 SlowTint = new Color32(130, 170, 255, 255);
        static readonly Color32 PoisonTint = new Color32(130, 255, 130, 255);
        static readonly Color32 BothTint = new Color32(110, 220, 220, 255);
        static readonly float[] PropScale = { 1.3f, 0.9f, 0.8f, 1.0f, 1.0f };
        static readonly Color32 EnemyShot = new Color32(230, 120, 255, 255);

        readonly BattleSettings battle;
        readonly IBattleAtlas atlas;
        readonly Material material;
        readonly Material grassMaterial;
        readonly Material roadMaterial;
        readonly Mesh grassMesh;
        readonly Mesh roadMesh;
        readonly Mesh bodyMesh;
        readonly Mesh effectMesh;
        readonly CommandBuffer cmd = new CommandBuffer { name = "MythArmyBattle" };
        readonly int unitCap;
        readonly float[] px;
        readonly float[] py;
        readonly float[] size;
        readonly Color32[] tint;
        readonly int[] bucketOf;
        readonly int[] sorted;
        readonly int[] counts = new int[Buckets + 1];
        readonly float[] shotAx;
        readonly float[] shotAy;
        readonly float[] shotBx;
        readonly float[] shotBy;
        readonly float[] shotAge;
        readonly int[] shotKind;
        readonly bool[] shotEnemy;
        readonly float[] puffX;
        readonly float[] puffY;
        readonly float[] puffAge;
        readonly bool[] puffWisp;
        readonly Vector2[] decorPosition = new Vector2[MaxDecor];
        readonly Vector2[] decorSize = new Vector2[MaxDecor];
        readonly Rect[] decorUv = new Rect[MaxDecor];
        readonly QuadBatch grassBatch;
        readonly QuadBatch bodyBatch;
        readonly QuadBatch effectBatch;
        QuadBatch roadBatch;
        RenderTexture target;
        LaneMap map;
        Vector2[] mapPoints;
        int shots;
        int puffs;
        int decorCount;
        float fieldW = 1f;
        float fieldH = 1f;
        float clock;
        float lastEventTime = -1f;

        public RenderTexture Target
        {
            get { return target; }
        }

        public int BodyQuads { get; private set; }
        public int ProjectileQuads { get; private set; }
        public int PuffQuads { get; private set; }
        public int RoadQuads { get; private set; }
        public int DrawCalls { get; private set; }
        public double LastFillMilliseconds { get; private set; }

        public BattleRenderer(BattleSettings battle, IBattleAtlas atlas, Material material)
        {
            this.battle = battle;
            this.atlas = atlas;
            this.material = material;
            material.mainTexture = atlas.Texture;
            grassMaterial = new Material(material) { name = "MythArmyGrass", mainTexture = atlas.GrassTile, hideFlags = HideFlags.HideAndDontSave };
            roadMaterial = new Material(material) { name = "MythArmyRoadTile", mainTexture = atlas.RoadTile, hideFlags = HideFlags.HideAndDontSave };
            unitCap = battle.MaxUnits;
            int bodies = battle.MaxUnits + battle.MaxEnemies;
            px = new float[bodies];
            py = new float[bodies];
            size = new float[bodies];
            tint = new Color32[bodies];
            bucketOf = new int[bodies];
            sorted = new int[bodies];
            shotAx = new float[battle.MaxProjectiles];
            shotAy = new float[battle.MaxProjectiles];
            shotBx = new float[battle.MaxProjectiles];
            shotBy = new float[battle.MaxProjectiles];
            shotAge = new float[battle.MaxProjectiles];
            shotKind = new int[battle.MaxProjectiles];
            shotEnemy = new bool[battle.MaxProjectiles];
            puffX = new float[battle.MaxPuffs];
            puffY = new float[battle.MaxPuffs];
            puffAge = new float[battle.MaxPuffs];
            puffWisp = new bool[battle.MaxPuffs];
            var bounds = new Bounds(Vector3.zero, new Vector3(1e5f, 1e5f, 10f));
            bodyBatch = new QuadBatch(Math.Max(1, bodies) + MaxDecor, bounds);
            grassBatch = new QuadBatch(1, bounds);
            effectBatch = new QuadBatch(Math.Max(1, battle.MaxProjectiles + battle.MaxPuffs), bounds);
            grassMesh = NewMesh("MythArmyGrass");
            roadMesh = NewMesh("MythArmyRoad");
            bodyMesh = NewMesh("MythArmyBodies");
            effectMesh = NewMesh("MythArmyEffects");
        }

        public void Resize(int width, int height)
        {
            width = Math.Max(1, width);
            height = Math.Max(1, height);
            if (height > MaxHeight)
            {
                width = Math.Max(1, (int)((long)width * MaxHeight / height));
                height = MaxHeight;
            }

            if (target != null && target.width == width && target.height == height)
            {
                return;
            }

            ReleaseTarget();
            target = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
            {
                name = "MythArmyField",
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            target.Create();
            fieldW = width;
            fieldH = height;
            RebuildCommands();
            if (mapPoints != null)
            {
                BuildRoad();
            }
        }

        public void SetMap(MapSettings mapSettings)
        {
            mapPoints = mapSettings.Points;
            map = new LaneMap(mapSettings);
            if (target != null)
            {
                BuildRoad();
            }
        }

        public void Render(BattleWorld world, float deltaTime)
        {
            if (target == null || map == null)
            {
                return;
            }

            long started = Stopwatch.GetTimestamp();
            clock += deltaTime;
            ConsumeEvents(world);
            AgeEffects(deltaTime);
            FillBodies(world);
            FillEffects();
            bodyBatch.Upload(bodyMesh);
            effectBatch.Upload(effectMesh);
            LastFillMilliseconds = (Stopwatch.GetTimestamp() - started) * 1000.0 / Stopwatch.Frequency;
            Graphics.ExecuteCommandBuffer(cmd);
        }

        public void Dispose()
        {
            ReleaseTarget();
            cmd.Release();
            DestroyMesh(grassMesh);
            DestroyMesh(roadMesh);
            UnityEngine.Object.DestroyImmediate(grassMaterial);
            UnityEngine.Object.DestroyImmediate(roadMaterial);
            DestroyMesh(bodyMesh);
            DestroyMesh(effectMesh);
        }

        void ReleaseTarget()
        {
            if (target != null)
            {
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
                target = null;
            }
        }

        static Mesh NewMesh(string name)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            m.MarkDynamic();
            return m;
        }

        static void DestroyMesh(Mesh m)
        {
            if (m != null)
            {
                UnityEngine.Object.DestroyImmediate(m);
            }
        }

        void RebuildCommands()
        {
            cmd.Clear();
            cmd.SetRenderTarget(target);
            cmd.ClearRenderTarget(false, true, new Color(0.43f, 0.73f, 0.29f, 1f));
            Matrix4x4 proj = GL.GetGPUProjectionMatrix(Matrix4x4.Ortho(0f, fieldW, 0f, fieldH, -1f, 1f), false);
            cmd.SetViewProjectionMatrices(Matrix4x4.identity, proj);
            cmd.DrawMesh(grassMesh, Matrix4x4.identity, grassMaterial, 0, 0);
            cmd.DrawMesh(roadMesh, Matrix4x4.identity, roadMaterial, 0, 0);
            cmd.DrawMesh(bodyMesh, Matrix4x4.identity, material, 0, 0);
            cmd.DrawMesh(effectMesh, Matrix4x4.identity, material, 0, 0);
            DrawCalls = 4;
        }

        void BuildRoad()
        {
            int n = mapPoints.Length;
            float width = fieldW * RoadWidthFactor;
            float tile = width * TileFactor;
            var bounds = new Bounds(Vector3.zero, new Vector3(1e5f, 1e5f, 10f));
            grassBatch.Begin();
            grassBatch.Add(new Vector2(fieldW * 0.5f, fieldH * 0.5f), new Vector2(fieldW, fieldH), new Rect(0f, 0f, fieldW / tile, fieldH / tile), White);
            grassBatch.Upload(grassMesh);
            roadBatch = new QuadBatch(Math.Max(1, n), bounds);
            roadBatch.Begin();
            float segmentWidth = (RoadUMax - RoadUMin) * tile;
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 a = ToField(mapPoints[i]);
                Vector2 b = ToField(mapPoints[i + 1]);
                roadBatch.AddRoadSegment(a, b, segmentWidth, RoadUMin, RoadUMax, (b - a).magnitude / tile, White);
            }

            roadBatch.Upload(roadMesh);
            decorCount = 0;
            for (int i = 0; i < n; i++)
            {
                AddDecorQuad(ToField(mapPoints[i]), new Vector2(segmentWidth, segmentWidth), atlas.RoadJoint);
            }

            RoadQuads = roadBatch.Count + n;
            AddDecor(width);
        }

        void AddDecorQuad(Vector2 position, Vector2 quadSize, Rect uv)
        {
            if (decorCount >= MaxDecor)
            {
                return;
            }

            decorPosition[decorCount] = position;
            decorSize[decorCount] = quadSize;
            decorUv[decorCount] = uv;
            decorCount++;
        }

        void AddDecor(float roadWidth)
        {
            int n = mapPoints.Length;
            Vector2 gate = ToField(mapPoints[0]);
            float gateW = roadWidth * 1.8f;
            AddDecorQuad(new Vector2(gate.x, gate.y - gateW * 0.2f), new Vector2(gateW, gateW), atlas.Gate);
            Vector2 hut = ToField(mapPoints[n - 1]);
            float hutSize = roadWidth * 2.2f;
            AddDecorQuad(hut, new Vector2(hutSize, hutSize), atlas.Hut);
            int props = atlas.PropCount;
            if (props == 0)
            {
                return;
            }

            for (int i = 0; i < n - 1; i++)
            {
                Vector2 a = ToField(mapPoints[i]);
                Vector2 b = ToField(mapPoints[i + 1]);
                Vector2 d = (b - a).normalized;
                Vector2 normal = new Vector2(-d.y, d.x);
                for (int k = 0; k < 2; k++)
                {
                    int slot = i * 2 + k;
                    float along = 0.25f + 0.5f * k + (Hash01(slot + 101) - 0.5f) * 0.2f;
                    float side = (slot % 2 == 0 ? 1f : -1f) * roadWidth * (1.1f + Hash01(slot + 7) * 0.6f);
                    Vector2 p = Vector2.Lerp(a, b, along) + normal * side;
                    int index = (slot * 3 + i) % props;
                    float s = roadWidth * PropScale[Math.Min(index, PropScale.Length - 1)];
                    if (p.x < s * 0.5f || p.x > fieldW - s * 0.5f || p.y < s * 0.5f || p.y > fieldH - s * 0.5f || NearRoad(p, roadWidth * 0.5f + s * 0.5f))
                    {
                        continue;
                    }

                    AddDecorQuad(p, new Vector2(s, s), atlas.Prop(index));
                }
            }
        }

        bool NearRoad(Vector2 p, float distance)
        {
            for (int i = 0; i < mapPoints.Length - 1; i++)
            {
                Vector2 a = ToField(mapPoints[i]);
                Vector2 b = ToField(mapPoints[i + 1]);
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
                if ((a + ab * t - p).sqrMagnitude < distance * distance)
                {
                    return true;
                }
            }

            return false;
        }

        Vector2 ToField(Vector2 p)
        {
            return new Vector2(p.x * fieldW, p.y * fieldH);
        }

        static float Hash01(int id)
        {
            uint h = (uint)id * 2654435761u;
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            return (h & 0xFFFFu) / 65535f;
        }

        void ConsumeEvents(BattleWorld world)
        {
            if (world.Time == lastEventTime)
            {
                return;
            }

            lastEventTime = world.Time;
            float lane = battle.LaneLength;
            for (int i = 0; i < world.EventCount; i++)
            {
                BattleEvent e = world.EventAt(i);
                if (e.Type == BattleEventType.Attack)
                {
                    if (shots >= shotAge.Length)
                    {
                        continue;
                    }

                    Vector2 a = ToField(map.PointAt(e.From / lane));
                    Vector2 b = ToField(map.PointAt(e.To / lane));
                    shotAx[shots] = a.x;
                    shotAy[shots] = a.y;
                    shotBx[shots] = b.x;
                    shotBy[shots] = b.y;
                    shotAge[shots] = 0f;
                    shotEnemy[shots] = e.Side == Side.Enemy;
                    shotKind[shots] = e.Side == Side.Enemy ? -1 : e.Kind;
                    shots++;
                }
                else if (e.Type == BattleEventType.Death)
                {
                    if (puffs >= puffAge.Length)
                    {
                        continue;
                    }

                    Vector2 p = ToField(map.PointAt(e.From / lane));
                    puffX[puffs] = p.x;
                    puffY[puffs] = p.y;
                    puffAge[puffs] = 0f;
                    puffWisp[puffs] = e.Side == Side.Enemy;
                    puffs++;
                }
            }
        }

        void AgeEffects(float dt)
        {
            for (int i = 0; i < shots;)
            {
                shotAge[i] += dt;
                if (shotAge[i] >= ProjectileSeconds)
                {
                    int last = --shots;
                    shotAx[i] = shotAx[last];
                    shotAy[i] = shotAy[last];
                    shotBx[i] = shotBx[last];
                    shotBy[i] = shotBy[last];
                    shotAge[i] = shotAge[last];
                    shotKind[i] = shotKind[last];
                    shotEnemy[i] = shotEnemy[last];
                }
                else
                {
                    i++;
                }
            }

            for (int i = 0; i < puffs;)
            {
                puffAge[i] += dt;
                if (puffAge[i] >= PuffSeconds)
                {
                    int last = --puffs;
                    puffX[i] = puffX[last];
                    puffY[i] = puffY[last];
                    puffAge[i] = puffAge[last];
                    puffWisp[i] = puffWisp[last];
                }
                else
                {
                    i++;
                }
            }
        }

        void FillBodies(BattleWorld world)
        {
            float roadWidth = fieldW * RoadWidthFactor;
            float baseSize = roadWidth * BodyFactor;
            int units = Math.Min(world.Units.Count, unitCap);
            int enemies = Math.Min(world.Enemies.Count, px.Length - unitCap);
            Place(world.Units, units, 0, roadWidth, baseSize, null);
            Place(world.Enemies, enemies, unitCap, roadWidth, baseSize, world.EnemyKinds);
            Array.Clear(counts, 0, counts.Length);
            int total = 0;
            for (int i = 0; i < units; i++)
            {
                counts[bucketOf[i] + 1]++;
                total++;
            }

            for (int j = 0; j < enemies; j++)
            {
                counts[bucketOf[unitCap + j] + 1]++;
                total++;
            }

            for (int b = 1; b <= Buckets; b++)
            {
                counts[b] += counts[b - 1];
            }

            for (int i = 0; i < units; i++)
            {
                sorted[counts[bucketOf[i]]++] = i;
            }

            for (int j = 0; j < enemies; j++)
            {
                sorted[counts[bucketOf[unitCap + j]]++] = unitCap + j;
            }

            bodyBatch.Begin();
            for (int k = 0; k < decorCount; k++)
            {
                bodyBatch.Add(decorPosition[k], decorSize[k], decorUv[k], White);
            }

            for (int k = 0; k < total; k++)
            {
                int idx = sorted[k];
                Rect uv;
                if (idx < unitCap)
                {
                    uv = atlas.Unit(world.Units.Kind[idx]);
                }
                else
                {
                    uv = atlas.Enemy(world.Enemies.Kind[idx - unitCap]);
                }

                float s = size[idx];
                bodyBatch.Add(new Vector2(px[idx], py[idx]), new Vector2(s, s), uv, tint[idx]);
            }

            BodyQuads = bodyBatch.Count - decorCount;
        }

        void Place(BodyStore store, int count, int offset, float roadWidth, float baseSize, KindTable kinds)
        {
            float lane = battle.LaneLength;
            for (int i = 0; i < count; i++)
            {
                float t = store.Pos[i] / lane;
                Vector2 p = ToField(map.PointAt(t));
                Vector2 d = map.DirectionAt(t);
                float side = (Hash01(store.Id[i]) * 2f - 1f) * SidewaysFactor * roadWidth;
                float s = baseSize;
                if (kinds != null && kinds.Rows[store.Kind[i]].IsBoss)
                {
                    s *= BossScale;
                }

                float bob = Mathf.Abs(Mathf.Sin(clock * 9f + store.Id[i] * 0.7f)) * s * 0.12f;
                float x = p.x - d.y * side;
                float y = p.y + d.x * side + bob;
                int idx = offset + i;
                px[idx] = x;
                py[idx] = y;
                size[idx] = s;
                bool slow = store.SlowTimer[i] > 0f;
                bool poison = store.PoisonTimer[i] > 0f;
                tint[idx] = slow ? (poison ? BothTint : SlowTint) : (poison ? PoisonTint : White);
                int bucket = (int)((1f - y / fieldH) * Buckets);
                bucketOf[idx] = bucket < 0 ? 0 : (bucket >= Buckets ? Buckets - 1 : bucket);
            }
        }

        void FillEffects()
        {
            float bodySize = fieldW * RoadWidthFactor * BodyFactor;
            effectBatch.Begin();
            float shotSize = bodySize * 0.6f;
            for (int i = 0; i < shots; i++)
            {
                float k = shotAge[i] / ProjectileSeconds;
                var from = new Vector2(shotAx[i], shotAy[i]);
                var to = new Vector2(shotBx[i], shotBy[i]);
                Vector2 dir = to - from;
                float len = dir.magnitude;
                dir = len > 0.001f ? dir / len : Vector2.up;
                effectBatch.AddRotated(Vector2.Lerp(from, to, k), new Vector2(shotSize, shotSize), dir,
                    atlas.Projectile(shotKind[i]), shotEnemy[i] ? EnemyShot : White);
            }

            ProjectileQuads = shots;
            Rect puffUv = atlas.Puff;
            Rect wispUv = atlas.Wisp;
            for (int i = 0; i < puffs; i++)
            {
                float k = puffAge[i] / PuffSeconds;
                float s = bodySize * (0.8f + 0.8f * k);
                byte a = (byte)(200f * (1f - k));
                effectBatch.Add(new Vector2(puffX[i], puffY[i]), new Vector2(s, s), puffWisp[i] ? wispUv : puffUv, new Color32(255, 255, 255, a));
            }

            PuffQuads = puffs;
        }
    }
}
