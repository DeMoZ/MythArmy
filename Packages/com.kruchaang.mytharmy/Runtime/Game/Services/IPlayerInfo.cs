namespace MythArmy
{
    public interface IPlayerInfo
    {
        bool IsGuest { get; }
        string UiLanguage { get; }
        string LearnLanguage { get; }
    }
}
