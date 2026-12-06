namespace SnakeApple.Infrastructure.Save
{
    // When an interstitial may appear (only asked when the player leaves the win popup). Times are seconds since
    // the app started, so a fresh launch is also quiet for MinSecondsBetween.
    public sealed class InterstitialPacing
    {
        public const int FirstLevel = 6; // normal levels below this never show one
        public const int WinsBetween = 3;
        public const double MinSecondsBetween = 120;
        public const double QuietAfterRewarded = 180;

        private int wins;
        private double lastShown;
        private double lastRewarded = double.NegativeInfinity;

        public void RecordWin() => wins++;

        public void RecordShown(double now)
        {
            wins = 0;
            lastShown = now;
        }

        public void RecordRewarded(double now)
        {
            wins = 0;
            lastRewarded = now;
        }

        public bool IsDue(string mode, int level, double now)
        {
            if (mode == LevelProgressStore.NormalMode && level < FirstLevel) return false;
            return wins >= WinsBetween && now - lastShown >= MinSecondsBetween &&
                   now - lastRewarded >= QuietAfterRewarded;
        }
    }

    // When a stuck player is offered to skip the level for a rewarded ad.
    public sealed class SkipOffer
    {
        public const int LossesNeeded = 2;
        public const int RestartsNeeded = 3;

        private int losses;
        private int restarts;

        public void Reset() => losses = restarts = 0;
        public void RecordLoss() => losses++;
        public void RecordRestart() => restarts++;
        public bool IsEarned => losses >= LossesNeeded || restarts >= RestartsNeeded;
    }
}
