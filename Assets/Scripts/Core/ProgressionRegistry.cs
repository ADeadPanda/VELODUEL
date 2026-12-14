using System;
using System.Collections.Generic;
using UnityEngine;

namespace LowFiArena
{
    [Serializable]
    public struct NemesisRecord
    {
        public string uuid;
        public string lastCallsign;
        public int wins;
        public int losses;
    }

    [Serializable]
    internal class NemesisWrapper
    {
        public List<NemesisRecord> records = new List<NemesisRecord>();
    }

    public struct CosmeticOption
    {
        public string name;
        public Color color;
        public string unlockHint;
        public int reqKills;
        public int reqWins;
        public int reqHeadshots;
        public int reqAirshots;
        public int reqParries;
        public float reqUps;
    }

    /// <summary>
    /// Handles UUID-based ELO skill rating, rank tiers, win streaks, head-to-head Nemesis history,
    /// and stat-gated Visor & Speed-Trail cosmetic unlocks.
    /// </summary>
    public static class ProgressionRegistry
    {
        private const string EloKey = "LowFi_Elo";
        private const string StreakKey = "LowFi_WinStreak";
        private const string BestStreakKey = "LowFi_BestStreak";
        private const string VisorKey = "LowFi_CosmeticVisor";
        private const string TrailKey = "LowFi_CosmeticTrail";
        private const string NemesisKey = "LowFi_NemesisJson";

        public static readonly CosmeticOption[] VisorOptions =
        {
            new CosmeticOption { name = "AMBER STD", color = new Color(1f, 0.90f, 0.20f), unlockHint = "Starter" },
            new CosmeticOption { name = "CYBER CYAN", color = new Color(0.20f, 0.96f, 1f), unlockHint = "5 Kills", reqKills = 5 },
            new CosmeticOption { name = "CRIMSON EYE", color = new Color(1f, 0.24f, 0.30f), unlockHint = "5 Headshots", reqHeadshots = 5 },
            new CosmeticOption { name = "PARRY JADE", color = new Color(0.24f, 1f, 0.56f), unlockHint = "3 Parries", reqParries = 3 },
            new CosmeticOption { name = "PLASMA VIOLET", color = new Color(0.76f, 0.32f, 1f), unlockHint = "2 Airshots", reqAirshots = 2 },
            new CosmeticOption { name = "APEX PRISM", color = new Color(0.98f, 0.99f, 1f), unlockHint = "8 Wins", reqWins = 8 }
        };

        public static readonly CosmeticOption[] TrailOptions =
        {
            new CosmeticOption { name = "DEFAULT", color = new Color(0.30f, 0.88f, 1f, 0.78f), unlockHint = "Starter" },
            new CosmeticOption { name = "NITRO CYAN", color = new Color(0.18f, 1f, 1f, 0.85f), unlockHint = "450 u/s Peak", reqUps = 450f },
            new CosmeticOption { name = "SOLAR GOLD", color = new Color(1f, 0.85f, 0.18f, 0.85f), unlockHint = "4 Wins", reqWins = 4 },
            new CosmeticOption { name = "VENOM GREEN", color = new Color(0.26f, 1f, 0.42f, 0.85f), unlockHint = "12 Kills", reqKills = 12 },
            new CosmeticOption { name = "PHANTOM ROSE", color = new Color(1f, 0.28f, 0.86f, 0.85f), unlockHint = "3 Airshots", reqAirshots = 3 }
        };

        private static List<NemesisRecord> _nemesisList;

        public static int Elo => PlayerPrefs.GetInt(EloKey, 1000);
        public static int WinStreak => PlayerPrefs.GetInt(StreakKey, 0);
        public static int BestStreak => PlayerPrefs.GetInt(BestStreakKey, 0);

