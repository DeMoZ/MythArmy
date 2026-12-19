using NUnit.Framework;
using UnityEngine;

namespace MythArmy.Tests
{
    public class LaneMapTests
    {
        static LaneMap EqualL()
        {
            return new LaneMap(new[] { new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0f) });
        }

        static void AssertPoint(Vector2 expected, Vector2 actual)
        {
            Assert.AreEqual(expected.x, actual.x, 1e-5f);
            Assert.AreEqual(expected.y, actual.y, 1e-5f);
        }

        [Test]
        public void EndsAndClamp()
        {
            var map = EqualL();
            AssertPoint(new Vector2(0f, 1f), map.PointAt(0f));
            AssertPoint(new Vector2(1f, 0f), map.PointAt(1f));
            AssertPoint(new Vector2(0f, 1f), map.PointAt(-3f));
            AssertPoint(new Vector2(1f, 0f), map.PointAt(7f));
        }

        [Test]
        public void CornerOfEqualL()
        {
            AssertPoint(new Vector2(0f, 0f), EqualL().PointAt(0.5f));
            AssertPoint(new Vector2(0f, 0.5f), EqualL().PointAt(0.25f));
            AssertPoint(new Vector2(0.5f, 0f), EqualL().PointAt(0.75f));
        }

        [Test]
        public void FirstSegmentDirection()
        {
            AssertPoint(new Vector2(0f, -1f), EqualL().DirectionAt(0f));
            AssertPoint(new Vector2(0f, -1f), EqualL().DirectionAt(-1f));
            AssertPoint(new Vector2(1f, 0f), EqualL().DirectionAt(0.75f));
            AssertPoint(new Vector2(1f, 0f), EqualL().DirectionAt(1f));
        }

        [Test]
        public void DefaultMapsRunFromTopToSchool()
        {
            var maps = MythArmyConfig.DefaultMaps();
            Assert.AreEqual(3, maps.Length);
            foreach (var settings in maps)
            {
                var map = new LaneMap(settings);
                Assert.AreEqual(1f, map.PointAt(0f).y, 1e-5f, settings.Name);
                AssertPoint(new Vector2(0.5f, 0.08f), map.PointAt(1f));
            }
        }
    }
}
