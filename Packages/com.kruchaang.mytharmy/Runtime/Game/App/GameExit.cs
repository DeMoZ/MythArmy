using System;

namespace MythArmy
{
    public class GameExit
    {
        public const float WaitSeconds = 1.5f;

        readonly ISaveStore save;
        readonly Action<string> exit;
        readonly Action flushProgress;
        readonly Func<bool> isFlushingProgress;
        Action pending;
        float waited;
        bool exited;

        public GameExit(ISaveStore save, Action<string> exit, Action flushProgress = null, Func<bool> isFlushingProgress = null)
        {
            this.save = save;
            this.exit = exit;
            this.flushProgress = flushProgress;
            this.isFlushingProgress = isFlushingProgress;
        }

        public bool Pending => pending != null;

        bool IsStillFlushing => save.IsFlushing || (isFlushingProgress != null && isFlushingProgress());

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
            flushProgress?.Invoke();
            if (!IsStillFlushing)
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
            if (!IsStillFlushing || waited >= WaitSeconds)
            {
                var then = pending;
                pending = null;
                then();
            }
        }
    }
}
