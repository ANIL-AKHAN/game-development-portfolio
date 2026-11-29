using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroDrift
{
    [Serializable]
    public sealed class MetroLevelProgress
    {
        public string LevelId;
        public bool Completed, Unlocked;
        public int Stars, BestScore;
    }
    public sealed class MetroSettlement
    {
        public bool Applied;
        public int RunChips, FirstClearReward, TotalReward;
    }
    [Serializable]
    public sealed partial class MetroProfileV2
    {
        public int Version = 2;
        public int Wallet, LegacyBest, EndlessBest;
        public float EndlessDistance;
        public long IssuedSequence, SettledSequence;
        public string MigratedLastRun = "", ActiveRunId = "";
        public List<MetroLevelProgress> Levels = new List<MetroLevelProgress>();
        public List<string> RewardClaims = new List<string>();

        [Serializable] sealed class Legacy { public int best, wallet; public string lastRun; }
        public static bool TryParse(string json, out MetroProfileV2 profile)
        {
            profile = null;
            if (string.IsNullOrWhiteSpace(json)) return false;
            try
            {
                var parsed = JsonUtility.FromJson<MetroProfileV2>(json);
                if (parsed == null || parsed.Version != 2 || parsed.Wallet < 0 || parsed.LegacyBest < 0 ||
                    parsed.EndlessBest < 0 || parsed.EndlessDistance < 0 || float.IsNaN(parsed.EndlessDistance) ||
                    float.IsInfinity(parsed.EndlessDistance) || parsed.IssuedSequence < 0 ||
                    parsed.SettledSequence < 0 || parsed.SettledSequence > parsed.IssuedSequence) return false;
                // A version field is mandatory. {} must not masquerade as a valid empty v2
                // and hide a recoverable backup or legacy balance.
                foreach (string field in new[] { "Version", "Wallet", "IssuedSequence", "SettledSequence", "Levels" })
                    if (json.IndexOf("\"" + field + "\"", StringComparison.Ordinal) < 0) return false;
                parsed.Normalize(); profile = parsed; return true;
            }
            catch (Exception) { return false; }
        }
        public static MetroProfileV2 FromJson(string current, string legacy)
        {
            if (TryParse(current, out var profile)) return profile;
            profile = new MetroProfileV2();
            if (!string.IsNullOrWhiteSpace(legacy))
            {
                try
                {
                    var old = JsonUtility.FromJson<Legacy>(legacy);
                    if (old != null && old.best >= 0 && old.wallet >= 0)
                    { profile.LegacyBest = old.best; profile.Wallet = old.wallet; profile.MigratedLastRun = old.lastRun ?? ""; }
                }
                catch (Exception) { /* Repository can retain the rejected source as a backup. */ }
            }
            profile.Normalize(); return profile;
        }
        public string ToJson() { Normalize(); return JsonUtility.ToJson(this, true); }
        public long BeginRun(string runId = null)
        {
            if (IssuedSequence == long.MaxValue) throw new InvalidOperationException("Run sequence exhausted.");
            ClearDailyReservation();IssuedSequence++; ActiveRunId = runId ?? ""; return IssuedSequence;
        }
        public MetroLevelProgress Level(int index)
        {
            Normalize(); string id = MetroProductCatalog.LevelId(index);
            return Levels.Find(level => level.LevelId == id);
        }
        public bool IsUnlocked(int index) => index >= 0 && index < MetroProductCatalog.CareerCount && Level(index).Unlocked;
        public MetroSettlement Settle(MetroRunSummary summary, long ticket)
        {
            var result = new MetroSettlement();
            if(summary!=null&&summary.Mode!=MetroMode.Legacy&&summary.Mode!=MetroMode.Career&&
                summary.Mode!=MetroMode.Endless&&summary.Mode!=MetroMode.Daily)return result;
            if (summary == null || string.IsNullOrEmpty(summary.RunId) || summary.EndReason == MetroEndReason.None ||
                summary.Chips < 0 || summary.Score < 0 || summary.Distance < 0 || float.IsNaN(summary.Distance) ||
                float.IsInfinity(summary.Distance) || ticket <= SettledSequence || ticket > IssuedSequence || ticket <= 0 ||
                summary.RunId == MigratedLastRun || (!string.IsNullOrEmpty(ActiveRunId) && ActiveRunId != summary.RunId)) return result;
            if (summary.Mode == MetroMode.Career && (summary.CareerIndex < 0 || summary.CareerIndex >= MetroProductCatalog.CareerCount ||
                summary.DefinitionId != MetroProductCatalog.LevelId(summary.CareerIndex) || !IsUnlocked(summary.CareerIndex))) return result;
            if (summary.Mode == MetroMode.Career && summary.Won && (!summary.GoalCompleted || summary.Stars < 1)) return result;
            if(DailyReservedTicket==ticket&&summary.Mode!=MetroMode.Daily)return result;
            if(summary.Mode==MetroMode.Daily&&!ValidDailySettlement(summary,ticket))return result;
            Normalize();
            int firstReward = 0;
            if (summary.Mode == MetroMode.Career)
            {
                var level = Level(summary.CareerIndex);
                level.BestScore = Math.Max(level.BestScore, summary.Score);
                if (summary.Won && summary.EndReason == MetroEndReason.Completed)
                {
                    level.Completed = true; level.Stars = Math.Max(level.Stars, Math.Min(3, summary.Stars));
                    string claim = "first-clear:" + level.LevelId;
                    if (!RewardClaims.Contains(claim))
                    { RewardClaims.Add(claim); firstReward = MetroProductCatalog.FirstClearReward(summary.CareerIndex); }
                    if (summary.CareerIndex + 1 < MetroProductCatalog.CareerCount) Level(summary.CareerIndex + 1).Unlocked = true;
                }
            }
            else if (summary.Mode == MetroMode.Endless)
            { EndlessBest = Math.Max(EndlessBest, summary.Score); EndlessDistance = Math.Max(EndlessDistance, summary.Distance); }
            else if(summary.Mode==MetroMode.Daily)RecordDailySettlement(summary,ticket);
            else LegacyBest = Math.Max(LegacyBest, summary.Score);
            int total = (int)Math.Min(int.MaxValue, (long)summary.Chips + firstReward);
            Wallet = (int)Math.Min(int.MaxValue, (long)Wallet + total);
            SettledSequence = ticket; ActiveRunId = "";
            OnSettledProgression(summary);
            result.Applied = true; result.RunChips = summary.Chips; result.FirstClearReward = firstReward; result.TotalReward = total;
            return result;
        }
        partial void NormalizeProgression();
        partial void OnSettledProgression(MetroRunSummary summary);
        void Normalize()
        {
            Levels = Levels ?? new List<MetroLevelProgress>();
            RewardClaims = RewardClaims ?? new List<string>();
            Levels.RemoveAll(level => level == null || string.IsNullOrEmpty(level.LevelId));
            for (int i = 0; i < MetroProductCatalog.CareerCount; i++)
            {
                string id = MetroProductCatalog.LevelId(i);
                var matches = Levels.FindAll(level => level.LevelId == id);
                MetroLevelProgress level;
                if (matches.Count == 0) { level = new MetroLevelProgress { LevelId = id }; Levels.Add(level); }
                else
                {
                    level = matches[0];
                    for (int j = 1; j < matches.Count; j++)
                    {
                        level.Completed |= matches[j].Completed; level.Unlocked |= matches[j].Unlocked;
                        level.Stars = Math.Max(level.Stars, matches[j].Stars); level.BestScore = Math.Max(level.BestScore, matches[j].BestScore);
                        Levels.Remove(matches[j]);
                    }
                }
                level.Stars = Math.Max(0, Math.Min(3, level.Stars)); level.BestScore = Math.Max(0, level.BestScore);
                if (i == 0 || (i > 0 && Levels.Exists(previous => previous.LevelId == MetroProductCatalog.LevelId(i - 1) && previous.Completed)))
                    level.Unlocked = true;
                if (level.Completed && !RewardClaims.Contains("first-clear:" + id)) RewardClaims.Add("first-clear:" + id);
            }
            NormalizeProgression();
            NormalizeCity();
            NormalizeWardrobe();
            NormalizeDaily();
            NormalizeMoveStyle();
        }
    }
}
