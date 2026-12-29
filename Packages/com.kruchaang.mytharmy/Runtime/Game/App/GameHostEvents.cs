using System;

namespace MythArmy
{
    public class GameHostEvents
    {
        readonly IHostLink link;
        readonly ISaveStore save;
        readonly Action store;
        readonly Action<bool> setPaused;
        readonly Action<string> requestExit;
        readonly Action flushProgress;

        public GameHostEvents(IHostLink link, ISaveStore save, Action store, Action<bool> setPaused, Action<string> requestExit,
            Action flushProgress = null)
        {
            this.link = link;
            this.save = save;
            this.store = store;
            this.setPaused = setPaused;
            this.requestExit = requestExit;
            this.flushProgress = flushProgress;
            link.Paused += OnPaused;
            link.Resumed += OnResumed;
            link.BackRequested += OnBack;
        }

        public void Dispose()
        {
            link.Paused -= OnPaused;
            link.Resumed -= OnResumed;
            link.BackRequested -= OnBack;
        }

        void OnPaused()
        {
            setPaused(true);
            store();
            save.Flush();
            flushProgress?.Invoke();
        }

        void OnResumed()
        {
            setPaused(false);
        }

        void OnBack()
        {
            requestExit("back");
        }
    }
}
