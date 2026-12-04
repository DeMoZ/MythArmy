using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace MythArmy.Game.Tests
{
    public class QuadBatchTests
    {
        static readonly Rect Uv = new Rect(0.25f, 0.25f, 0.25f, 0.25f);
        static readonly Color32 Tint = new Color32(255, 200, 100, 255);

        static void Fill(QuadBatch batch, int count)
        {
            batch.Begin();
            for (int i = 0; i < count; i++)
            {
                batch.Add(new Vector2(i, i * 0.5f), new Vector2(2f, 3f), Uv, Tint);
            }
        }

        [Test]
        public void ThreeThousandSixHundredQuadsFillAndUploadWithoutGcAllocationAfterTheFirstFrame()
        {
            var bounds = new Bounds(Vector3.zero, new Vector3(5000f, 5000f, 10f));
            var batch = new QuadBatch(3600, bounds);
            var mesh = new Mesh();
            try
            {
                Fill(batch, 3600);
                batch.Upload(mesh);
                Assert.AreEqual(3600, batch.Count);
                Assert.AreEqual(14400, mesh.vertexCount);
                Assert.AreEqual(3600 * 6, (int)mesh.GetIndexCount(0));
                Assert.That(() =>
                {
                    Fill(batch, 3600);
                    batch.Upload(mesh);
                }, Is.Not.AllocatingGCMemory());
                Assert.AreEqual(bounds.size, mesh.bounds.size);
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void UnusedQuadsAreLeftOutOfTheSubMesh()
        {
            var batch = new QuadBatch(100, new Bounds(Vector3.zero, Vector3.one * 100f));
            var mesh = new Mesh();
            try
            {
                Fill(batch, 100);
                batch.Upload(mesh);
                Fill(batch, 7);
                batch.Upload(mesh);
                Assert.AreEqual(42, (int)mesh.GetIndexCount(0));
                Fill(batch, 0);
                batch.Upload(mesh);
                Assert.AreEqual(0, (int)mesh.GetIndexCount(0));
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void AddRefusesQuadsPastTheCapacity()
        {
            var batch = new QuadBatch(2, new Bounds(Vector3.zero, Vector3.one));
            batch.Begin();
            Assert.IsTrue(batch.Add(Vector2.zero, Vector2.one, Uv, Tint));
            Assert.IsTrue(batch.Add(Vector2.zero, Vector2.one, Uv, Tint));
            Assert.IsFalse(batch.Add(Vector2.zero, Vector2.one, Uv, Tint));
            Assert.AreEqual(2, batch.Count);
        }

        [Test]
        public void AddRotatedTurnsTheSpriteUpToTheDirection()
        {
            var batch = new QuadBatch(1, new Bounds(Vector3.zero, Vector3.one * 100f));
            var mesh = new Mesh();
            try
            {
                batch.Begin();
                Assert.IsTrue(batch.AddRotated(Vector2.zero, new Vector2(2f, 4f), Vector2.right, Uv, Tint));
                batch.Upload(mesh);
                var vertices = mesh.vertices;
                var uvs = mesh.uv;
                int top = System.Array.FindIndex(uvs, uv => Mathf.Approximately(uv.y, Uv.yMax) && Mathf.Approximately(uv.x, Uv.xMin));
                Assert.AreEqual(2f, vertices[top].x, 1e-4f);
                Assert.AreEqual(1f, vertices[top].y, 1e-4f);
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }
    }
}
