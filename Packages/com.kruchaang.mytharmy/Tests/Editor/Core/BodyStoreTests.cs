using NUnit.Framework;

namespace MythArmy.Core.Tests
{
    public class BodyStoreTests
    {
        [Test]
        public void AddFillsUpToTheCapAndFailsBeyond()
        {
            var s = new BodyStore(3, 1, new IdCounter());
            Assert.AreEqual(0, s.Add(0, 1f, 10f, 2f));
            Assert.AreEqual(1, s.Add(0, 2f, 10f, 2f));
            Assert.AreEqual(2, s.Add(0, 3f, 10f, 2f));
            Assert.AreEqual(-1, s.Add(0, 4f, 10f, 2f));
            Assert.AreEqual(3, s.Count);
        }

        [Test]
        public void SwapRemoveKeepsEveryOtherBodyData()
        {
            var s = new BodyStore(5, 2, new IdCounter());
            for (int i = 0; i < 5; i++)
            {
                s.Add(i % 2, 10f * i, 100f + i, 1f + i);
            }

            s.Remove(1);
            Assert.AreEqual(4, s.Count);
            int[] ids = { 1, 5, 3, 4 };
            float[] pos = { 0f, 40f, 20f, 30f };
            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(ids[i], s.Id[i]);
                Assert.AreEqual(pos[i], s.Pos[i]);
                Assert.AreEqual(100f + (ids[i] - 1), s.Hp[i]);
                Assert.AreEqual(1f + (ids[i] - 1), s.Damage[i]);
                Assert.AreEqual((ids[i] - 1) % 2, s.Kind[i]);
            }

            Assert.AreEqual(3, s.KindCount[0]);
            Assert.AreEqual(1, s.KindCount[1]);
        }

        [Test]
        public void RemovingTheLastBodyWorks()
        {
            var s = new BodyStore(3, 1, new IdCounter());
            s.Add(0, 1f, 1f, 1f);
            s.Add(0, 2f, 1f, 1f);
            s.Remove(1);
            Assert.AreEqual(1, s.Count);
            Assert.AreEqual(1, s.Id[0]);
        }

        [Test]
        public void IdsNeverRepeatAndAreSharedBetweenStores()
        {
            var counter = new IdCounter();
            var a = new BodyStore(4, 1, counter);
            var b = new BodyStore(4, 1, counter);
            a.Add(0, 0f, 1f, 1f);
            b.Add(0, 0f, 1f, 1f);
            a.Add(0, 0f, 1f, 1f);
            Assert.AreEqual(1, a.Id[0]);
            Assert.AreEqual(2, b.Id[0]);
            Assert.AreEqual(3, a.Id[1]);
            a.Remove(0);
            a.Add(0, 0f, 1f, 1f);
            Assert.AreEqual(4, a.Id[1]);
            Assert.AreEqual(-1, a.IndexOfId(1));
        }

        [Test]
        public void OrderStaysAPermutationAfterRemovals()
        {
            var s = new BodyStore(8, 1, new IdCounter());
            for (int i = 0; i < 8; i++)
            {
                s.Add(0, i, 1f, 1f);
            }

            s.Remove(3);
            s.Remove(0);
            s.Remove(5);
            var seen = new bool[s.Count];
            for (int k = 0; k < s.Count; k++)
            {
                Assert.IsFalse(seen[s.Order[k]]);
                seen[s.Order[k]] = true;
            }
        }
    }
}
