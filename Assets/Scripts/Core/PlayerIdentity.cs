using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Generates a deterministic RFC-4122 UUID derived from the device's hardware identifier
    /// (SystemInfo.deviceUniqueIdentifier) with a PlayerPrefs GUID fallback on unsupported platforms.
    /// </summary>
    public static class PlayerIdentity
    {
        private const string FallbackPrefsKey = "LowFi_FallbackDeviceUuid";
        private const string HardwareSalt = "LowFiArena1v1-HWID-UUID-v1:";
        private static string _cachedUuid;

        public static string PlayerUuid
        {
            get
            {
                if (string.IsNullOrEmpty(_cachedUuid))
                    _cachedUuid = ComputeHardwareUuid();
                return _cachedUuid;
            }
        }

        public static string ShortUuid
        {
            get
            {
                string id = PlayerUuid;
                return id.Length >= 8 ? id.Substring(0, 8).ToUpperInvariant() : id.ToUpperInvariant();
            }
        }

        private static string ComputeHardwareUuid()
        {
            string hwid = SystemInfo.deviceUniqueIdentifier;
            if (string.IsNullOrWhiteSpace(hwid) || hwid == SystemInfo.unsupportedIdentifier)
            {
                hwid = PlayerPrefs.GetString(FallbackPrefsKey, "");
                if (string.IsNullOrEmpty(hwid))
                {
                    hwid = Guid.NewGuid().ToString("N");
                    PlayerPrefs.SetString(FallbackPrefsKey, hwid);
                    PlayerPrefs.Save();
                }
            }

            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(HardwareSalt + hwid));
                byte[] uuidBytes = new byte[16];
                Array.Copy(hash, 0, uuidBytes, 0, 16);

                // Set RFC 4122 version (4) and variant (10xx) bits cleanly
                uuidBytes[6] = (byte)((uuidBytes[6] & 0x0F) | 0x40);
                uuidBytes[8] = (byte)((uuidBytes[8] & 0x3F) | 0x80);

                return string.Format(
                    "{0:x2}{1:x2}{2:x2}{3:x2}-{4:x2}{5:x2}-{6:x2}{7:x2}-{8:x2}{9:x2}-{10:x2}{11:x2}{12:x2}{13:x2}{14:x2}{15:x2}",
                    uuidBytes[0], uuidBytes[1], uuidBytes[2], uuidBytes[3],
                    uuidBytes[4], uuidBytes[5],
                    uuidBytes[6], uuidBytes[7],
                    uuidBytes[8], uuidBytes[9],
                    uuidBytes[10], uuidBytes[11], uuidBytes[12], uuidBytes[13], uuidBytes[14], uuidBytes[15]);
            }
        }
    }
}
