using System;
using System.IO;
using UnityEngine;

namespace Rantau.Core
{
    public static class SaveLoadSystem
    {
        static string FilePath => Path.Combine(Application.persistentDataPath, "slot0.sav");

        public static void Save(GameState state)
        {
            // Tulis ke file sementara dulu, supaya save lama selamat bila proses mati di tengah jalan.
            var temp = FilePath + ".tmp";
            try
            {
                File.WriteAllBytes(temp, SaveCodec.Encode(state));
                if (File.Exists(FilePath)) File.Replace(temp, FilePath, null);
                else File.Move(temp, FilePath);
            }
            catch (IOException e) { Debug.LogError("Gagal menyimpan: " + e.Message); }
        }

        /// <param name="corrupt">True bila ada save yang rusak; file-nya disisihkan, tidak dihapus.</param>
        public static GameState Load(out bool corrupt)
        {
            corrupt = false;
            if (!File.Exists(FilePath)) return null;
            try { return SaveCodec.Decode(File.ReadAllBytes(FilePath)); }
            catch (Exception e)
            {
                Debug.LogWarning("Save tidak bisa dibaca: " + e.Message);
                corrupt = true;
                var aside = FilePath + ".rusak-" + DateTime.Now.ToString("yyyyMMddHHmmss");
                File.Move(FilePath, aside);
                return null;
            }
        }
    }
}
