using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;

namespace MythArmy.Benchmarks
{
    public class StressBench : MonoBehaviour
    {
        const int WarmupFrames = 60;
        const int DefaultFrames = 600;

        [SerializeField] Material material;
        [SerializeField] MythArmyAtlasRects atlasRects;
        [SerializeField] int wave = 30;
        [SerializeField] int unitLevel = 20;

        PackedAtlas atlas;
        BattleRenderer renderer;
        BattleWorld world;
        BattleSettings battle;
        double[] simMs;
        double[] fillMs;
        long[] gcBytes;
        int frame;
        int sampleFrames = DefaultFrames;
        string outPath;
        int peakBodies;
        double lastSim;
        double lastFill;
        float lastFrame;
        bool done;
        BattleWorld probe;
        long probeStamp;
        float probeMaxAdvance;
        float probeTimeBefore;
        int longFrames;
        float longestFrame;
        float nextLog;

        void Start()
        {
            ReadArguments();
            battle = MythArmyConfig.DefaultBattle();
            battle.BaseHp = 1e9f;
            var levels = new int[8];
            for (int i = 0; i < levels.Length; i++)
            {
                levels[i] = unitLevel;
            }

            world = new BattleWorld(battle, MythArmyConfig.DefaultUnits(), MythArmyConfig.DefaultEnemies(),
                MythArmyConfig.DefaultWaves(), MythArmyConfig.DefaultMeta(), wave, levels, new int[8]);
            atlas = new PackedAtlas(atlasRects);
            renderer = new BattleRenderer(battle, atlas, material);
            renderer.Resize(Screen.width, Screen.height);
            renderer.SetMap(MythArmyConfig.DefaultMaps()[0]);
            simMs = new double[sampleFrames];
            fillMs = new double[sampleFrames];
            gcBytes = new long[sampleFrames];
            CreateProbe();
            probeStamp = Stopwatch.GetTimestamp();
            TopUp();
        }

        void Update()
        {
            if (done || world == null)
            {
                return;
            }

            TopUp();
            long gcBefore = GC.GetAllocatedBytesForCurrentThread();
            long t0 = Stopwatch.GetTimestamp();
            world.Step(battle.FixedStep);
            long t1 = Stopwatch.GetTimestamp();
            renderer.Render(world, Time.unscaledDeltaTime);
            long gcAfter = GC.GetAllocatedBytesForCurrentThread();
            lastSim = (t1 - t0) * 1000.0 / Stopwatch.Frequency;
            lastFill = renderer.LastFillMilliseconds;
            lastFrame = Time.unscaledDeltaTime * 1000f;
            long now = Stopwatch.GetTimestamp();
            float realDelta = (float)((now - probeStamp) / (double)Stopwatch.Frequency);
            probeStamp = now;
            probeTimeBefore = probe.Time;
            probe.Step(realDelta);
            probeMaxAdvance = Math.Max(probeMaxAdvance, probe.Time - probeTimeBefore);
            if (probe.Result != BattleResult.None)
            {
                CreateProbe();
            }
            if (frame >= WarmupFrames)
            {
                longestFrame = Math.Max(longestFrame, lastFrame);
                if (lastFrame > 50f)
                {
                    longFrames++;
                }
            }
            peakBodies = Math.Max(peakBodies, world.Units.Count + world.Enemies.Count);
            int sample = frame - WarmupFrames;
            if (sample >= 0 && sample < sampleFrames)
            {
                simMs[sample] = lastSim;
                fillMs[sample] = lastFill;
                gcBytes[sample] = gcAfter - gcBefore;
            }

            frame++;
            if (Time.unscaledTime >= nextLog)
            {
                nextLog = Time.unscaledTime + 3f;
                LogReadout();
            }

            if (outPath != null && sample >= sampleFrames - 1)
            {
                done = true;
                WriteReport();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.Exit(0);
#else
                Application.Quit();
#endif
            }
        }

