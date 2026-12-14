using System;
using System.Collections.Generic;
using UnityEngine;

namespace LowFiArena
{
    [Flags]
    public enum PlayerEffectFlags : ushort
    {
        None = 0,
        GoldenHalo = 1 << 0,
        SakuraCrown = 1 << 1,
        NeonOrbit = 1 << 2,
        ShadowFlame = 1 << 3,
        RainbowTrail = 1 << 4,
        SparkleBurst = 1 << 5,
        PhantomGlow = 1 << 6,
        VipTag = 1 << 7,
        SpeedBoost = 1 << 8,
        LowGravity = 1 << 9,
        SuperJump = 1 << 10,
        Regen = 1 << 11
    }

    public struct PlayerEffectMeta
    {
        public PlayerEffectFlags flag;
        public string label;
        public string description;
        public Color color;
    }

    [Serializable]
    public struct PlayerEffectEntry
    {
        public string uuid;
        public string callsign;
        public ushort flagsMask;
    }

    [Serializable]
    internal class PlayerEffectListWrapper
    {
        public List<PlayerEffectEntry> entries = new List<PlayerEffectEntry>();
    }

    /// <summary>
    /// Stores Owner-assigned per-UUID player effects (visual auras, badges, and live modifiers)
    /// and renders the shared Owner Effects management UI used in both the Menu Admin tab and Dev Console.
    /// </summary>
    public static class PlayerEffectsRegistry
    {
        private const string PrefsKey = "LowFi_PlayerEffectsList";
        private static List<PlayerEffectEntry> _entries;

        private enum EffectTargetSlot
        {
            Opponent,
            Self,
            CustomUuid
        }

        private static EffectTargetSlot _uiTarget = EffectTargetSlot.Opponent;
        private static string _uiCustomUuid = "";
        private static string _uiCustomName = "PLAYER";

        public static readonly PlayerEffectMeta[] AllEffects =
        {
            new PlayerEffectMeta { flag = PlayerEffectFlags.GoldenHalo,   label = "GOLDEN HALO",   description = "Spinning gold & emerald halo + gold speed trail", color = new Color(1f, 0.84f, 0.24f) },
            new PlayerEffectMeta { flag = PlayerEffectFlags.SakuraCrown,  label = "SAKURA CROWN",  description = "Rose-gold & sakura crown + floating pink orbs", color = new Color(1f, 0.45f, 0.78f) },
            new PlayerEffectMeta { flag = PlayerEffectFlags.NeonOrbit,    label = "NEON ORBIT",    description = "Twin electric cyan & violet orbital pylons", color = new Color(0.24f, 0.94f, 1f) },
            new PlayerEffectMeta { flag = PlayerEffectFlags.ShadowFlame,  label = "SHADOW FLAME",  description = "Crimson obsidian aura + dark glowing visor", color = new Color(0.95f, 0.24f, 0.30f) },
            new PlayerEffectMeta { flag = PlayerEffectFlags.RainbowTrail, label = "RAINBOW TRAIL", description = "Continuous HSV spectrum speed trail", color = new Color(0.55f, 1f, 0.45f) },
            new PlayerEffectMeta { flag = PlayerEffectFlags.SparkleBurst, label = "SPARKLE FX",    description = "Periodic celebratory particle fireworks", color = new Color(1f, 0.78f, 0.40f) },
            new PlayerEffectMeta { flag = PlayerEffectFlags.PhantomGlow,  label = "PHANTOM BEAM",  description = "Tall holographic cyan beacon spire above head", color = new Color(0.45f, 0.88f, 1f) },
            new PlayerEffectMeta { flag = PlayerEffectFlags.VipTag,       label = "VIP BADGE",     description = "[VIP] flair on chat messages & scoreboard", color = new Color(1f, 0.68f, 0.90f) },
            new PlayerEffectMeta { flag = PlayerEffectFlags.SpeedBoost,   label = "SPEED +30%",    description = "+30% movement velocity multiplier", color = new Color(0.28f, 0.95f, 0.56f) },
            new PlayerEffectMeta { flag = PlayerEffectFlags.LowGravity,   label = "MOON GRAVITY",  description = "0.55x floaty low-gravity physics", color = new Color(0.58f, 0.76f, 1f) },
            new PlayerEffectMeta { flag = PlayerEffectFlags.SuperJump,    label = "SUPER JUMP",    description = "+45% vertical jump height", color = new Color(0.96f, 0.74f, 0.24f) },
            new PlayerEffectMeta { flag = PlayerEffectFlags.Regen,        label = "HP REGEN",      description = "Passive +5 HP/sec regeneration while alive", color = new Color(0.32f, 1f, 0.68f) },
        };

