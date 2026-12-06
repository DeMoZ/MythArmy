using System.Collections.Generic;

namespace MythArmy
{
    public interface IProgressLog
    {
        IReadOnlyDictionary<string, ProgressEntry> Words { get; }
        IReadOnlyDictionary<string, ProgressEntry> Sentences { get; }
    }
}
