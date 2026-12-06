using System;

namespace MythArmy
{
    public interface IGameTexts
    {
        string Get(string key, string fallback);
        event Action Changed;
    }
}