        public static IReadOnlyList<PlayerEffectEntry> Entries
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
            string json = PlayerPrefs.GetString(PrefsKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    PlayerEffectListWrapper wrap = JsonUtility.FromJson<PlayerEffectListWrapper>(json);
                    if (wrap != null && wrap.entries != null)
                    {
                        _entries = wrap.entries;
                        return;
                    }
                }
                catch { }
            }
            _entries = new List<PlayerEffectEntry>();
        }

        private static void Save()
        {
            EnsureLoaded();
            PlayerEffectListWrapper wrap = new PlayerEffectListWrapper { entries = _entries };
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(wrap));
            PlayerPrefs.Save();
        }

        public static PlayerEffectFlags GetEffects(string uuid)
        {
            if (string.IsNullOrWhiteSpace(uuid)) return PlayerEffectFlags.None;
            EnsureLoaded();
            string clean = uuid.Trim();
            for (int i = 0; i < _entries.Count; i++)
            {
                if (string.Equals(_entries[i].uuid, clean, StringComparison.OrdinalIgnoreCase))
                    return (PlayerEffectFlags)_entries[i].flagsMask;
            }
            return PlayerEffectFlags.None;
        }

        public static void SetEffects(string uuid, string callsign, PlayerEffectFlags flags)
        {
            if (string.IsNullOrWhiteSpace(uuid)) return;
            EnsureLoaded();
            string clean = uuid.Trim().ToLowerInvariant();
            string safeName = string.IsNullOrWhiteSpace(callsign) ? "PLAYER" : callsign.Trim().ToUpperInvariant();

            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                if (string.Equals(_entries[i].uuid, clean, StringComparison.OrdinalIgnoreCase))
                {
                    if (flags == PlayerEffectFlags.None)
                    {
                        _entries.RemoveAt(i);
                    }
                    else
                    {
                        _entries[i] = new PlayerEffectEntry
                        {
                            uuid = clean,
                            callsign = safeName,
                            flagsMask = (ushort)flags
                        };
                    }
                    Save();
                    return;
                }
            }

            if (flags != PlayerEffectFlags.None)
            {
                _entries.Add(new PlayerEffectEntry
                {
                    uuid = clean,
                    callsign = safeName,
                    flagsMask = (ushort)flags
                });
                Save();
            }
        }

        public static void ClearEffects(string uuid)
        {
            SetEffects(uuid, "", PlayerEffectFlags.None);
        }

        public static string FormatSummary(PlayerEffectFlags flags)
        {
            if (flags == PlayerEffectFlags.None) return "NONE";
            List<string> names = new List<string>(6);
            for (int i = 0; i < AllEffects.Length; i++)
            {
                if ((flags & AllEffects[i].flag) != 0)
                    names.Add(AllEffects[i].label);
            }
            return names.Count == 0 ? "NONE" : string.Join(", ", names);
        }

        public static void DrawOwnerEffectsPanel(GUIStyle boldStyle, Action<string> onLog = null)
        {
            if (!BanRegistry.IsAdminAuthorized)
                return;

            var mgr = ArenaMatchManager.Instance;
            Color prevBg = GUI.backgroundColor;
            int prevFontSize = boldStyle.fontSize;
            Color prevTextCol = boldStyle.normal.textColor;

            string liveOppUuid = mgr != null ? mgr.ActiveOrLastOpponentUuid : "";
            string liveOppName = mgr != null ? mgr.ActiveOrLastOpponentName : "OPPONENT";

            GUILayout.Label("OWNER PLAYER EFFECTS MANAGER (SYNCED LIVE + SAVED BY UUID)", boldStyle);

            // Target selector row
            GUILayout.BeginHorizontal();
            GUI.backgroundColor = _uiTarget == EffectTargetSlot.Opponent ? new Color(1f, 0.72f, 0.28f) : new Color(0.38f, 0.44f, 0.56f);
            if (GUILayout.Button(!string.IsNullOrEmpty(liveOppUuid) ? $"OPPONENT ({liveOppName})" : "OPPONENT / BOT", GUILayout.Height(26f)))
                _uiTarget = EffectTargetSlot.Opponent;

            GUI.backgroundColor = _uiTarget == EffectTargetSlot.Self ? new Color(0.28f, 0.96f, 0.56f) : new Color(0.38f, 0.44f, 0.56f);
            if (GUILayout.Button($"SELF ({mgr?.LocalCallsign ?? "YOU"})", GUILayout.Height(26f)))
                _uiTarget = EffectTargetSlot.Self;

            GUI.backgroundColor = _uiTarget == EffectTargetSlot.CustomUuid ? new Color(0.32f, 0.86f, 1f) : new Color(0.38f, 0.44f, 0.56f);
            if (GUILayout.Button("CUSTOM UUID", GUILayout.Width(112f), GUILayout.Height(26f)))
                _uiTarget = EffectTargetSlot.CustomUuid;

            GUI.backgroundColor = new Color(1f, 0.45f, 0.78f);
            if (GUILayout.Button("WIFE VIP", GUILayout.Width(86f), GUILayout.Height(26f)))
            {
                _uiTarget = EffectTargetSlot.CustomUuid;
                _uiCustomUuid = BanRegistry.PinnedQueenUuid;
                _uiCustomName = "WIFE VIP";
            }
            GUI.backgroundColor = prevBg;
            GUILayout.EndHorizontal();

            if (_uiTarget == EffectTargetSlot.CustomUuid)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("UUID:", boldStyle, GUILayout.Width(48f));
                _uiCustomUuid = GUILayout.TextField(_uiCustomUuid, 40);
                GUILayout.Label("Tag:", boldStyle, GUILayout.Width(34f));
                _uiCustomName = GUILayout.TextField(_uiCustomName, 14, GUILayout.Width(100f));
                GUI.backgroundColor = new Color(0.28f, 0.65f, 0.85f);
                if (GUILayout.Button("PASTE", GUILayout.Width(62f), GUILayout.Height(22f)) && !string.IsNullOrWhiteSpace(GUIUtility.systemCopyBuffer))
                    _uiCustomUuid = GUIUtility.systemCopyBuffer.Trim();
                GUI.backgroundColor = prevBg;
                GUILayout.EndHorizontal();
            }

            // Resolve active target UUID / flags
            string targetUuid = "";
            string targetLabel = "";
            bool isSelfTarget = _uiTarget == EffectTargetSlot.Self;
            PlayerEffectFlags currentFlags = PlayerEffectFlags.None;

            if (_uiTarget == EffectTargetSlot.Self)
            {
                targetUuid = PlayerIdentity.PlayerUuid;
                targetLabel = mgr != null ? mgr.LocalCallsign : "SELF";
                currentFlags = mgr != null ? mgr.LocalEffectiveEffectsMask : GetEffects(targetUuid);
            }
            else if (_uiTarget == EffectTargetSlot.Opponent)
            {
                targetUuid = liveOppUuid;
                targetLabel = string.IsNullOrEmpty(liveOppUuid) ? "AI BOT / MATCH OPPONENT" : $"{liveOppName} [{liveOppUuid.Substring(0, Mathf.Min(8, liveOppUuid.Length)).ToUpperInvariant()}]";
                currentFlags = mgr != null ? mgr.GetCurrentOpponentGrantedEffects() : GetEffects(targetUuid);
            }
            else
            {
                targetUuid = _uiCustomUuid != null ? _uiCustomUuid.Trim() : "";
                targetLabel = string.IsNullOrEmpty(targetUuid) ? "(ENTER UUID)" : $"{_uiCustomName} [{targetUuid}]";
                currentFlags = GetEffects(targetUuid);
            }

            GUILayout.Space(4);
            boldStyle.fontSize = 11;
            boldStyle.normal.textColor = new Color(0.55f, 0.94f, 1f);
            GUILayout.Label($"TARGET: {targetLabel}   •   ACTIVE: {FormatSummary(currentFlags)}", boldStyle);
            boldStyle.fontSize = 14;
            boldStyle.normal.textColor = Color.white;

            Action<PlayerEffectFlags> applyFlags = nextFlags =>
            {
                if (_uiTarget == EffectTargetSlot.CustomUuid && string.IsNullOrWhiteSpace(targetUuid))
                {
                    onLog?.Invoke("Enter a target Hardware UUID first");
                    return;
                }

                if (_uiTarget == EffectTargetSlot.Opponent && string.IsNullOrEmpty(targetUuid))
                {
                    mgr?.SetBotEffects(nextFlags);
                    onLog?.Invoke($"Bot FX -> {FormatSummary(nextFlags)}");
                    return;
                }

                if (!string.IsNullOrWhiteSpace(targetUuid))
                {
                    string saveName = isSelfTarget ? (mgr?.LocalCallsign ?? "OWNER") : (_uiTarget == EffectTargetSlot.Opponent ? liveOppName : _uiCustomName);
                    SetEffects(targetUuid, saveName, nextFlags);
                }

                mgr?.NotifyPlayerEffectsUpdated(targetUuid, isSelfTarget, nextFlags);
                onLog?.Invoke($"{targetLabel} -> {FormatSummary(nextFlags)}");
            };

            // Presets row
            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(1f, 0.45f, 0.78f);
            if (GUILayout.Button("ROYAL VIP", GUILayout.Height(24f)))
                applyFlags(PlayerEffectFlags.SakuraCrown | PlayerEffectFlags.SparkleBurst | PlayerEffectFlags.VipTag);
            GUI.backgroundColor = new Color(1f, 0.84f, 0.24f);
            if (GUILayout.Button("CHAMPION", GUILayout.Height(24f)))
                applyFlags(PlayerEffectFlags.GoldenHalo | PlayerEffectFlags.VipTag | PlayerEffectFlags.SpeedBoost);
            GUI.backgroundColor = new Color(0.24f, 0.92f, 1f);
            if (GUILayout.Button("CYBER GOD", GUILayout.Height(24f)))
                applyFlags(PlayerEffectFlags.NeonOrbit | PlayerEffectFlags.RainbowTrail | PlayerEffectFlags.LowGravity | PlayerEffectFlags.SuperJump);
            GUI.backgroundColor = new Color(0.95f, 0.26f, 0.30f);
            if (GUILayout.Button("SHADOW", GUILayout.Height(24f)))
                applyFlags(PlayerEffectFlags.ShadowFlame | PlayerEffectFlags.SpeedBoost | PlayerEffectFlags.Regen);
            GUI.backgroundColor = new Color(0.45f, 0.50f, 0.60f);
            if (GUILayout.Button("CLEAR ALL", GUILayout.Height(24f)))
                applyFlags(PlayerEffectFlags.None);
            GUI.backgroundColor = prevBg;
            GUILayout.EndHorizontal();

            // 3x4 Grid of individual effect toggles
            GUILayout.Space(6);
            for (int i = 0; i < AllEffects.Length; i += 3)
            {
                GUILayout.BeginHorizontal();
                for (int j = 0; j < 3 && i + j < AllEffects.Length; j++)
                {
                    PlayerEffectMeta meta = AllEffects[i + j];
                    bool enabled = (currentFlags & meta.flag) != 0;
                    GUI.backgroundColor = enabled ? meta.color : new Color(0.26f, 0.30f, 0.38f);
                    string btnText = enabled ? $"[ON] {meta.label}" : meta.label;
                    if (GUILayout.Button(new GUIContent(btnText, meta.description), GUILayout.Height(26f)))
                        applyFlags(enabled ? (currentFlags & ~meta.flag) : (currentFlags | meta.flag));
                }
                GUI.backgroundColor = prevBg;
                GUILayout.EndHorizontal();
            }

            // Saved UUID assignments list
            GUILayout.Space(8);
            var list = Entries;
            GUILayout.Label($"SAVED PLAYER EFFECT GRANTS ({list.Count})", boldStyle);
            if (list.Count == 0)
            {
                boldStyle.fontSize = 11;
                boldStyle.normal.textColor = new Color(0.62f, 0.70f, 0.80f);
                GUILayout.Label("No saved UUID effect grants yet. Toggle any effect above to save & apply live!", boldStyle);
                boldStyle.fontSize = 14;
                boldStyle.normal.textColor = Color.white;
            }
            else
            {
                for (int i = 0; i < list.Count; i++)
                {
                    PlayerEffectEntry entry = list[i];
                    GUILayout.BeginHorizontal();
                    boldStyle.fontSize = 11;
                    boldStyle.normal.textColor = new Color(0.84f, 0.94f, 1f);
                    string shortId = entry.uuid.Length >= 8 ? entry.uuid.Substring(0, 8).ToUpperInvariant() : entry.uuid;
                    GUILayout.Label($"{entry.callsign} [{shortId}] • {FormatSummary((PlayerEffectFlags)entry.flagsMask)}", boldStyle);
                    boldStyle.fontSize = 14;
                    boldStyle.normal.textColor = Color.white;

                    GUI.backgroundColor = new Color(0.28f, 0.68f, 0.95f);
                    if (GUILayout.Button("SELECT", GUILayout.Width(64f), GUILayout.Height(20f)))
                    {
                        _uiTarget = EffectTargetSlot.CustomUuid;
                        _uiCustomUuid = entry.uuid;
                        _uiCustomName = entry.callsign;
                    }

                    GUI.backgroundColor = new Color(0.88f, 0.30f, 0.32f);
                    if (GUILayout.Button("CLEAR", GUILayout.Width(60f), GUILayout.Height(20f)))
                    {
                        ClearEffects(entry.uuid);
                        bool wasSelf = string.Equals(entry.uuid, PlayerIdentity.PlayerUuid, StringComparison.OrdinalIgnoreCase);
                        mgr?.NotifyPlayerEffectsUpdated(entry.uuid, wasSelf, PlayerEffectFlags.None);
                        onLog?.Invoke($"Cleared FX for {entry.callsign}");
                    }
                    GUI.backgroundColor = prevBg;
                    GUILayout.EndHorizontal();
                }
            }
            boldStyle.fontSize = prevFontSize;
            boldStyle.normal.textColor = prevTextCol;
        }
    }
}
