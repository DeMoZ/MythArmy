using System.Collections.Generic;

namespace MythArmy
{
    public static class MythArmyTexts
    {
        public const string Title = "MythArmy.Title";
        public const string CardDescription = "MythArmy.Card.Description";
        public const string Wave = "MythArmy.Wave";
        public const string EnemiesLeft = "MythArmy.EnemiesLeft";
        public const string Army = "MythArmy.Army";
        public const string UnitsPerSecond = "MythArmy.UnitsPerSecond";
        public const string Damage = "MythArmy.Damage";
        public const string UnitLevel = "MythArmy.UnitLevel";
        public const string ButtonAnswer = "MythArmy.Button.Answer";
        public const string ButtonCancel = "MythArmy.Button.Cancel";
        public const string ButtonBack = "MythArmy.Button.Back";
        public const string LockedPreviousLevel = "MythArmy.Locked.PreviousLevel";
        public const string LockedCap = "MythArmy.Locked.Cap";
        public const string LockedNeedsWords = "MythArmy.Locked.NeedsWords";
        public const string LockedNeedsSentences = "MythArmy.Locked.NeedsSentences";
        public const string LockedUnsupported = "MythArmy.Locked.Unsupported";
        public const string LockedNoContent = "MythArmy.Locked.NoContent";
        public const string WaveCleared = "MythArmy.WaveCleared";
        public const string FellTitle = "MythArmy.Fell.Title";
        public const string FellRetry = "MythArmy.Fell.Retry";
        public const string StartOver = "MythArmy.StartOver";
        public const string StartOverPoints = "MythArmy.StartOver.Points";
        public const string StartOverConfirm = "MythArmy.StartOver.Confirm";
        public const string PaywallTitle = "MythArmy.Paywall.Title";
        public const string PaywallText = "MythArmy.Paywall.Text";
        public const string PaywallUnlock = "MythArmy.Paywall.Unlock";
        public const string PaywallComingSoon = "MythArmy.Paywall.ComingSoon";
        public const string PaywallSignIn = "MythArmy.Paywall.SignIn";
        public const string PaywallSignInHint = "MythArmy.Paywall.SignInHint";
        public const string PaywallKeep = "MythArmy.Paywall.Keep";
        public const string PaywallCancelled = "MythArmy.Paywall.Cancelled";
        public const string PaywallFailed = "MythArmy.Paywall.Failed";
        public const string Unlocked = "MythArmy.Unlocked";
        public const string CampTitle = "MythArmy.Camp.Title";
        public const string CampPoints = "MythArmy.Camp.Points";
        public const string CampRank = "MythArmy.Camp.Rank";
        public const string CampUpgrade = "MythArmy.Camp.Upgrade";
        public const string CampMax = "MythArmy.Camp.Max";
        public const string Achievements = "MythArmy.Achievements";
        public const string AchievementToast = "MythArmy.Achievement.Toast";
        public const string AchievementDone = "MythArmy.Achievement.Done";
        public const string QuestionLoading = "MythArmy.Question.Loading";
        public const string QuestionCheck = "MythArmy.Question.Check";
        public const string QuestionContinue = "MythArmy.Question.Continue";
        public const string QuestionRight = "MythArmy.Question.Right";
        public const string QuestionWrong = "MythArmy.Question.Wrong";
        public const string QuestionAnswer = "MythArmy.Question.Answer";
        public const string PaywallUnlockPlain = "MythArmy.Paywall.UnlockPlain";
        public const string Exit = "MythArmy.Exit";
        public const string SignOut = "MythArmy.SignOut";
        public const string AppLoading = "MythArmy.App.Loading";
        public const string AppWaitingHost = "MythArmy.App.WaitingHost";
        public const string AppNoHostTitle = "MythArmy.App.NoHost.Title";
        public const string AppNoHostText = "MythArmy.App.NoHost.Text";
        public const string AppLoginTitle = "MythArmy.App.Login.Title";
        public const string AppLoginGoogle = "MythArmy.App.Login.Google";
        public const string AppLoginGuest = "MythArmy.App.Login.Guest";
        public const string AppLoginGuestHint = "MythArmy.App.Login.GuestHint";
        public const string AppPreview = "MythArmy.App.Preview";
        public const string AppError = "MythArmy.App.Error";
        public const string AppRetry = "MythArmy.App.Retry";
        public const string KindTranslateWord = "MythArmy.Question.Kind.TranslateWord";
        public const string KindFindThai = "MythArmy.Question.Kind.FindThai";
        public const string KindListenChoose = "MythArmy.Question.Kind.ListenChoose";
        public const string KindPlaceWords = "MythArmy.Question.Kind.PlaceWords";
        public const string KindListenPlace = "MythArmy.Question.Kind.ListenPlace";

