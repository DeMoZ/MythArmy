using System;
using System.Threading.Tasks;
using KruChaang.Games;

namespace MythArmy
{
    public class BackendSaveStore : ISaveStore
    {
        public const string DefaultGameId = "mytharmy";
        public const float DebounceSeconds = 10f;
        public const int MaxConflictRetries = 3;

        readonly BackendClient backend;
        readonly Func<float> clock;
        readonly string gameId;
        MythArmySave current = new MythArmySave();
        int revision;
        bool dirty;
        float dirtySince;
        bool flushing;
        bool abandoned;
        Task writeTask;

        public BackendSaveStore(BackendClient backend, Func<float> clock, string gameId = DefaultGameId)
        {
            this.backend = backend ?? throw new ArgumentNullException(nameof(backend));
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            this.gameId = string.IsNullOrEmpty(gameId) ? DefaultGameId : gameId;
        }

        public int Revision => revision;
        public bool IsDirty => dirty;
        public bool IsFlushing => flushing;

        public event Action<MythArmySave> Reloaded;

        public async Task LoadAsync()
        {
            var remote = await backend.GetSaveAsync(gameId);
            revision = remote.Revision;
            if (remote.Revision > 0 && MythArmySave.TryParse(remote.DataJson, out var parsed))
            {
                current = parsed;
            }
            else
            {
                current = new MythArmySave();
            }

            dirty = false;
        }

        public MythArmySave Load()
        {
            return MythArmySave.FromJson(current.ToJson());
        }

        public void Abandon()
        {
            abandoned = true;
            dirty = false;
        }

        public void MarkChanged(MythArmySave save)
        {
            if (abandoned)
            {
                return;
            }

            current = save ?? new MythArmySave();
            if (!dirty)
            {
                dirty = true;
                dirtySince = clock();
            }
        }

        public void Tick()
        {
            Tick(clock());
        }

        public void Tick(float now)
        {
            if (abandoned)
            {
                return;
            }

            if (dirty && (writeTask == null || writeTask.IsCompleted) && now - dirtySince >= DebounceSeconds)
            {
                var task = WriteLoopAsync(false);
                if (!task.IsCompleted)
                {
                    writeTask = task;
                }
            }
        }

        public void Flush()
        {
            if (abandoned)
            {
                return;
            }

            _ = FlushAsync();
        }

        public async Task FlushAsync()
        {
            if (abandoned)
            {
                return;
            }

            if (writeTask != null && !writeTask.IsCompleted)
            {
                flushing = true;
                try
                {
                    await writeTask;
                }
                finally
                {
                    flushing = false;
                }
            }

            if (abandoned)
            {
                return;
            }

            if (dirty && (writeTask == null || writeTask.IsCompleted))
            {
                var task = WriteLoopAsync(true);
                if (!task.IsCompleted)
                {
                    writeTask = task;
                }

                await task;
            }
        }

        async Task WriteLoopAsync(bool isFlush)
        {
            if (isFlush)
            {
                flushing = true;
            }

            try
            {
                var conflicts = 0;
                while (dirty && !abandoned)
                {
                    var snapshot = current;
                    var json = snapshot.ToJson();
                    dirty = false;
                    SaveResult result;
                    try
                    {
                        result = await backend.PutSaveAsync(gameId, revision, json);
                    }
                    catch (Exception)
                    {
                        if (!abandoned)
                        {
                            dirty = true;
                            dirtySince = clock();
                        }

                        break;
                    }

                    if (abandoned)
                    {
                        break;
                    }

                    if (result.Status == SaveStatus.Saved)
                    {
                        revision = result.Revision;
                        conflicts = 0;
                        continue;
                    }

                    var theirs = result.Current != null && MythArmySave.TryParse(result.Current.DataJson, out var parsed)
                        ? parsed
                        : new MythArmySave();
                    revision = result.Current?.Revision ?? result.Revision;
                    if (theirs.MergeRank > snapshot.MergeRank)
                    {
                        current = theirs;
                        dirty = false;
                        Reloaded?.Invoke(MythArmySave.FromJson(theirs.ToJson()));
                        break;
                    }

                    conflicts++;
                    dirty = true;
                    if (conflicts >= MaxConflictRetries)
                    {
                        dirtySince = clock();
                        break;
                    }
                }
            }
            finally
            {
                if (isFlush)
                {
                    flushing = false;
                }

                writeTask = null;
            }
        }
    }
}
