using System;
using UnityEngine;

namespace LowFiArena
{
    public enum GameBindAction
    {
        MoveForward = 0,
        MoveBack = 1,
        MoveLeft = 2,
        MoveRight = 3,
        Jump = 4,
        Crouch = 5,
        AirDash = 6,
        GrappleHook = 7,
        Fire = 8,
        AimAds = 9,
        Weapon1 = 10,
        Weapon2 = 11,
        MeleeSlot = 12,
        QuickSwitch = 13,
        QuickMelee = 14,
        SwapPickup = 15,
        FragGrenade = 16,
        ImpulseGrenade = 17,
        VortexGrenade = 18,
        PlantTripmine = 19,
        Scoreboard = 20,
        OpenChat = 21,
        PushToTalkVoip = 22,
        TimeTrialReset = 23,
        KillcamTogglePov = 24,
        Taunt1 = 25,
        Taunt2 = 26,
        Taunt3 = 27,
        Taunt4 = 28
    }

    public struct KeybindInfo
    {
        public GameBindAction action;
        public string label;
        public string category;
        public KeyCode defaultKey;
    }

    /// <summary>
    /// Stores customizable keyboard and mouse bindings with PlayerPrefs persistence
    /// and clean HUD display formatting.
    /// </summary>
    public static class KeybindsConfig
    {
        private const string PrefPrefix = "LowFi_Bind_";

        public static readonly KeybindInfo[] All =
        {
            new KeybindInfo { action = GameBindAction.MoveForward, label = "Move Forward", category = "MOVEMENT", defaultKey = KeyCode.W },
            new KeybindInfo { action = GameBindAction.MoveBack, label = "Move Backward", category = "MOVEMENT", defaultKey = KeyCode.S },
            new KeybindInfo { action = GameBindAction.MoveLeft, label = "Strafe Left", category = "MOVEMENT", defaultKey = KeyCode.A },
            new KeybindInfo { action = GameBindAction.MoveRight, label = "Strafe Right", category = "MOVEMENT", defaultKey = KeyCode.D },
            new KeybindInfo { action = GameBindAction.Jump, label = "Jump / Bhop / Wall-Kick", category = "MOVEMENT", defaultKey = KeyCode.Space },
            new KeybindInfo { action = GameBindAction.Crouch, label = "Crouch", category = "MOVEMENT", defaultKey = KeyCode.LeftControl },
            new KeybindInfo { action = GameBindAction.AirDash, label = "Directional Air-Dash", category = "MOVEMENT", defaultKey = KeyCode.X },
            new KeybindInfo { action = GameBindAction.GrappleHook, label = "Grapple Hook", category = "MOVEMENT", defaultKey = KeyCode.LeftShift },

            new KeybindInfo { action = GameBindAction.Fire, label = "Fire / Melee Primary", category = "WEAPONS & COMBAT", defaultKey = KeyCode.Mouse0 },
            new KeybindInfo { action = GameBindAction.AimAds, label = "ADS / Scope / Parry", category = "WEAPONS & COMBAT", defaultKey = KeyCode.Mouse1 },
            new KeybindInfo { action = GameBindAction.Weapon1, label = "Weapon Slot 1", category = "WEAPONS & COMBAT", defaultKey = KeyCode.Alpha1 },
            new KeybindInfo { action = GameBindAction.Weapon2, label = "Weapon Slot 2", category = "WEAPONS & COMBAT", defaultKey = KeyCode.Alpha2 },
            new KeybindInfo { action = GameBindAction.MeleeSlot, label = "Equip Melee", category = "WEAPONS & COMBAT", defaultKey = KeyCode.Alpha3 },
            new KeybindInfo { action = GameBindAction.QuickSwitch, label = "Quick Switch Weapon", category = "WEAPONS & COMBAT", defaultKey = KeyCode.Q },
            new KeybindInfo { action = GameBindAction.QuickMelee, label = "Quick Melee Swing", category = "WEAPONS & COMBAT", defaultKey = KeyCode.V },
            new KeybindInfo { action = GameBindAction.SwapPickup, label = "Swap Ground Weapon", category = "WEAPONS & COMBAT", defaultKey = KeyCode.E },

            new KeybindInfo { action = GameBindAction.FragGrenade, label = "Throw Frag Grenade", category = "GADGETS & GRENADES", defaultKey = KeyCode.G },
            new KeybindInfo { action = GameBindAction.ImpulseGrenade, label = "Throw Impulse Grenade", category = "GADGETS & GRENADES", defaultKey = KeyCode.F },
            new KeybindInfo { action = GameBindAction.VortexGrenade, label = "Throw Vortex Grenade", category = "GADGETS & GRENADES", defaultKey = KeyCode.B },
            new KeybindInfo { action = GameBindAction.PlantTripmine, label = "Plant Laser Tripmine", category = "GADGETS & GRENADES", defaultKey = KeyCode.T },

            new KeybindInfo { action = GameBindAction.Scoreboard, label = "Hold Scoreboard", category = "COMMS & UTILITY", defaultKey = KeyCode.Tab },
            new KeybindInfo { action = GameBindAction.OpenChat, label = "Open Text Chat", category = "COMMS & UTILITY", defaultKey = KeyCode.Y },
            new KeybindInfo { action = GameBindAction.PushToTalkVoip, label = "VOIP Push-To-Talk", category = "COMMS & UTILITY", defaultKey = KeyCode.Z },
            new KeybindInfo { action = GameBindAction.TimeTrialReset, label = "Restart Time Trial", category = "COMMS & UTILITY", defaultKey = KeyCode.R },
            new KeybindInfo { action = GameBindAction.KillcamTogglePov, label = "Killcam Toggle Angle", category = "COMMS & UTILITY", defaultKey = KeyCode.C },
            new KeybindInfo { action = GameBindAction.Taunt1, label = "Quick Taunt 1", category = "COMMS & UTILITY", defaultKey = KeyCode.F1 },
            new KeybindInfo { action = GameBindAction.Taunt2, label = "Quick Taunt 2", category = "COMMS & UTILITY", defaultKey = KeyCode.F2 },
            new KeybindInfo { action = GameBindAction.Taunt3, label = "Quick Taunt 3", category = "COMMS & UTILITY", defaultKey = KeyCode.F3 },
            new KeybindInfo { action = GameBindAction.Taunt4, label = "Quick Taunt 4", category = "COMMS & UTILITY", defaultKey = KeyCode.F4 }
        };

