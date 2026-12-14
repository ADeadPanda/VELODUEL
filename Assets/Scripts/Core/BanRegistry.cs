using System;
using System.Collections.Generic;
using UnityEngine;

namespace LowFiArena
{
    [Serializable]
    public struct BannedPlayerEntry
    {
        public string uuid;
        public string callsign;
        public string reason;
        public string timestampUtc;
    }

    [Serializable]
    internal class BanListWrapper
    {
        public List<BannedPlayerEntry> entries = new List<BannedPlayerEntry>();
    }

    /// <summary>
    /// Stores banned Hardware-ID player UUIDs and restricts moderation actions strictly
    /// to the owner's Hardware-ID UUID.
    /// </summary>
    public static class BanRegistry
    {
        /// <summary>
        /// Paste your own Hardware-ID UUID (from PROFILE & SETTINGS -> COPY UUID) here before shipping!
        /// When non-empty, ONLY this hardware UUID can open the Moderation tab or issue bans.
        /// </summary>
        public const string PinnedOwnerUuid = "3fefe1d7-5839-4e82-8b7e-efaaf07c47ce";
        public const string PinnedQueenUuid = "dd06aa5f-c58c-43ae-94fa-15194dfc5528";

        private const string BanPrefsKey = "LowFi_BannedUuidList";
        private const string EditorPreviewKey = "LowFi_EditorAdminPreview";
        private const string AdminSecretPrefsKey = "LowFi_AdminServerSecret";
        private static List<BannedPlayerEntry> _entries;

        public static string AdminServerSecret
        {
            get => PlayerPrefs.GetString(AdminSecretPrefsKey, "");
            set
            {
                PlayerPrefs.SetString(AdminSecretPrefsKey, (value ?? "").Trim());
                PlayerPrefs.Save();
            }
        }

        public static bool IsOwnerHwid(string uuid)
        {
            return !string.IsNullOrWhiteSpace(PinnedOwnerUuid) &&
                   !string.IsNullOrWhiteSpace(uuid) &&
                   string.Equals(uuid.Trim(), PinnedOwnerUuid.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsVipQueenHwid(string uuid)
        {
            return !string.IsNullOrWhiteSpace(PinnedQueenUuid) &&
                   !string.IsNullOrWhiteSpace(uuid) &&
                   string.Equals(uuid.Trim(), PinnedQueenUuid.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsAdminAuthorized
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(PinnedOwnerUuid))
                    return string.Equals(PlayerIdentity.PlayerUuid, PinnedOwnerUuid.Trim(), StringComparison.OrdinalIgnoreCase);

#if UNITY_EDITOR
                return PlayerPrefs.GetInt(EditorPreviewKey, 0) == 1;
#else
                return false;
#endif
            }
        }

#if UNITY_EDITOR
        public static bool EditorAdminPreview
        {
            get => PlayerPrefs.GetInt(EditorPreviewKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(EditorPreviewKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
#endif

        public static IReadOnlyList<BannedPlayerEntry> Entries
        {
            get
            {
                EnsureLoaded();
                return _entries;
            }
        }

        private static void EnsureLoaded()
        {
            if (_entries != null) return;
            string json = PlayerPrefs.GetString(BanPrefsKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    BanListWrapper wrap = JsonUtility.FromJson<BanListWrapper>(json);
                    if (wrap != null && wrap.entries != null)
                    {
                        _entries = wrap.entries;
                        return;
                    }
                }
                catch { }
            }
            _entries = new List<BannedPlayerEntry>();
        }

        private static void Save()
        {
            EnsureLoaded();
            BanListWrapper wrap = new BanListWrapper { entries = _entries };
            PlayerPrefs.SetString(BanPrefsKey, JsonUtility.ToJson(wrap));
            PlayerPrefs.Save();
        }

        public static bool IsBanned(string uuid)
        {
            if (string.IsNullOrWhiteSpace(uuid)) return false;
            EnsureLoaded();
            string clean = uuid.Trim();
            for (int i = 0; i < _entries.Count; i++)
            {
                if (string.Equals(_entries[i].uuid, clean, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public static bool BanPlayer(string uuid, string callsign, string reason)
        {
            if (!IsAdminAuthorized || string.IsNullOrWhiteSpace(uuid))
                return false;

            string clean = uuid.Trim().ToLowerInvariant();
            if (string.Equals(clean, PlayerIdentity.PlayerUuid, StringComparison.OrdinalIgnoreCase))
                return false; // Prevent accidental self-ban

            EnsureLoaded();
            for (int i = 0; i < _entries.Count; i++)
            {
                if (string.Equals(_entries[i].uuid, clean, StringComparison.OrdinalIgnoreCase))
                {
                    _entries[i] = new BannedPlayerEntry
                    {
                        uuid = clean,
                        callsign = string.IsNullOrWhiteSpace(callsign) ? "UNKNOWN" : callsign.Trim(),
                        reason = string.IsNullOrWhiteSpace(reason) ? "CHEATING" : reason.Trim(),
                        timestampUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm")
                    };
                    Save();
                    return true;
                }
            }

            _entries.Add(new BannedPlayerEntry
            {
                uuid = clean,
                callsign = string.IsNullOrWhiteSpace(callsign) ? "UNKNOWN" : callsign.Trim(),
                reason = string.IsNullOrWhiteSpace(reason) ? "CHEATING" : reason.Trim(),
                timestampUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm")
            });
            Save();
            return true;
        }

        public static bool UnbanPlayer(string uuid)
        {
            if (!IsAdminAuthorized || string.IsNullOrWhiteSpace(uuid))
                return false;

            EnsureLoaded();
            string clean = uuid.Trim();
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                if (string.Equals(_entries[i].uuid, clean, StringComparison.OrdinalIgnoreCase))
                {
                    _entries.RemoveAt(i);
                    Save();
                    return true;
                }
            }
            return false;
        }
    }
}
