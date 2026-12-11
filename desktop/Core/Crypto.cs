using System;
using System.Security.Cryptography;
using System.Text;

namespace LinkControl.Core
{
    /// <summary>
    /// AES-256-CBC (PKCS7) + HMAC-SHA256, Encrypt-then-MAC.
    /// Keys: PBKDF2-SHA256(PIN ":" deviceId, salt, 10000) -> 64 bytes.
    /// Layout: [0x10][iv 16][ciphertext N][hmac 32] — HMAC covers 0x10||iv||ciphertext.
    /// </summary>
    internal sealed class SessionCrypto : IDisposable
    {
        private readonly AesCryptoServiceProvider _aes;
        private readonly HMACSHA256 _hmac;
        private readonly object _macLock = new object();

        public byte[] Salt { get; private set; }

        public SessionCrypto(string pin, string deviceId, byte[] salt)
        {
            Salt = salt;
            byte[] material;
            using (Rfc2898DeriveBytes kdf = new Rfc2898DeriveBytes(
                Encoding.UTF8.GetBytes(pin + ":" + deviceId), salt, 10000, HashAlgorithmName.SHA256))
            {
                material = kdf.GetBytes(64);
            }

            byte[] aesKey = new byte[32];
            byte[] macKey = new byte[32];
            Buffer.BlockCopy(material, 0, aesKey, 0, 32);
            Buffer.BlockCopy(material, 32, macKey, 0, 32);

            _aes = new AesCryptoServiceProvider();
            _aes.KeySize = 256;
            _aes.BlockSize = 128;
            _aes.Mode = CipherMode.CBC;
            _aes.Padding = PaddingMode.PKCS7;
            _aes.Key = aesKey;
            _hmac = new HMACSHA256(macKey);

            Array.Clear(material, 0, material.Length);
        }

        public static byte[] NewSalt()
        {
            byte[] salt = new byte[16];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(salt);
            }
            return salt;
        }

        public byte[] Encrypt(byte[] payload)
        {
            byte[] iv = new byte[16];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(iv);
            }

            byte[] cipher;
            // The transmitted IV must be the one actually used for encryption.
            using (ICryptoTransform enc = _aes.CreateEncryptor(_aes.Key, iv))
            {
                cipher = enc.TransformFinalBlock(payload, 0, payload.Length);
            }

            byte[] packet = new byte[1 + 16 + cipher.Length + 32];
            packet[0] = Msg.Envelope;
            Buffer.BlockCopy(iv, 0, packet, 1, 16);
            Buffer.BlockCopy(cipher, 0, packet, 17, cipher.Length);
            byte[] mac;
            lock (_macLock)
            {
                mac = _hmac.ComputeHash(packet, 0, 17 + cipher.Length);
            }
            Buffer.BlockCopy(mac, 0, packet, 17 + cipher.Length, 32);
            return packet;
        }

        public byte[] Decrypt(byte[] envelope)
        {
            if (envelope == null || envelope.Length < 1 + 16 + 16 + 32) return null;
            if (envelope[0] != Msg.Envelope) return null;

            int cipherLength = envelope.Length - 1 - 16 - 32;
            byte[] mac;
            lock (_macLock)
            {
                mac = _hmac.ComputeHash(envelope, 0, 17 + cipherLength);
            }
            if (!FixedTimeEquals(mac, 0, envelope, 17 + cipherLength, 32)) return null;

            byte[] iv = new byte[16];
            Buffer.BlockCopy(envelope, 1, iv, 0, 16);
            try
            {
                using (ICryptoTransform dec = _aes.CreateDecryptor(_aes.Key, iv))
                {
                    return dec.TransformFinalBlock(envelope, 17, cipherLength);
                }
            }
            catch (CryptographicException)
            {
                return null;
            }
        }

        private static bool FixedTimeEquals(byte[] a, int aOffset, byte[] b, int bOffset, int length)
        {
            int diff = 0;
            for (int i = 0; i < length; i++) diff |= a[aOffset + i] ^ b[bOffset + i];
            return diff == 0;
        }

        public void Dispose()
        {
            _aes.Dispose();
            _hmac.Dispose();
        }
    }
}