        public static int SelectedVisorIdx
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(VisorKey, 0), 0, VisorOptions.Length - 1);
            set { PlayerPrefs.SetInt(VisorKey, Mathf.Clamp(value, 0, VisorOptions.Length - 1)); PlayerPrefs.Save(); }
        }

        public static int SelectedTrailIdx
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(TrailKey, 0), 0, TrailOptions.Length - 1);
            set { PlayerPrefs.SetInt(TrailKey, Mathf.Clamp(value, 0, TrailOptions.Length - 1)); PlayerPrefs.Save(); }
        }

        public static string GetRankTier(int elo)
        {
            if (elo >= 1500) return "APEX";
            if (elo >= 1300) return "CYBER";
            if (elo >= 1125) return "GOLD";
            if (elo >= 950) return "SILVER";
            return "BRONZE";
        }

        public static Color GetRankColor(int elo)
        {
            if (elo >= 1500) return new Color(1f, 0.35f, 0.88f);
            if (elo >= 1300) return new Color(0.22f, 0.96f, 1f);
            if (elo >= 1125) return new Color(1f, 0.84f, 0.22f);
            if (elo >= 950) return new Color(0.80f, 0.86f, 0.94f);
            return new Color(0.85f, 0.56f, 0.32f);
        }

        public static bool IsUnlocked(CosmeticOption opt, int wins, int kills, int headshots, int airshots, int parries, float bestUps)
        {
            return wins >= opt.reqWins &&
                   kills >= opt.reqKills &&
                   headshots >= opt.reqHeadshots &&
                   airshots >= opt.reqAirshots &&
                   parries >= opt.reqParries &&
                   bestUps >= opt.reqUps;
        }

        public static int RecordMatchOutcome(bool won, int opponentElo, string opponentUuid, string opponentCallsign)
        {
            int curElo = Elo;
            float expected = 1f / (1f + Mathf.Pow(10f, (opponentElo - curElo) / 400f));
            int delta = Mathf.RoundToInt(32f * ((won ? 1f : 0f) - expected));
            if (won && delta < 4) delta = 4;
            if (!won && delta > -4) delta = -4;

            int newElo = Mathf.Clamp(curElo + delta, 100, 4000);
            PlayerPrefs.SetInt(EloKey, newElo);

            int streak = won ? WinStreak + 1 : 0;
            PlayerPrefs.SetInt(StreakKey, streak);
            if (streak > BestStreak)
                PlayerPrefs.SetInt(BestStreakKey, streak);

            if (!string.IsNullOrWhiteSpace(opponentUuid))
                UpdateNemesis(opponentUuid.Trim(), opponentCallsign, won);

            PlayerPrefs.Save();
            return delta;
        }

        public static string GetVsSummary(string opponentUuid, string callsign)
        {
            if (string.IsNullOrWhiteSpace(opponentUuid)) return "";
            EnsureNemesisLoaded();
            string clean = opponentUuid.Trim();
            for (int i = 0; i < _nemesisList.Count; i++)
            {
                if (string.Equals(_nemesisList[i].uuid, clean, StringComparison.OrdinalIgnoreCase))
                {
                    int w = _nemesisList[i].wins;
                    int l = _nemesisList[i].losses;
                    string tag = w > l ? $"YOU LEAD {w}-{l}" : (l > w ? $"TRAIL {w}-{l}" : $"TIED {w}-{l}");
                    return $"VS {callsign}: {tag}";
                }
            }
            return $"FIRST DUEL VS {callsign}";
        }

        public static IReadOnlyList<NemesisRecord> NemesisRecords
        {
            get
            {
                EnsureNemesisLoaded();
                return _nemesisList;
            }
        }

        private static void UpdateNemesis(string uuid, string callsign, bool won)
        {
            EnsureNemesisLoaded();
            int idx = _nemesisList.FindIndex(x => string.Equals(x.uuid, uuid, StringComparison.OrdinalIgnoreCase));
            NemesisRecord rec = idx >= 0 ? _nemesisList[idx] : new NemesisRecord { uuid = uuid };
            if (!string.IsNullOrWhiteSpace(callsign)) rec.lastCallsign = callsign;
            if (won) rec.wins++;
            else rec.losses++;

            if (idx >= 0) _nemesisList[idx] = rec;
            else
            {
                _nemesisList.Insert(0, rec);
                if (_nemesisList.Count > 24)
                    _nemesisList.RemoveAt(_nemesisList.Count - 1);
            }

            PlayerPrefs.SetString(NemesisKey, JsonUtility.ToJson(new NemesisWrapper { records = _nemesisList }));
        }

        private static void EnsureNemesisLoaded()
        {
            if (_nemesisList != null) return;
            string json = PlayerPrefs.GetString(NemesisKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    NemesisWrapper w = JsonUtility.FromJson<NemesisWrapper>(json);
                    if (w != null && w.records != null)
                    {
                        _nemesisList = w.records;
                        return;
                    }
                }
                catch { }
            }
            _nemesisList = new List<NemesisRecord>();
        }
    }
}
