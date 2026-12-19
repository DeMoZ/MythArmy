using System.Linq;
using NUnit.Framework;

namespace MythArmy.Tests
{
    public class HordeTests
    {
        const int Wisp = 0;
        const int Krasue = 1;
        const int Pop = 2;
        const int Pret = 3;
        const int Yak = 4;

        EnemySettings[] enemies;
        WaveSettings waves;

        [SetUp]
        public void SetUp()
        {
            enemies = MythArmyConfig.DefaultEnemies();
            waves = MythArmyConfig.DefaultWaves();
        }

        [Test]
        public void WavesOneAndTwoHaveOnlyWisps()
        {
            for (int wave = 1; wave <= 2; wave++)
            {
                Assert.IsTrue(Horde.Build(enemies, waves, wave).All(e => e.Kind == Wisp));
            }
        }

        [Test]
        public void BodyTotalFollowsTheFormula()
        {
            for (int wave = 1; wave <= 12; wave++)
            {
                var entries = Horde.Build(enemies, waves, wave);
                int bodies = entries.Where(e => e.Kind != Yak).Sum(e => e.Group);
                int expected = waves.BaseCount + waves.CountPerWave * (wave - 1);
                Assert.AreEqual(expected, bodies, $"wave {wave}");
                Assert.AreEqual(wave % waves.BossEvery == 0, entries.Any(e => e.Kind == Yak), $"wave {wave}");
            }
        }

        [Test]
        public void GroupsNeverExceedBodiesLeft()
        {
            for (int wave = 1; wave <= 12; wave++)
            {
                int left = waves.BaseCount + waves.CountPerWave * (wave - 1);
                foreach (var entry in Horde.Build(enemies, waves, wave).Where(e => e.Kind != Yak))
                {
                    Assert.LessOrEqual(entry.Group, left, $"wave {wave}");
                    Assert.GreaterOrEqual(entry.Group, 1);
                    left -= entry.Group;
                }

                Assert.AreEqual(0, left);
            }
        }

        [Test]
        public void WispGroupsHaveThreeBodies()
        {
            Assert.AreEqual(3, Horde.Build(enemies, waves, 1)[0].Group);
        }

        [Test]
        public void KindsAppearFromTheirWave()
        {
            Assert.IsFalse(Horde.Build(enemies, waves, 2).Any(e => e.Kind == Krasue));
            Assert.IsTrue(Horde.Build(enemies, waves, 3).Any(e => e.Kind == Krasue));
            Assert.IsFalse(Horde.Build(enemies, waves, 4).Any(e => e.Kind == Pop));
            Assert.IsTrue(Horde.Build(enemies, waves, 5).Any(e => e.Kind == Pop));
            Assert.IsFalse(Horde.Build(enemies, waves, 7).Any(e => e.Kind == Pret));
            Assert.IsTrue(Horde.Build(enemies, waves, 8).Any(e => e.Kind == Pret));
        }

        [Test]
        public void BossEndsWavesFiveAndTen()
        {
            Assert.AreEqual(Yak, Horde.Build(enemies, waves, 5).Last().Kind);
            Assert.AreEqual(Yak, Horde.Build(enemies, waves, 10).Last().Kind);
            Assert.AreEqual(1, Horde.Build(enemies, waves, 10).Count(e => e.Kind == Yak));
            Assert.IsFalse(Horde.Build(enemies, waves, 4).Any(e => e.Kind == Yak));
        }

        [Test]
        public void SameInputGivesSameSequence()
        {
            var a = Horde.Build(enemies, waves, 10);
            var b = Horde.Build(enemies, waves, 10);
            Assert.AreEqual(a.Length, b.Length);
            for (int i = 0; i < a.Length; i++)
            {
                Assert.AreEqual(a[i].Kind, b[i].Kind);
                Assert.AreEqual(a[i].Group, b[i].Group);
            }
        }
    }
}
