using System;

namespace MythArmy
{
    public class GameExit
    {
        public const float WaitSeconds = 1.5f;

        readonly ISaveStore save;
        readonly Action<string> exit;
        string reason;
        float waited;

        public GameExit(ISaveStore save, Action<string> exit)
        {
            this.save = save;
            this.exit = exit;
        }

        public bool Pending { get; private set; }

        public void Request(string reason)
        {
            if (Pending)
            {
                return;
            }

            save.Flush();
            if (!save.IsFlushing)
            {
                exit(reason);
                return;
            }

            this.reason = reason;
            waited = 0f;
            Pending = true;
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
                Pending = false;
                exit(reason);
            }
        }
    }
}