        private static KeyCode[] _keys;

        public static void EnsureLoaded()
        {
            if (_keys != null) return;
            _keys = new KeyCode[All.Length];
            for (int i = 0; i < All.Length; i++)
            {
                int saved = PlayerPrefs.GetInt(PrefPrefix + All[i].action, (int)All[i].defaultKey);
                _keys[i] = Enum.IsDefined(typeof(KeyCode), saved) ? (KeyCode)saved : All[i].defaultKey;
            }
        }

        public static KeyCode GetBind(GameBindAction action)
        {
            EnsureLoaded();
            return _keys[(int)action];
        }

        public static void SetBind(GameBindAction action, KeyCode key)
        {
            EnsureLoaded();
            _keys[(int)action] = key;
            PlayerPrefs.SetInt(PrefPrefix + action, (int)key);
            PlayerPrefs.Save();
        }

        public static void ResetAllDefaults()
        {
            EnsureLoaded();
            for (int i = 0; i < All.Length; i++)
            {
                _keys[i] = All[i].defaultKey;
                PlayerPrefs.SetInt(PrefPrefix + All[i].action, (int)All[i].defaultKey);
            }
            PlayerPrefs.Save();
        }

        public static bool GetKey(GameBindAction action) => Input.GetKey(GetBind(action));
        public static bool GetKeyDown(GameBindAction action) => Input.GetKeyDown(GetBind(action));

        public static string ShortLabel(GameBindAction action) => FormatKey(GetBind(action));

        public static string FormatKey(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.Mouse0: return "LMB";
                case KeyCode.Mouse1: return "RMB";
                case KeyCode.Mouse2: return "MMB";
                case KeyCode.Mouse3: return "M4";
                case KeyCode.Mouse4: return "M5";
                case KeyCode.LeftShift: return "SHIFT";
                case KeyCode.RightShift: return "RSHIFT";
                case KeyCode.LeftControl: return "CTRL";
                case KeyCode.RightControl: return "RCTRL";
                case KeyCode.LeftAlt: return "ALT";
                case KeyCode.RightAlt: return "RALT";
                case KeyCode.Space: return "SPACE";
                case KeyCode.Tab: return "TAB";
                case KeyCode.Return:
                case KeyCode.KeypadEnter: return "ENTER";
                case KeyCode.Alpha0: return "0";
                case KeyCode.Alpha1: return "1";
                case KeyCode.Alpha2: return "2";
                case KeyCode.Alpha3: return "3";
                case KeyCode.Alpha4: return "4";
                case KeyCode.Alpha5: return "5";
                case KeyCode.Alpha6: return "6";
                case KeyCode.Alpha7: return "7";
                case KeyCode.Alpha8: return "8";
                case KeyCode.Alpha9: return "9";
                default: return key.ToString().ToUpperInvariant();
            }
        }
    }
}