        static readonly Dictionary<string, string> Fallbacks = new Dictionary<string, string>
        {
            { "MythArmy.Title", "Myth Army" },
            { "MythArmy.Card.Description", "Answer questions, grow your army" },
            { "MythArmy.Wave", "Wave {0}" },
            { "MythArmy.EnemiesLeft", "{0} left" },
            { "MythArmy.Army", "Army" },
            { "MythArmy.UnitsPerSecond", "{0} units/s" },
            { "MythArmy.Damage", "Dmg {0}" },
            { "MythArmy.UnitLevel", "Lv. {0}" },
            { "MythArmy.Button.Answer", "Answer" },
            { "MythArmy.Task.T1", "Translate the word" },
            { "MythArmy.Task.T2", "Find the Thai word" },
            { "MythArmy.Task.T3", "Listen and choose" },
            { "MythArmy.Task.T4", "Place 2 words" },
            { "MythArmy.Task.T5", "Place 3 words" },
            { "MythArmy.Task.T6", "3 words, Thai script only" },
            { "MythArmy.Task.T7", "4 words, Thai script only" },
            { "MythArmy.Task.T8", "Listen and place 4 words" },
            { "MythArmy.Locked.PreviousLevel", "Reach level {0} with the {1}" },
            { "MythArmy.Locked.Cap", "Unlock the full version to grow further" },
            { "MythArmy.WaveCleared", "Wave {0} cleared!" },
            { "MythArmy.Fell.Title", "The school fell" },
            { "MythArmy.Fell.Retry", "Try again" },
            { "MythArmy.StartOver", "Start over" },
            { "MythArmy.StartOver.Points", "Start over (+{0} points)" },
            { "MythArmy.StartOver.Confirm", "Start a new run? Your units go back to the start; you get {0} points and keep all ranks." },
            { "MythArmy.Paywall.Title", "Your army reached 100 levels" },
            { "MythArmy.Paywall.Text", "Unlock the full version once to grow without a limit, or start over and come back stronger." },
            { "MythArmy.Paywall.Unlock", "Unlock forever — {0}" },
            { "MythArmy.Paywall.ComingSoon", "Coming soon" },
            { "MythArmy.Paywall.SignIn", "Sign in to unlock — {0}" },
            { "MythArmy.Paywall.SignInHint", "The purchase is kept on your account on every device" },
            { "MythArmy.Paywall.Keep", "Keep fighting" },
            { "MythArmy.Unlocked", "Full version unlocked!" },
            { "MythArmy.Camp.Title", "Camp" },
            { "MythArmy.Camp.Points", "{0} points" },
            { "MythArmy.Camp.Rank", "Rank {0}" },
            { "MythArmy.Camp.Upgrade", "Upgrade ({0})" },
            { "MythArmy.Camp.Max", "Max" },
            { "MythArmy.Achievements", "Achievements" },
            { "MythArmy.Achievement.Toast", "{0}: +{1} points" },
            { "MythArmy.Ach.wave_1", "First wave" },
            { "MythArmy.Ach.wave_10", "Ten waves" },
            { "MythArmy.Ach.wave_25", "Wave 25" },
            { "MythArmy.Ach.wave_50", "Wave 50" },
            { "MythArmy.Ach.first_boss", "Yak defeated" },
            { "MythArmy.Ach.first_star", "First star" },
            { "MythArmy.Ach.full_army", "Full army" },
            { "MythArmy.Ach.streak_20", "20 in a row" },
            { "MythArmy.Ach.answers_100", "100 right answers" },
            { "MythArmy.Ach.answers_500", "500 right answers" },
            { "MythArmy.Ach.sentences_50", "50 sentences" },
            { "MythArmy.Ach.first_restart", "A new beginning" },
            { "MythArmy.Unit.Guard", "Guard" },
            { "MythArmy.Unit.Archer", "Archer" },
            { "MythArmy.Unit.TwinBlades", "Twin Blades" },
            { "MythArmy.Unit.SpearThrower", "Spear Thrower" },
            { "MythArmy.Unit.NetCaster", "Net Caster" },
            { "MythArmy.Unit.BlowgunHunter", "Blowgun Hunter" },
            { "MythArmy.Unit.WarDrummer", "War Drummer" },
            { "MythArmy.Unit.Rocketeer", "Rocketeer" },
            { "MythArmy.Locked.NeedsWords", "Learn a few words first" },
            { "MythArmy.Locked.NeedsSentences", "Learn sentences of {0} or more words" },
            { "MythArmy.Locked.Unsupported", "Not available yet" },
            { "MythArmy.Locked.NoContent", "Questions are not available right now" },
            { "MythArmy.Paywall.Cancelled", "Purchase cancelled" },
            { "MythArmy.Paywall.Failed", "Purchase failed, try again later" },
            { "MythArmy.Button.Cancel", "Cancel" },
            { "MythArmy.Button.Back", "Back" },
            { "MythArmy.Achievement.Done", "Done" },
            { "MythArmy.Question.Loading", "Preparing a question…" },
            { "MythArmy.Question.Check", "Check" },
            { "MythArmy.Question.Continue", "Continue" },
            { "MythArmy.Question.Right", "Right!" },
            { "MythArmy.Question.Wrong", "Not quite" },
            { "MythArmy.Question.Answer", "Answer: {0}" },
            { "MythArmy.Paywall.UnlockPlain", "Unlock forever" },
            { "MythArmy.Exit", "Exit" },
            { "MythArmy.SignOut", "Sign out" },
            { "MythArmy.App.Loading", "Loading…" },
            { "MythArmy.App.WaitingHost", "Connecting to KruChaang…" },
            { "MythArmy.App.NoHost.Title", "KruChaang did not answer" },
            { "MythArmy.App.NoHost.Text", "Open Myth Army from the KruChaang app, or sign in here." },
            { "MythArmy.App.Login.Title", "Sign in to play" },
            { "MythArmy.App.Login.Google", "Continue with Google" },
            { "MythArmy.App.Login.Guest", "Play as guest" },
            { "MythArmy.App.Login.GuestHint", "A guest is kept only in this browser" },
            { "MythArmy.App.Preview", "Preview (dev)" },
            { "MythArmy.App.Error", "Could not connect. Check the internet and try again." },
            { "MythArmy.App.Retry", "Try again" },
            { "MythArmy.Question.Kind.TranslateWord", "Translate the word" },
            { "MythArmy.Question.Kind.FindThai", "Find the Thai word" },
            { "MythArmy.Question.Kind.ListenChoose", "Listen and choose" },
            { "MythArmy.Question.Kind.PlaceWords", "Place {0} words" },
            { "MythArmy.Question.Kind.ListenPlace", "Listen and place the words" }
        };

        public static string TaskKey(int tier)
        {
            return $"MythArmy.Task.T{tier + 1}";
        }

        public static string AchievementKey(string id)
        {
            return $"MythArmy.Ach.{id}";
        }

        public static string UnitKey(string unitName)
        {
            return $"MythArmy.Unit.{unitName.Replace(" ", string.Empty)}";
        }

        public static string Get(IGameTexts loc, string key)
        {
            return loc.Get(key, Fallbacks.TryGetValue(key, out var fallback) ? fallback : key);
        }

        public static string Format(IGameTexts loc, string key, object a)
        {
            return string.Format(Get(loc, key), a);
        }

        public static string Format(IGameTexts loc, string key, object a, object b)
        {
            return string.Format(Get(loc, key), a, b);
        }

        public static string UnitName(IGameTexts loc, UnitSettings unit)
        {
            return loc.Get(UnitKey(unit.Name), unit.Name);
        }
    }
}
