using System;
using System.Collections.Generic;
using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Hardware-UUID-gated in-match developer & sandbox console strictly locked to BanRegistry.PinnedOwnerUuid.
    /// Open/close anytime during gameplay with [~ / Backquote] or [F8].
    /// </summary>
    public class OwnerDevConsole : MonoBehaviour
    {
        public bool IsOpen { get; private set; }
        public float DesiredTimeScale { get; private set; } = 1f;

        private string _cmdInput = "";
        private Vector2 _scroll;
        private Vector2 _mapScroll;
        private int _tab; // 0 = Chaos & Cheats, 1 = Physics & Weapons, 2 = World & Spawner, 3 = Visuals & Debug
        private readonly List<string> _log = new List<string>(16);

        private float _fireRateMult = 1f;
        private bool _hasCustomOverrides;
        private float _ovrGravity = 1f;
        private float _ovrSpeed = 1f;
        private float _ovrJump = 9.2f;
        private float _ovrAirAccel = 125f;
        private float _ovrDash = 21.5f;
        private float _ovrDashCd = 2.6f;
        private float _ovrDmg = 1f;
        private float _ovrKnockback = 1f;
        private float _ovrGrappleCd = 4.2f;
        private float _ovrFov = 98f;
        private int _spawnCounter;

        private Texture2D _whiteTex;
        private GUIStyle _bold;
        private GUIStyle _mono;

        private void Awake()
        {
            Log("OWNER CONSOLE READY — TYPE 'help' OR PICK A TAB BELOW");
        }

        public void Toggle()
        {
            if (!BanRegistry.IsOwnerHwid(PlayerIdentity.PlayerUuid))
            {
                IsOpen = false;
                return;
            }
            SetOpen(!IsOpen);
        }

        public void SetOpen(bool open)
        {
            if (open && !BanRegistry.IsOwnerHwid(PlayerIdentity.PlayerUuid))
            {
                IsOpen = false;
                return;
            }
            IsOpen = open;
            ArenaMatchManager.Instance?.OnOwnerConsoleToggled(IsOpen);
        }

        public void OnRoundLoadoutApplied()
        {
            if (!_hasCustomOverrides || !BanRegistry.IsOwnerHwid(PlayerIdentity.PlayerUuid)) return;
            var mgr = ArenaMatchManager.Instance;
            if (mgr == null) return;
            if (mgr.LocalMoveRef != null)
            {
                mgr.LocalMoveRef.gravityScaleOverride = _ovrGravity;
                mgr.LocalMoveRef.moveSpeedScale = _ovrSpeed;
                mgr.LocalMoveRef.jumpSpeed = _ovrJump;
                mgr.LocalMoveRef.airAccel = _ovrAirAccel;
                mgr.LocalMoveRef.dashForce = _ovrDash;
                mgr.LocalMoveRef.dashCooldownDuration = _ovrDashCd;
                mgr.LocalMoveRef.baseFov = _ovrFov;
            }
            if (mgr.LocalWeaponsRef != null)
            {
                mgr.LocalWeaponsRef.damageMultiplier = _ovrDmg;
                mgr.LocalWeaponsRef.knockbackMultiplier = _ovrKnockback;
                mgr.LocalWeaponsRef.fireRateScale = 1f / Mathf.Max(0.20f, _fireRateMult);
                mgr.LocalWeaponsRef.grappleCooldownDuration = _ovrGrappleCd;
            }
        }

        public void Log(string msg)
        {
            _log.Add($"> {msg}");
            if (_log.Count > 10)
                _log.RemoveAt(0);
        }

        private void OnGUI()
        {
            if (!IsOpen || !BanRegistry.IsOwnerHwid(PlayerIdentity.PlayerUuid))
                return;

            if (_whiteTex == null) _whiteTex = ProceduralTextures.SolidWhite;
            if (_bold == null)
            {
                _bold = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 12 };
                _bold.normal.textColor = Color.white;
            }
            if (_mono == null)
            {
                _mono = new GUIStyle(GUI.skin.label) { fontSize = 11 };
                _mono.normal.textColor = new Color(0.75f, 0.96f, 0.82f);
            }

            float w = Screen.width;
            float h = Screen.height;
            float panelW = Mathf.Min(720f, w - 24f);
            float panelH = Mathf.Min(580f, h - 24f);
            float px = (w - panelW) * 0.5f;
            float py = 18f;

            DrawRect(new Rect(px, py, panelW, panelH), new Color(0.04f, 0.06f, 0.08f, 0.96f));
            DrawRect(new Rect(px, py, panelW, 3f), new Color(1f, 0.84f, 0.22f));
            DrawRect(new Rect(px, py + panelH - 1f, panelW, 1f), new Color(0.24f, 1f, 0.52f, 0.8f));

            GUILayout.BeginArea(new Rect(px + 14f, py + 10f, panelW - 28f, panelH - 20f));

            // Header
            GUILayout.BeginHorizontal();
            _bold.normal.textColor = new Color(1f, 0.86f, 0.28f);
            GUILayout.Label($"★ OWNER DEV CONSOLE [{PlayerIdentity.ShortUuid}]  •  [~ / F8] CLOSE", _bold);
            _bold.normal.textColor = Color.white;
            GUILayout.FlexibleSpace();
            Color pBg = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.55f, 0.62f, 0.70f);
            if (GUILayout.Button("RESET ALL", GUILayout.Width(84f), GUILayout.Height(22f)))
                ResetConsoleDefaults();
            GUI.backgroundColor = new Color(0.85f, 0.28f, 0.30f);
            if (GUILayout.Button("CLOSE [X]", GUILayout.Width(82f), GUILayout.Height(22f)))
                SetOpen(false);
            GUI.backgroundColor = pBg;
            GUILayout.EndHorizontal();

            // Command Input Row
            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            GUI.SetNextControlName("OwnerCmdField");
            _cmdInput = GUILayout.TextField(_cmdInput, 96, GUILayout.Height(24f));
            bool submit = Event.current.type == EventType.KeyDown &&
                          (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter) &&
                          GUI.GetNameOfFocusedControl() == "OwnerCmdField";
            GUI.backgroundColor = new Color(0.24f, 0.95f, 0.56f);
            if (GUILayout.Button("RUN", GUILayout.Width(64f), GUILayout.Height(24f)) || submit)
            {
                if (!string.IsNullOrWhiteSpace(_cmdInput))
                {
                    ExecuteCommand(_cmdInput);
                    _cmdInput = "";
                }
            }
            GUI.backgroundColor = pBg;
            GUILayout.EndHorizontal();

            // Command Log Output
            GUILayout.Space(3);
            DrawRect(GUILayoutUtility.GetRect(panelW - 32f, 1f), new Color(0.2f, 0.3f, 0.28f));
            int start = Mathf.Max(0, _log.Count - 3);
            for (int i = start; i < _log.Count; i++)
                GUILayout.Label(_log[i], _mono, GUILayout.Height(15f));

            // Console Category Tabs
            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            string[] tabs = { "CHAOS & CHEATS", "PHYSICS & WEAPONS", "WORLD & SPAWNER", "VISUALS & DEBUG", "PLAYERS / FX" };
            for (int t = 0; t < tabs.Length; t++)
            {
                GUI.backgroundColor = _tab == t ? new Color(1f, 0.84f, 0.24f) : new Color(0.45f, 0.52f, 0.62f);
                if (GUILayout.Button(tabs[t], GUILayout.Height(26f)))
                    _tab = t;
            }
            GUI.backgroundColor = pBg;
            GUILayout.EndHorizontal();
            GUILayout.Space(6);

            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.ExpandHeight(true));

            var mgr = ArenaMatchManager.Instance;
            if (_tab == 0) DrawChaosTab(mgr, pBg);
            else if (_tab == 1) DrawPhysicsWeaponsTab(mgr, pBg);
            else if (_tab == 2) DrawWorldSpawnerTab(mgr, pBg);
            else if (_tab == 3) DrawVisualsDebugTab(mgr, pBg);
            else PlayerEffectsRegistry.DrawOwnerEffectsPanel(_bold, Log);

            GUI.backgroundColor = pBg;
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawChaosTab(ArenaMatchManager mgr, Color pBg)
        {
            var move = mgr?.LocalMoveRef;
            var hp = mgr?.LocalHealthRef;
            var wc = mgr?.LocalWeaponsRef;
            var bot = mgr?.BotAIRef;

            GUILayout.Label("CHEAT TOGGLES", _bold);
            GUILayout.BeginHorizontal();
            if (hp != null) hp.godMode = GUILayout.Toggle(hp.godMode, " God Mode");
            if (move != null) move.noclipMode = GUILayout.Toggle(move.noclipMode, " Noclip / Fly");
            if (move != null) move.infiniteAirJumps = GUILayout.Toggle(move.infiniteAirJumps, " Infinite Air-Jumps");
            if (wc != null) wc.infiniteAmmoMode = GUILayout.Toggle(wc.infiniteAmmoMode, " Infinite Ammo");
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (wc != null) wc.zeroCooldownsMode = GUILayout.Toggle(wc.zeroCooldownsMode, " Zero Cooldowns (Rapid)");
            if (wc != null) wc.zeroSelfDamage = GUILayout.Toggle(wc.zeroSelfDamage, " No Self-Dmg");
            if (mgr != null) mgr.mutHeadshotOnly = GUILayout.Toggle(mgr.mutHeadshotOnly, " Headshot Only");
            if (mgr != null) mgr.mutVampire = GUILayout.Toggle(mgr.mutVampire, " Vampire");
            if (wc != null)
            {
                wc.headshotOnlyMode = mgr != null && mgr.mutHeadshotOnly;
                wc.vampireHealRatio = (mgr != null && mgr.mutVampire) ? 0.35f : 0f;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label("INSTANT POWER & MATCH COMMANDS", _bold);
            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(0.76f, 0.28f, 1f);
            if (GUILayout.Button("30s QUAD DMG", GUILayout.Height(26f)) && wc != null) { wc.GrantQuadDamage(30f); Log("30s Quad Damage"); }
            GUI.backgroundColor = new Color(0.22f, 0.92f, 0.88f);
            if (GUILayout.Button("+200 MEGA ARMOR", GUILayout.Height(26f)) && hp != null) { hp.health = hp.maxHealth; hp.ApplyMegaArmor(200); Log("+200 Mega Armor"); }
            GUI.backgroundColor = new Color(1f, 0.82f, 0.22f);
            if (GUILayout.Button("REFILL AMMO & GEAR", GUILayout.Height(26f)) && wc != null) { wc.RefillAllAmmoAndGadgets(); Log("Refilled ammo & gadgets"); }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(1f, 0.42f, 0.28f);
            if (GUILayout.Button("TP TO OPPONENT", GUILayout.Height(25f))) TeleportToOpponent(mgr);
            GUI.backgroundColor = new Color(0.95f, 0.65f, 0.22f);
            if (GUILayout.Button("SUMMON BOT HERE", GUILayout.Height(25f))) SummonBotToLocal(mgr);
            GUI.backgroundColor = new Color(0.90f, 0.24f, 0.30f);
            if (GUILayout.Button("SMITE OPPONENT", GUILayout.Height(25f)) && mgr != null) { mgr.DebugForceWinRound(); Log("Smited opponent"); }
            GUI.backgroundColor = new Color(0.26f, 0.95f, 0.56f);
            if (GUILayout.Button("INSTANT WIN MATCH", GUILayout.Height(25f)) && mgr != null) { SetOpen(false); mgr.DebugForceWinMatch(); }
            GUILayout.EndHorizontal();

            if (bot != null)
            {
                GUILayout.Space(6);
                GUILayout.Label("BOT SANDBOX CONTROLS", _bold);
                GUILayout.BeginHorizontal();
                bot.isFrozen = GUILayout.Toggle(bot.isFrozen, " Freeze Bot", GUILayout.Width(110f));
                bot.meleeOnlyMode = GUILayout.Toggle(bot.meleeOnlyMode, " Melee Only", GUILayout.Width(115f));
                GUI.backgroundColor = new Color(0.32f, 0.78f, 1f);
                if (GUILayout.Button("YEET BOT SKYWARD", GUILayout.Height(24f))) { bot.ApplyKnockback(Vector3.up * 26f + Vector3.forward * 6f); Log("Launched bot skyward"); }
                GUI.backgroundColor = new Color(0.45f, 0.90f, 0.65f);
                if (GUILayout.Button("RESPAWN BOT", GUILayout.Height(24f)) && mgr != null) { mgr.DebugRespawnBot(); Log("Respawned bot"); }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8);
            GUILayout.Label("1-CLICK CHAOS PRESETS", _bold);
            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(1f, 0.48f, 0.16f);
            if (GUILayout.Button("MOON ROCKETS", GUILayout.Height(28f))) ApplyPresetMoonRockets(mgr);
            GUI.backgroundColor = new Color(0.20f, 0.92f, 1f);
            if (GUILayout.Button("HYPER-RAIL INSTA", GUILayout.Height(28f))) ApplyPresetHyperRail(mgr);
            GUI.backgroundColor = new Color(0.82f, 0.30f, 1f);
            if (GUILayout.Button("FEVER DREAM", GUILayout.Height(28f))) ApplyPresetFeverDream(mgr);
            GUI.backgroundColor = pBg;
            GUILayout.EndHorizontal();
        }

        private void DrawPhysicsWeaponsTab(ArenaMatchManager mgr, Color pBg)
        {
            var move = mgr?.LocalMoveRef;
            var wc = mgr?.LocalWeaponsRef;

            GUILayout.Label("LIVE PHYSICS & CAMERA SLIDERS", _bold);
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Game Speed: {DesiredTimeScale:0.00}x", _bold, GUILayout.Width(165f));
            float newTs = GUILayout.HorizontalSlider(DesiredTimeScale, 0.15f, 3.00f);
            if (Mathf.Abs(newTs - DesiredTimeScale) > 0.01f) { DesiredTimeScale = newTs; Time.timeScale = DesiredTimeScale; }
            GUILayout.EndHorizontal();

            if (move != null)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Gravity Scale: {move.gravityScaleOverride:0.00}x", _bold, GUILayout.Width(165f));
                float nG = GUILayout.HorizontalSlider(move.gravityScaleOverride, 0.05f, 2.50f);
                if (Mathf.Abs(nG - move.gravityScaleOverride) > 0.005f) { move.gravityScaleOverride = nG; _ovrGravity = nG; _hasCustomOverrides = true; }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label($"Move Speed: {move.moveSpeedScale:0.00}x", _bold, GUILayout.Width(165f));
                float nSp = GUILayout.HorizontalSlider(move.moveSpeedScale, 0.50f, 4.00f);
                if (Mathf.Abs(nSp - move.moveSpeedScale) > 0.005f) { move.moveSpeedScale = nSp; _ovrSpeed = nSp; _hasCustomOverrides = true; }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label($"Jump Speed: {move.jumpSpeed:0.0}", _bold, GUILayout.Width(165f));
                float nJp = GUILayout.HorizontalSlider(move.jumpSpeed, 5.0f, 24.0f);
                if (Mathf.Abs(nJp - move.jumpSpeed) > 0.05f) { move.jumpSpeed = nJp; _ovrJump = nJp; _hasCustomOverrides = true; }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label($"Air Accel: {move.airAccel:0}", _bold, GUILayout.Width(165f));
                float nAa = GUILayout.HorizontalSlider(move.airAccel, 30f, 400f);
                if (Mathf.Abs(nAa - move.airAccel) > 0.5f) { move.airAccel = nAa; _ovrAirAccel = nAa; _hasCustomOverrides = true; }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label($"Dash Force: {move.dashForce:0}", _bold, GUILayout.Width(165f));
                float nDf = GUILayout.HorizontalSlider(move.dashForce, 10f, 65f);
                if (Mathf.Abs(nDf - move.dashForce) > 0.05f) { move.dashForce = nDf; _ovrDash = nDf; _hasCustomOverrides = true; }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label($"Dash Cooldown: {move.dashCooldownDuration:0.0}s", _bold, GUILayout.Width(165f));
                float nDc = GUILayout.HorizontalSlider(move.dashCooldownDuration, 0.0f, 5.0f);
                if (Mathf.Abs(nDc - move.dashCooldownDuration) > 0.01f) { move.dashCooldownDuration = nDc; _ovrDashCd = nDc; _hasCustomOverrides = true; }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label($"Base FOV: {move.baseFov:0}", _bold, GUILayout.Width(165f));
                float nFv = GUILayout.HorizontalSlider(move.baseFov, 70f, 135f);
                if (Mathf.Abs(nFv - move.baseFov) > 0.2f) { move.baseFov = nFv; _ovrFov = nFv; _hasCustomOverrides = true; }
                GUILayout.EndHorizontal();
            }

            if (wc != null)
            {
                GUILayout.Space(4);
                GUILayout.Label("WEAPON TUNING", _bold);
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Damage Mult: {wc.damageMultiplier:0.00}x", _bold, GUILayout.Width(165f));
                float nDm = GUILayout.HorizontalSlider(wc.damageMultiplier, 0.10f, 10.0f);
                if (Mathf.Abs(nDm - wc.damageMultiplier) > 0.005f) { wc.damageMultiplier = nDm; _ovrDmg = nDm; _hasCustomOverrides = true; }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label($"Knockback Mult: {wc.knockbackMultiplier:0.00}x", _bold, GUILayout.Width(165f));
                float nKb = GUILayout.HorizontalSlider(wc.knockbackMultiplier, 0.25f, 5.0f);
                if (Mathf.Abs(nKb - wc.knockbackMultiplier) > 0.005f) { wc.knockbackMultiplier = nKb; _ovrKnockback = nKb; _hasCustomOverrides = true; }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label($"Fire Rate Mult: {_fireRateMult:0.00}x", _bold, GUILayout.Width(165f));
                float nFr = GUILayout.HorizontalSlider(_fireRateMult, 0.20f, 6.00f);
                if (Mathf.Abs(nFr - _fireRateMult) > 0.005f) { _fireRateMult = nFr; wc.fireRateScale = 1f / Mathf.Max(0.20f, _fireRateMult); _hasCustomOverrides = true; }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label($"Grapple CD: {wc.grappleCooldownDuration:0.0}s", _bold, GUILayout.Width(165f));
                float nGc = GUILayout.HorizontalSlider(wc.grappleCooldownDuration, 0.0f, 5.0f);
                if (Mathf.Abs(nGc - wc.grappleCooldownDuration) > 0.01f) { wc.grappleCooldownDuration = nGc; _ovrGrappleCd = nGc; _hasCustomOverrides = true; }
                GUILayout.EndHorizontal();

                GUILayout.Space(4);
                GUILayout.Label("EQUIP ANY WEAPON OR MELEE", _bold);
                for (int r = 0; r < 2; r++)
                {
                    GUILayout.BeginHorizontal();
                    for (int c = 0; c < 4; c++)
                    {
                        int idx = r * 4 + c;
                        if (idx >= WeaponDatabase.All.Length) break;
                        WeaponStats ws = WeaponDatabase.All[idx];
                        GUI.backgroundColor = ws.accentColor;
                        if (GUILayout.Button(ws.displayName, GUILayout.Height(24f))) { wc.EquipSpecificWeapon(ws.slot); Log($"Equipped {ws.displayName}"); }
                    }
                    GUILayout.EndHorizontal();
                }

                GUILayout.BeginHorizontal();
                for (int m = 0; m < MeleeDatabase.All.Length; m++)
                {
                    MeleeStats ms = MeleeDatabase.All[m];
                    GUI.backgroundColor = ms.accentColor;
                    if (GUILayout.Button(ms.displayName, GUILayout.Height(24f))) { wc.GrantMeleePickup(ms.type); wc.EquipMelee(true); Log($"Melee = {ms.displayName}"); }
                }
                GUILayout.EndHorizontal();
                GUI.backgroundColor = pBg;
            }
        }

        private void DrawWorldSpawnerTab(ArenaMatchManager mgr, Color pBg)
        {
            GUILayout.Label("SPAWN AT CROSSHAIR AIM (LIVE IN ARENA)", _bold);
            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(1f, 0.78f, 0.20f);
            if (GUILayout.Button("SPAWN JUMP PAD", GUILayout.Height(26f))) SpawnJumpPadAtAim(mgr);
            GUI.backgroundColor = new Color(0.76f, 0.28f, 1f);
            if (GUILayout.Button("SPAWN QUAD DMG", GUILayout.Height(26f))) SpawnPickupAtAim(mgr, PickupType.QuadDamage, WeaponSlot.Pistol, 1);
            GUI.backgroundColor = new Color(0.20f, 0.96f, 0.90f);
            if (GUILayout.Button("SPAWN MEGA ARMOR", GUILayout.Height(26f))) SpawnPickupAtAim(mgr, PickupType.MegaArmor, WeaponSlot.Pistol, 100);
            GUI.backgroundColor = new Color(0.25f, 1f, 0.45f);
            if (GUILayout.Button("SPAWN HEALTH", GUILayout.Height(26f))) SpawnPickupAtAim(mgr, PickupType.Health, WeaponSlot.Pistol, 25);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(0.18f, 0.94f, 1f);
            if (GUILayout.Button("DROP RAILGUN", GUILayout.Height(25f))) SpawnPickupAtAim(mgr, PickupType.Weapon, WeaponSlot.Railgun, 1);
            GUI.backgroundColor = new Color(1f, 0.45f, 0.14f);
            if (GUILayout.Button("DROP ROCKET", GUILayout.Height(25f))) SpawnPickupAtAim(mgr, PickupType.Weapon, WeaponSlot.RocketLauncher, 1);
            GUI.backgroundColor = new Color(1f, 0.25f, 0.85f);
            if (GUILayout.Button("DROP DISC", GUILayout.Height(25f))) SpawnPickupAtAim(mgr, PickupType.Weapon, WeaponSlot.DiscLauncher, 1);
            GUI.backgroundColor = new Color(0.68f, 0.30f, 1f);
            if (GUILayout.Button("LAUNCH VORTEX", GUILayout.Height(25f))) SpawnVortexAtAim();
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label("ROUND & ARENA CONTROLS", _bold);
            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(0.95f, 0.28f, 0.32f);
            if (GUILayout.Button("CYBER STORM", GUILayout.Height(25f)) && mgr != null) { mgr.TriggerSuddenDeathNow(); Log("Triggered Cyber Storm"); }
            GUI.backgroundColor = new Color(0.28f, 0.88f, 0.65f);
            if (GUILayout.Button("RESET PICKUPS", GUILayout.Height(25f)) && mgr != null && mgr.mapBuilder != null) { mgr.mapBuilder.ResetAllPickups(); Log("Reset all pickups"); }
            GUI.backgroundColor = new Color(0.55f, 0.72f, 0.95f);
            if (GUILayout.Button("CLEAR PROJECTILES", GUILayout.Height(25f)) && mgr != null) { mgr.DebugClearProjectiles(); Log("Cleared projectiles"); }
            GUI.backgroundColor = new Color(0.85f, 0.78f, 0.25f);
            if (GUILayout.Button("RESET ROUND", GUILayout.Height(25f)) && mgr != null) { mgr.DebugResetRound(); Log("Reset round"); }
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label($"INSTANT MAP TELEPORT ({ArenaMapBuilder.AllMaps.Length} ARENAS)", _bold);
            _mapScroll = GUILayout.BeginScrollView(_mapScroll, GUILayout.Height(150f));
            for (int r = 0; r < ArenaMapBuilder.AllMaps.Length; r += 4)
            {
                GUILayout.BeginHorizontal();
                for (int c = 0; c < 4; c++)
                {
                    int idx = r + c;
                    if (idx < ArenaMapBuilder.AllMaps.Length)
                    {
                        ArenaMapInfo mi = ArenaMapBuilder.AllMaps[idx];
                        GUI.backgroundColor = (mgr != null && mgr.selectedMap == mi.id) ? new Color(0.24f, 0.95f, 1f) : new Color(0.48f, 0.54f, 0.64f);
                        if (GUILayout.Button(mi.name, GUILayout.Height(24f)) && mgr != null) { mgr.HotSwapArenaLive(mi.id); Log($"Map -> {mi.name}"); }
                    }
                    else GUILayout.FlexibleSpace();
                }
                GUILayout.EndHorizontal();
            }
            GUI.backgroundColor = pBg;
            GUILayout.EndScrollView();
        }

        private void DrawVisualsDebugTab(ArenaMatchManager mgr, Color pBg)
        {
            var camFx = mgr?.LowFiCamRef;

            GUILayout.Label("DEBUG OVERLAYS", _bold);
            GUILayout.BeginHorizontal();
            if (mgr != null)
            {
                mgr.DebugTelemetryEnabled = GUILayout.Toggle(mgr.DebugTelemetryEnabled, " Live Telemetry (Pos/Vel/Frame ms)");
                mgr.DebugHideHud = GUILayout.Toggle(mgr.DebugHideHud, " Clean Screenshot Mode (Hide HUD)");
            }
            GUILayout.EndHorizontal();

            if (camFx != null)
            {
                GUILayout.Space(6);
                GUILayout.Label("LIVE LOW-FI RENDER OVERRIDES", _bold);
                GUILayout.BeginHorizontal();
                for (int p = 0; p < 4; p++)
                {
                    LowFiPreset pre = (LowFiPreset)p;
                    GUI.backgroundColor = camFx.preset == pre ? new Color(0.24f, 0.95f, 1f) : new Color(0.48f, 0.54f, 0.64f);
                    if (GUILayout.Button(pre.ToString(), GUILayout.Height(24f))) camFx.preset = pre;
                }
                GUI.backgroundColor = pBg;
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label($"Dither Strength: {camFx.ditherStrength:0.00}", _bold, GUILayout.Width(165f));
                camFx.ditherStrength = GUILayout.HorizontalSlider(camFx.ditherStrength, 0f, 1f);
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label($"Color Steps: {camFx.colorSteps:0}", _bold, GUILayout.Width(165f));
                camFx.colorSteps = GUILayout.HorizontalSlider(camFx.colorSteps, 4f, 64f);
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8);
            GUILayout.Label("PROGRESSION & ELO TEST TOOLS", _bold);
            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(0.28f, 0.95f, 0.56f);
            if (GUILayout.Button("+100 ELO", GUILayout.Height(25f)) && mgr != null) { mgr.DebugAdjustProgression(100, 0, 0); Log($"ELO -> {ProgressionRegistry.Elo}"); }
            GUI.backgroundColor = new Color(0.95f, 0.35f, 0.35f);
            if (GUILayout.Button("-100 ELO", GUILayout.Height(25f)) && mgr != null) { mgr.DebugAdjustProgression(-100, 0, 0); Log($"ELO -> {ProgressionRegistry.Elo}"); }
            GUI.backgroundColor = new Color(1f, 0.82f, 0.22f);
            if (GUILayout.Button("UNLOCK COSMETICS (+20 KILLS/WINS)", GUILayout.Height(25f)) && mgr != null) { mgr.DebugAdjustProgression(0, 20, 20); Log("Granted +20 kills & +20 wins"); }
            GUI.backgroundColor = pBg;
            GUILayout.EndHorizontal();
        }

        private void ApplyPresetMoonRockets(ArenaMatchManager mgr)
        {
            if (mgr == null) return;
            _ovrGravity = 0.24f;
            _ovrKnockback = 2.4f;
            _ovrDash = 30f;
            _hasCustomOverrides = true;
            if (mgr.LocalMoveRef != null) { mgr.LocalMoveRef.gravityScaleOverride = _ovrGravity; mgr.LocalMoveRef.dashForce = _ovrDash; mgr.LocalMoveRef.infiniteAirJumps = true; }
            if (mgr.LocalWeaponsRef != null) { mgr.LocalWeaponsRef.zeroSelfDamage = true; mgr.LocalWeaponsRef.infiniteAmmoMode = true; mgr.LocalWeaponsRef.knockbackMultiplier = _ovrKnockback; mgr.LocalWeaponsRef.EquipSpecificWeapon(WeaponSlot.RocketLauncher); }
            Log("PRESET: MOON ROCKETS activated!");
        }

        private void ApplyPresetHyperRail(ArenaMatchManager mgr)
        {
            if (mgr == null) return;
            _ovrSpeed = 1.65f;
            _ovrDashCd = 0.1f;
            _fireRateMult = 3.0f;
            _hasCustomOverrides = true;
            if (mgr.LocalMoveRef != null) { mgr.LocalMoveRef.moveSpeedScale = _ovrSpeed; mgr.LocalMoveRef.dashCooldownDuration = _ovrDashCd; }
            if (mgr.LocalWeaponsRef != null) { mgr.LocalWeaponsRef.fireRateScale = 1f / _fireRateMult; mgr.LocalWeaponsRef.infiniteAmmoMode = true; mgr.LocalWeaponsRef.EquipSpecificWeapon(WeaponSlot.Railgun); }
            Log("PRESET: HYPER-RAIL INSTA activated!");
        }

        private void ApplyPresetFeverDream(ArenaMatchManager mgr)
        {
            if (mgr == null) return;
            DesiredTimeScale = 1.35f;
            Time.timeScale = DesiredTimeScale;
            if (mgr.LowFiCamRef != null) { mgr.LowFiCamRef.preset = LowFiPreset.Retro_360p; mgr.LowFiCamRef.ditherStrength = 0.85f; mgr.LowFiCamRef.colorSteps = 12f; }
            if (mgr.LocalWeaponsRef != null) { mgr.LocalWeaponsRef.GrantQuadDamage(30f); mgr.LocalWeaponsRef.EquipSpecificWeapon(WeaponSlot.DiscLauncher); mgr.LocalWeaponsRef.infiniteAmmoMode = true; }
            Log("PRESET: FEVER DREAM activated!");
        }

        private void TeleportToOpponent(ArenaMatchManager mgr)
        {
            if (mgr == null || mgr.LocalMoveRef == null || mgr.OpponentGoRef == null) return;
            Vector3 target = mgr.OpponentGoRef.transform.position - mgr.OpponentGoRef.transform.forward * 2.8f;
            mgr.LocalMoveRef.Teleport(target, mgr.LocalMoveRef.yaw);
            Log("Teleported near opponent");
        }

        private void SummonBotToLocal(ArenaMatchManager mgr)
        {
            if (mgr == null || mgr.BotAIRef == null || mgr.LocalPlayerTransform == null) return;
            Vector3 p = mgr.LocalPlayerTransform.position + mgr.LocalPlayerTransform.forward * 3.5f;
            mgr.BotAIRef.Teleport(p, mgr.LocalMoveRef != null ? mgr.LocalMoveRef.yaw + 180f : 0f);
            Log("Summoned bot in front of you");
        }

        private void SpawnJumpPadAtAim(ArenaMatchManager mgr)
        {
            if (mgr == null || mgr.mapBuilder == null || !TryGetAimPoint(out Vector3 pt)) return;
            _spawnCounter++;
            mgr.mapBuilder.CreateJumpPad($"DevPad_{_spawnCounter}", pt + Vector3.up * 0.12f, new Vector3(0f, 19.5f, 8f));
            Log($"Spawned JumpPad at ({pt.x:0.0}, {pt.y:0.0}, {pt.z:0.0})");
        }

        private void SpawnPickupAtAim(ArenaMatchManager mgr, PickupType type, WeaponSlot slot, int amt)
        {
            if (mgr == null || mgr.mapBuilder == null || !TryGetAimPoint(out Vector3 pt)) return;
            _spawnCounter++;
            mgr.mapBuilder.CreatePickup($"DevPickup_{type}_{_spawnCounter}", pt + Vector3.up * 1.0f, type, slot, amt);
            Log($"Spawned {type} at aim");
        }

        private static bool TryGetAimPoint(out Vector3 point)
        {
            Camera cam = Camera.main;
            if (cam != null && Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit hit, 60f, ~0, QueryTriggerInteraction.Ignore))
            {
                point = hit.point;
                return true;
            }
            if (cam != null)
            {
                point = cam.transform.position + cam.transform.forward * 6f;
                return true;
            }
            point = Vector3.zero;
            return false;
        }

        private void SpawnVortexAtAim()
        {
            Camera cam = Camera.main;
            var mgr = ArenaMatchManager.Instance;
            if (cam == null || mgr == null) return;
            Vector3 origin = cam.transform.position + cam.transform.forward * 1.1f;
            VortexGrenadeProjectile.Spawn(origin, cam.transform.forward * 26f, mgr.LocalCallsign, mgr.LocalPlayerTransform, true);
            ProceduralRetroAudio.PlayGrenadeThrow();
            Log("Launched Vortex Grenade");
        }

        public void ResetConsoleDefaults()
        {
            _hasCustomOverrides = false;
            DesiredTimeScale = 1f;
            Time.timeScale = 1f;
            _fireRateMult = 1f;
            _ovrGravity = 1f;
            _ovrSpeed = 1f;
            _ovrJump = 9.2f;
            _ovrAirAccel = 125f;
            _ovrDash = 21.5f;
            _ovrDashCd = 2.6f;
            _ovrDmg = 1f;
            _ovrKnockback = 1f;
            _ovrGrappleCd = 4.2f;
            _ovrFov = 98f;
            var mgr = ArenaMatchManager.Instance;
            if (mgr != null)
            {
                mgr.DebugTelemetryEnabled = false;
                mgr.DebugHideHud = false;
                if (mgr.LocalMoveRef != null)
                {
                    mgr.LocalMoveRef.gravityScaleOverride = mgr.mutLowGravity ? 0.55f : 1f;
                    mgr.LocalMoveRef.moveSpeedScale = mgr.mutTurboSpeed ? 1.42f : 1f;
                    mgr.LocalMoveRef.jumpSpeed = 9.2f;
                    mgr.LocalMoveRef.airAccel = 125f;
                    mgr.LocalMoveRef.dashForce = 21.5f;
                    mgr.LocalMoveRef.dashCooldownDuration = 2.6f;
                    mgr.LocalMoveRef.noclipMode = false;
                    mgr.LocalMoveRef.infiniteAirJumps = false;
                }
                if (mgr.LocalHealthRef != null) mgr.LocalHealthRef.godMode = false;
                if (mgr.LocalWeaponsRef != null)
                {
                    mgr.LocalWeaponsRef.damageMultiplier = 1f;
                    mgr.LocalWeaponsRef.knockbackMultiplier = 1f;
                    mgr.LocalWeaponsRef.fireRateScale = 1f;
                    mgr.LocalWeaponsRef.grappleCooldownDuration = 4.2f;
                    mgr.LocalWeaponsRef.infiniteAmmoMode = false;
                    mgr.LocalWeaponsRef.zeroCooldownsMode = false;
                    mgr.LocalWeaponsRef.zeroSelfDamage = mgr.mutNoSelfDamage;
                }
                if (mgr.BotAIRef != null)
                {
                    mgr.BotAIRef.isFrozen = false;
                    mgr.BotAIRef.meleeOnlyMode = mgr.activeGameMode == ArenaGameMode.BladeDuel;
                }
            }
            Log("Reset console overrides to defaults");
        }

        public void ExecuteCommand(string raw)
        {
            if (!BanRegistry.IsOwnerHwid(PlayerIdentity.PlayerUuid)) return;
            string[] parts = raw.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return;

            string cmd = parts[0].ToLowerInvariant();
            string arg = parts.Length > 1 ? parts[1].ToLowerInvariant() : "";
            var mgr = ArenaMatchManager.Instance;
            var move = mgr?.LocalMoveRef;
            var hp = mgr?.LocalHealthRef;
            var wc = mgr?.LocalWeaponsRef;
            var bot = mgr?.BotAIRef;

            switch (cmd)
            {
                case "help":
                    Log("god | noclip | infammo | flappy | rapid | quad | mega | give <weapon> | melee <type>");
                    Log("timescale <x> | gravity <x> | speed <x> | jump <x> | dmg <x> | kb <x> | fov <x> | tp | summon | telemetry | reset");
                    break;
                case "god":
                    if (hp != null) { hp.godMode = !hp.godMode; Log($"GodMode = {hp.godMode}"); }
                    break;
                case "noclip":
                case "fly":
                    if (move != null) { move.noclipMode = !move.noclipMode; Log($"Noclip = {move.noclipMode}"); }
                    break;
                case "infammo":
                case "ammo":
                    if (wc != null) { wc.infiniteAmmoMode = !wc.infiniteAmmoMode; wc.RefillAllAmmoAndGadgets(); Log($"InfAmmo = {wc.infiniteAmmoMode}"); }
                    break;
                case "rapid":
                    if (wc != null) { wc.zeroCooldownsMode = !wc.zeroCooldownsMode; Log($"ZeroCooldowns = {wc.zeroCooldownsMode}"); }
                    break;
                case "flappy":
                    if (move != null) { move.infiniteAirJumps = !move.infiniteAirJumps; Log($"InfiniteAirJumps = {move.infiniteAirJumps}"); }
                    break;
                case "quad":
                    if (wc != null) { wc.GrantQuadDamage(30f); Log("Quad Damage 30s active"); }
                    break;
                case "mega":
                    if (hp != null) { hp.health = hp.maxHealth; hp.ApplyMegaArmor(200); Log("Mega Armor +200"); }
                    break;
                case "giveall":
                    if (wc != null) { wc.infiniteAmmoMode = true; wc.RefillAllAmmoAndGadgets(); Log("All ammo & gadgets unlocked"); }
                    break;
                case "give":
                    if (wc != null && TryParseWeapon(arg, out WeaponSlot ws)) { wc.EquipSpecificWeapon(ws); Log($"Equipped {ws}"); }
                    else Log("Weapons: pistol, rail, rocket, sg, smg, lg, arrow, disc");
                    break;
                case "melee":
                    if (wc != null && TryParseMelee(arg, out MeleeType mt)) { wc.GrantMeleePickup(mt); wc.EquipMelee(true); Log($"Melee = {mt}"); }
                    else Log("Melee: knife, katana, hammer, shield");
                    break;
                case "timescale":
                    if (float.TryParse(arg, out float ts)) { DesiredTimeScale = Mathf.Clamp(ts, 0.1f, 3f); Time.timeScale = DesiredTimeScale; Log($"TimeScale = {DesiredTimeScale:0.00}x"); }
                    break;
                case "gravity":
                    if (move != null && float.TryParse(arg, out float gr)) { _ovrGravity = Mathf.Clamp(gr, 0.05f, 3f); move.gravityScaleOverride = _ovrGravity; _hasCustomOverrides = true; Log($"Gravity = {_ovrGravity:0.00}x"); }
                    break;
                case "speed":
                    if (move != null && float.TryParse(arg, out float sp)) { _ovrSpeed = Mathf.Clamp(sp, 0.25f, 4f); move.moveSpeedScale = _ovrSpeed; _hasCustomOverrides = true; Log($"MoveSpeed = {_ovrSpeed:0.00}x"); }
                    break;
                case "jump":
                    if (move != null && float.TryParse(arg, out float jp)) { _ovrJump = Mathf.Clamp(jp, 4f, 30f); move.jumpSpeed = _ovrJump; _hasCustomOverrides = true; Log($"JumpSpeed = {_ovrJump:0.0}"); }
                    break;
                case "dmg":
                    if (wc != null && float.TryParse(arg, out float dm)) { _ovrDmg = Mathf.Clamp(dm, 0.1f, 10f); wc.damageMultiplier = _ovrDmg; _hasCustomOverrides = true; Log($"DamageMult = {_ovrDmg:0.00}x"); }
                    break;
                case "kb":
                    if (wc != null && float.TryParse(arg, out float kb)) { _ovrKnockback = Mathf.Clamp(kb, 0.1f, 10f); wc.knockbackMultiplier = _ovrKnockback; _hasCustomOverrides = true; Log($"Knockback = {_ovrKnockback:0.00}x"); }
                    break;
                case "fov":
                    if (move != null && float.TryParse(arg, out float fv)) { _ovrFov = Mathf.Clamp(fv, 60f, 140f); move.baseFov = _ovrFov; _hasCustomOverrides = true; Log($"FOV = {_ovrFov:0}"); }
                    break;
                case "firerate":
                    if (wc != null && float.TryParse(arg, out float fr)) { _fireRateMult = Mathf.Clamp(fr, 0.2f, 6f); wc.fireRateScale = 1f / _fireRateMult; _hasCustomOverrides = true; Log($"FireRate = {_fireRateMult:0.00}x"); }
                    break;
                case "tp":
                    TeleportToOpponent(mgr);
                    break;
                case "summon":
                    SummonBotToLocal(mgr);
                    break;
                case "telemetry":
                    if (mgr != null) { mgr.DebugTelemetryEnabled = !mgr.DebugTelemetryEnabled; Log($"Telemetry = {mgr.DebugTelemetryEnabled}"); }
                    break;
                case "freeze":
                    if (bot != null) { bot.isFrozen = !bot.isFrozen; Log($"BotFrozen = {bot.isFrozen}"); }
                    break;
                case "storm":
                    mgr?.TriggerSuddenDeathNow();
                    Log("Cyber Storm triggered");
                    break;
                case "map":
                    if (mgr != null && int.TryParse(arg, out int mIdx))
                    {
                        ArenaMapId id = (ArenaMapId)Mathf.Clamp(mIdx, 0, ArenaMapBuilder.AllMaps.Length - 1);
                        mgr.HotSwapArenaLive(id);
                        Log($"Swapped map to {ArenaMapBuilder.AllMaps[(int)id].name}");
                    }
                    else if (mgr != null)
                    {
                        mgr.HotSwapRandomArenaLive();
                        Log("Swapped to random arena");
                    }
                    break;
                case "reset":
                    ResetConsoleDefaults();
                    break;
                default:
                    Log($"Unknown cmd '{cmd}' — type 'help'");
                    break;
            }
        }

        private static bool TryParseWeapon(string s, out WeaponSlot slot)
        {
            switch (s)
            {
                case "pistol": slot = WeaponSlot.Pistol; return true;
                case "rail":
                case "railgun": slot = WeaponSlot.Railgun; return true;
                case "rocket": slot = WeaponSlot.RocketLauncher; return true;
                case "sg":
                case "shotgun": slot = WeaponSlot.Shotgun; return true;
                case "smg": slot = WeaponSlot.SMG; return true;
                case "lg":
                case "lightning": slot = WeaponSlot.LightningGun; return true;
                case "arrow":
                case "bow": slot = WeaponSlot.GrenadeLauncher; return true;
                case "disc": slot = WeaponSlot.DiscLauncher; return true;
                default: slot = WeaponSlot.Pistol; return false;
            }
        }

        private static bool TryParseMelee(string s, out MeleeType melee)
        {
            switch (s)
            {
                case "knife": melee = MeleeType.Knife; return true;
                case "katana": melee = MeleeType.Katana; return true;
                case "hammer": melee = MeleeType.Hammer; return true;
                case "shield": melee = MeleeType.Shield; return true;
                default: melee = MeleeType.Katana; return false;
            }
        }

        private void DrawRect(Rect r, Color c)
        {
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = prev;
        }
    }
}
