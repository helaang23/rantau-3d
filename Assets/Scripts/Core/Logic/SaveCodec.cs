using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

namespace Rantau.Core
{
    /// <summary>
    /// JSON + AES-CBC + HMAC. Kunci ikut terkirim di APK, jadi ini pencegah edit iseng dan
    /// pendeteksi file rusak, bukan keamanan sungguhan.
    /// Format: [16 IV][32 HMAC][ciphertext]
    /// </summary>
    public static class SaveCodec
    {
        static readonly byte[] EncKey = Derive("rantau3d.save.enc.v1");
        static readonly byte[] MacKey = Derive("rantau3d.save.mac.v1");

        static byte[] Derive(string label)
        {
            using (var sha = SHA256.Create()) return sha.ComputeHash(Encoding.UTF8.GetBytes(label));
        }

        public static byte[] Encode(GameState state)
        {
            var plain = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(state));
            using (var aes = Aes.Create())
            {
                aes.Key = EncKey;
                aes.GenerateIV();
                byte[] cipher;
                using (var enc = aes.CreateEncryptor()) cipher = enc.TransformFinalBlock(plain, 0, plain.Length);
                var result = new byte[48 + cipher.Length];
                Buffer.BlockCopy(aes.IV, 0, result, 0, 16);
                Buffer.BlockCopy(Mac(aes.IV, cipher), 0, result, 16, 32);
                Buffer.BlockCopy(cipher, 0, result, 48, cipher.Length);
                return result;
            }
        }

        /// <exception cref="InvalidDataException">File rusak atau diubah.</exception>
        public static GameState Decode(byte[] data)
        {
            if (data == null || data.Length < 64) throw new InvalidDataException("Save terlalu pendek.");
            var iv = new byte[16];
            var cipher = new byte[data.Length - 48];
            Buffer.BlockCopy(data, 0, iv, 0, 16);
            Buffer.BlockCopy(data, 48, cipher, 0, cipher.Length);
            var mac = Mac(iv, cipher);
            var diff = 0;
            for (var i = 0; i < 32; i++) diff |= mac[i] ^ data[16 + i];
            if (diff != 0) throw new InvalidDataException("Save rusak atau sudah diubah.");
            using (var aes = Aes.Create())
            {
                aes.Key = EncKey;
                aes.IV = iv;
                using (var dec = aes.CreateDecryptor())
                {
                    var state = JsonConvert.DeserializeObject<GameState>(
                        Encoding.UTF8.GetString(dec.TransformFinalBlock(cipher, 0, cipher.Length)));
                    if (state.version > GameState.CurrentVersion)
                        throw new InvalidDataException("Save berasal dari versi game yang lebih baru.");
                    return state;
                }
            }
        }

        static byte[] Mac(byte[] iv, byte[] cipher)
        {
            var all = new byte[iv.Length + cipher.Length];
            Buffer.BlockCopy(iv, 0, all, 0, iv.Length);
            Buffer.BlockCopy(cipher, 0, all, iv.Length, cipher.Length);
            using (var h = new HMACSHA256(MacKey)) return h.ComputeHash(all);
        }
    }
}
