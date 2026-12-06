namespace MythArmy
{
    public struct AnswerResult
    {
        public bool IsCorrect;
        public QuestionKind Kind;

        public AnswerResult(bool isCorrect, QuestionKind kind)
        {
            IsCorrect = isCorrect;
            Kind = kind;
        }
    }
}
