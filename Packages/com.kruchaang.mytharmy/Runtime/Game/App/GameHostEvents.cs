using System;

namespace MythArmy
{
    public class GameHostEvents
    {
        readonly IHostLink link;
        readonly ISaveStore save;
        readonly Action<bool> setPaused;
        readonly Action<string> requestExit;

        public GameHostEvents(IHostLink link, ISaveStore save, Action<bool> setPaused, Action<string> requestExit)
        {
            this.link = link;
            this.save = save;
            this.setPaused = setPaused;
            this.requestExit = requestExit;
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
            save.Flush();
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