        void LogReadout()
        {
            int n = Math.Min(Math.Max(frame - WarmupFrames, 0), sampleFrames);
            if (n < 1)
            {
                return;
            }

            UnityEngine.Debug.Log($"STRESS frames {frame} bodies {world.Units.Count + world.Enemies.Count} peak {peakBodies} frameMs {lastFrame:F1} longestMs {longestFrame:F1} longFrames {longFrames} probeTime {probe.Time:F2} probeSteps {probe.StepCount} probeMaxAdvance {probeMaxAdvance:F3}\nsim {Stat(simMs, n)}\nfill {Stat(fillMs, n)}");
        }

        void OnGUI()
        {
            if (renderer != null && renderer.Target != null)
            {
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), renderer.Target, ScaleMode.StretchToFill,
                    false);
            }

            if (world == null)
            {
                return;
            }

            var style = new GUIStyle(GUI.skin.label) { fontSize = 28 };
            style.normal.textColor = Color.white;
            GUI.Label(new Rect(10, 10, Screen.width - 20, 200),
                $"sim {lastSim:F2} ms   mesh fill {lastFill:F2} ms   frame {lastFrame:F1} ms   long {longFrames}\nunits {world.Units.Count}  enemies {world.Enemies.Count}  peak {peakBodies}",
                style);
        }

        void OnDestroy()
        {
            if (renderer != null)
            {
                renderer.Dispose();
            }
        }

        void CreateProbe()
        {
            probe = new BattleWorld(battle, MythArmyConfig.DefaultUnits(), MythArmyConfig.DefaultEnemies(),
                MythArmyConfig.DefaultWaves(), MythArmyConfig.DefaultMeta(), 1, new int[8], new int[8]);
        }

        void TopUp()
        {
            for (int i = 0; world.Units.Count < battle.MaxUnits; i++)
            {
                world.AddUnit((i + frame) % 8, 40f + (i * 7919 % 6000) * 0.01f);
            }

            for (int i = 0; world.Enemies.Count < battle.MaxEnemies; i++)
            {
                world.AddEnemy((i + frame) % 4, (i * 104729 % 4000) * 0.01f);
            }
        }

        void ReadArguments()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-stressOut")
                {
                    outPath = args[i + 1];
                }
                else if (args[i] == "-stressFrames" && int.TryParse(args[i + 1], out int n) && n > 0)
                {
                    sampleFrames = n;
                }
            }
        }

        void WriteReport()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"frames {sampleFrames} warmup {WarmupFrames} peakBodies {peakBodies}");
            sb.AppendLine($"sim_ms_per_fixed_step {Stat(simMs)}");
            sb.AppendLine($"mesh_fill_ms {Stat(fillMs)}");
            long max = 0;
            long sum = 0;
            for (int i = 0; i < gcBytes.Length; i++)
            {
                max = Math.Max(max, gcBytes[i]);
                sum += gcBytes[i];
            }

            sb.AppendLine($"long_frames_over_50ms {longFrames} longest_frame_ms {longestFrame:F1} probe_max_advance_s {probeMaxAdvance:F3}");
            sb.AppendLine($"gc_bytes_per_frame total {sum} max {max}");
            File.WriteAllText(outPath, sb.ToString());
        }

        static string Stat(double[] values, int count = -1)
        {
            var copy = count < 0 ? (double[])values.Clone() : new double[count];
            if (count >= 0)
            {
                Array.Copy(values, copy, count);
            }

            Array.Sort(copy);
            double sum = 0;
            for (int i = 0; i < copy.Length; i++)
            {
                sum += copy[i];
            }

            double p95 = copy[Math.Min(copy.Length - 1, (int)(copy.Length * 0.95))];
            return $"avg {sum / copy.Length:F3} p95 {p95:F3} max {copy[copy.Length - 1]:F3}";
        }
    }
}
