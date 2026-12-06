namespace MythArmy
{
    public enum QuestionAvailabilityState
    {
        Available,
        NeedsPlayedWords,
        NeedsPlayedSentences,
        Unsupported,
        NoContent
    }

    public struct QuestionAvailability
    {
        public QuestionAvailabilityState State;
        public int MinWords;

        public QuestionAvailability(QuestionAvailabilityState state, int minWords = 0)
        {
            State = state;
            MinWords = minWords;
        }

        public bool IsAvailable => State == QuestionAvailabilityState.Available;
    }
}
