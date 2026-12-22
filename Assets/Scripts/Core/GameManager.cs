using Rantau.Player;
using Rantau.UI;
using Rantau.World;
using UnityEngine;

namespace Rantau.Core
{
    /// <summary>Satu-satunya komponen di scene Main. Merakit dunia, pemain, dan HUD dari GameData.</summary>
    public sealed class GameManager : MonoBehaviour
    {
        GameSession session;

        void Awake()
        {
            // 60 FPS; turun ke 30 bila layar tidak mendukung atau perangkat berkelas rendah.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = SystemInfo.systemMemorySize < 3500 ? 30 : 60;

            var catalog = GameCatalog.Load(ReadResource);
            if (Debug.isDebugBuild)
                foreach (var e in catalog.Validate()) Debug.LogError("GameData: " + e);

            session = new GameSession(catalog, SaveLoadSystem.Load(out var corrupt));
            session.Checkpoint += Save;

            var city = CityBuilder.Build(catalog.City, transform);
            var spawn = CityBuilder.ToVector(catalog.City.playerSpawn);
            var player = ThirdPersonMobileController.Create(spawn, city.CreateMaterial(new Color(0.95f, 0.95f, 0.98f)));
            var cam = CameraOrbitController.Create(player.transform);
            WeatherDayNightCycle.Create(session, cam.Camera);

            var hud = MobileHud.Create(session, player, cam);
            player.gameObject.AddComponent<InteractionSensor>().Init(session, city, hud);
            if (corrupt) hud.ShowNotice(catalog.Text("save.corrupt"));
        }

        static string ReadResource(string path)
        {
            var asset = Resources.Load<TextAsset>("GameData/" + path);
            if (asset == null) throw new System.IO.FileNotFoundException("GameData/" + path + ".json tidak ada");
            return asset.text;
        }

        void Save() => SaveLoadSystem.Save(session.State);

        // Android bisa mematikan aplikasi di latar belakang tanpa memanggil OnApplicationQuit.
        // Jangan simpan di tengah dialog/ujian: efek yang sudah jalan akan terulang saat dimuat.
        void OnApplicationPause(bool paused)
        {
            if (paused && session != null && session.Screen == null) Save();
        }
    }
}
