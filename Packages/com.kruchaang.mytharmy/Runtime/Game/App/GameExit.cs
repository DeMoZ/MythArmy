using System;

namespace MythArmy
{
    public class GameExit
    {
        public const float WaitSeconds = 1.5f;

        readonly ISaveStore save;
        readonly Action<string> exit;
        Action pending;
        float waited;
        bool exited;

        public GameExit(ISaveStore save, Action<string> exit)
        {
            this.save = save;
            this.exit = exit;
        }

        public bool Pending => pending != null;

        public void Request(string reason)
        {
            if (exited)
            {
                return;
            }

            Action doExit = () =>
            {
                if (!exited)
                {
                    exited = true;
                    exit(reason);
                }
            };
            if (Pending)
            {
                pending += doExit;
                return;
            }

            FlushThen(doExit);
        }

        public void FlushThen(Action then)
        {
            if (Pending)
            {
                return;
            }

            save.Flush();
            if (!save.IsFlushing)
            {
                then();
                return;
            }

            pending = then;
            waited = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (!Pending)
            {
                return;
            }

            waited += deltaTime;
            if (!save.IsFlushing || waited >= WaitSeconds)
            {
                var then = pending;
                pending = null;
                then();
            }
        }
    }
}
