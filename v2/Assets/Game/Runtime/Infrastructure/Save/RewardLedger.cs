using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnakeApple.Infrastructure.Save
{
    // Rewarded-ad payout bookkeeping: an idempotent TryCommit per ad attempt. There is no daily limit.
    public static class RewardLedger
    {
        public const int RewardCoins = 50;
        private const int MaxRememberedAttempts = 100;
        private const string AttemptsKey = "profile.rewards.attempts";

        public static string NewAttemptId()
        {
            return Guid.NewGuid().ToString("N");
        }

        // Returns true only the first time an attempt id is committed.
        public static bool TryCommit(string attemptId)
        {
            if (string.IsNullOrEmpty(attemptId)) return false;
            var attempts = ReadStrings(AttemptsKey);
            if (attempts.Contains(attemptId)) return false;

            attempts.Add(attemptId);
            while (attempts.Count > MaxRememberedAttempts) attempts.RemoveAt(0);

            PlayerPrefs.SetString(AttemptsKey, string.Join(",", attempts));
            LocalProfileStore.Coins += RewardCoins;
            return true;
        }

        private static List<string> ReadStrings(string key)
        {
            var raw = PlayerPrefs.GetString(key, string.Empty);
            return string.IsNullOrEmpty(raw)
                ? new List<string>()
                : new List<string>(raw.Split(','));
        }
    }
}
