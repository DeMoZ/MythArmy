using System;
using System.Collections;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;

namespace MythArmy.Dev
{
    public class DevRenderCheck : MonoBehaviour
    {
        const int Frames = 600;
        string outPath;

        void Start()
        {
            var args = Environment.GetCommandLineArgs();
            var i = Array.IndexOf(args, "-renderOut");
            outPath = i >= 0 && i + 1 < args.Length ? args[i + 1] : "render";
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            var log = new StringBuilder();
            var bootstrap = FindFirstObjectByType<DevBootstrap>();
            for (var f = 0; f < 30; f++)
            {
                yield return null;
            }

            var game = bootstrap.Game;
            var c = game.Controller;
            for (var t = 0; t < 8; t++)
            {
                c.Save.Run.UnitLevels[t] = 4;
                c.World.SetUnit(t, 4, c.Save.Meta.Ranks[t]);
            }

            var renderer = game.Renderer;
            using (var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"))
            using (var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count"))
            using (var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"))
            {
                yield return null;
                var shots = 0;
                var afterShot = false;
                var gcAt = new long[Frames];
                var info = new int[Frames];
                long drawsMin = long.MaxValue, drawsMax = 0, batchesMax = 0, gcMax = 0, gcSum = 0, gcNonZero = 0;
                int bodiesMax = 0, projMax = 0, puffMax = 0, drawCallsRenderer = 0;
                var next = new[] { 60, 200, 350 };
                for (var f = 0; f < Frames; f++)
                {
                    if (c.Phase == RunPhase.Playing)
                    {
                        c.World.BaseHp = c.World.MaxBaseHp;
                    }
                    else if (c.Phase == RunPhase.Banner)
                    {
                        c.Tick(0.5f);
                    }

                    System.Threading.Thread.Sleep(100);
                    yield return null;
                    if (!afterShot)
                    {
                        gcAt[f] = gc.LastValue;
                        info[f] = c.Wave * 100000 + (int)c.Phase * 10000;
                    }

                    afterShot = false;
                    drawsMin = Math.Min(drawsMin, draws.LastValue);
                    drawsMax = Math.Max(drawsMax, draws.LastValue);
                    batchesMax = Math.Max(batchesMax, batches.LastValue);
                    gcMax = Math.Max(gcMax, gc.LastValue);
                    gcSum += gc.LastValue;
                    if (gc.LastValue > 0)
                    {
                        gcNonZero++;
                    }

                    bodiesMax = Math.Max(bodiesMax, renderer.BodyQuads);
                    projMax = Math.Max(projMax, renderer.ProjectileQuads);
                    puffMax = Math.Max(puffMax, renderer.PuffQuads);
                    drawCallsRenderer = renderer.DrawCalls;
                    if (shots < 3 && f >= next[shots] && (shots == 0 ? renderer.ProjectileQuads > 2 : shots == 1 ? renderer.PuffQuads > 2 : renderer.ProjectileQuads > 0 && renderer.PuffQuads > 0))
                    {
                        Shot(game, $"{outPath}.shot{shots}.png", log, renderer);
                        shots++;
                        afterShot = true;
                    }
                }

                long steadyMax = 0;
                var steady = 0;
                var steadyOver = 0;
                for (var f = 0; f < Frames; f++)
                {
                    var changed = f < 3 || info[f] / 100000 != info[f - 1] / 100000 || info[f] / 100000 != info[f - 2] / 100000 || info[f] / 100000 != info[f - 3] / 100000;
                    if (changed)
                    {
                        if (gcAt[f] > 300)
                        {
                            log.AppendLine($"transition frame {f} (wave/phase change) gc={gcAt[f]}");
                        }

                        continue;
                    }

                    steady++;
                    steadyMax = Math.Max(steadyMax, gcAt[f]);
                    if (gcAt[f] > 300)
                    {
                        steadyOver++;
                        log.AppendLine($"steady frame {f} gc={gcAt[f]}");
                    }
                }

                log.AppendLine($"steady frames={steady} steadyMax={steadyMax} steadyOver300={steadyOver}");
                log.AppendLine($"frames={Frames} draws(min/max)={drawsMin}/{drawsMax} batchesMax={batchesMax}");
                log.AppendLine($"gcPerFrame max={gcMax} sum={gcSum} framesWithAlloc={gcNonZero}");
                log.AppendLine($"renderer.DrawCalls={drawCallsRenderer} bodiesMax={bodiesMax} projectilesMax={projMax} puffsMax={puffMax} wave={c.Wave} dt={Time.unscaledDeltaTime} enemies={c.World.Enemies.Count} units={c.World.Units.Count} baseHp={c.World.BaseHp}");

                game.enabled = false;
                for (var f = 0; f < 5; f++)
                {
                    yield return null;
                }

                long offMin = long.MaxValue, offMax = 0, offBatches = 0, offGc = 0;
                for (var f = 0; f < 100; f++)
                {
                    yield return null;
                    offMin = Math.Min(offMin, draws.LastValue);
                    offMax = Math.Max(offMax, draws.LastValue);
                    offBatches = Math.Max(offBatches, batches.LastValue);
                    offGc = Math.Max(offGc, gc.LastValue);
                }

                log.AppendLine($"game disabled (no renderer, UI static): draws(min/max)={offMin}/{offMax} batchesMax={offBatches} gcMax={offGc}");

                var canvas = FindFirstObjectByType<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = Camera.main;
                canvas.planeDistance = 1f;
                for (var f = 0; f < 5; f++)
                {
                    yield return null;
                }

                long uiMin = long.MaxValue, uiMax = 0;
                for (var f = 0; f < 60; f++)
                {
                    yield return null;
                    uiMin = Math.Min(uiMin, draws.LastValue);
                    uiMax = Math.Max(uiMax, draws.LastValue);
                }

                log.AppendLine($"camera canvas, game disabled (UI only incl. field RawImage): draws(min/max)={uiMin}/{uiMax}");
                game.enabled = true;
                for (var f = 0; f < 5; f++)
                {
                    yield return null;
                }

                long allMin = long.MaxValue, allMax = 0, allBatches = 0;
                for (var f = 0; f < 120; f++)
                {
                    yield return null;
                    allMin = Math.Min(allMin, draws.LastValue);
                    allMax = Math.Max(allMax, draws.LastValue);
                    allBatches = Math.Max(allBatches, batches.LastValue);
                }

                log.AppendLine($"camera canvas, game running (renderer + UI): draws(min/max)={allMin}/{allMax} batchesMax={allBatches}");
            }

            File.WriteAllText($"{outPath}.txt", log.ToString());
            UnityEditor.EditorApplication.Exit(0);
        }

        void Shot(MythArmyGame game, string path, StringBuilder log, BattleRenderer renderer)
        {
            var rt = renderer.Target;
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var texture = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            RenderTexture.active = previous;
            Destroy(texture);
            log.AppendLine($"shot {path}: bodies={renderer.BodyQuads} projectiles={renderer.ProjectileQuads} puffs={renderer.PuffQuads} {rt.width}x{rt.height}");
        }
    }
}
