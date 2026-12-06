namespace MythArmy
{
    public class LocalPlayerInfo : IPlayerInfo
    {
        public bool IsGuest { get; set; }
        public string UiLanguage { get; set; } = "English";
        public string LearnLanguage { get; set; } = "Thai";
    }
}
