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
        MaterialLibrary materials;
        ThirdPersonMobileController player;
        InteractionSensor sensor;
        DayNightCycle dayNight;
        CityBuilder city;

        void Awake()
        {
            // 60 FPS; turun ke 30 bila layar tidak mendukung atau perangkat berkelas rendah.
            QualitySettings.vSyncCount = 0;
            var highQuality = SystemInfo.systemMemorySize >= 3500;
            Application.targetFrameRate = highQuality ? 60 : 30;

            var catalog = GameCatalog.Load(ReadResource);
            if (Debug.isDebugBuild)
                foreach (var e in catalog.Validate()) Debug.LogError("GameData: " + e);

            session = new GameSession(catalog, SaveLoadSystem.Load(out var corrupt));
            session.Checkpoint += Save;

            session.CityChanged += LoadCity;

            materials = new MaterialLibrary();
            player = ThirdPersonMobileController.Create(session, materials);
            var cam = CameraOrbitController.Create(player);
            dayNight = DayNightCycle.Create(session, materials, cam.Camera, player.transform, highQuality);
            var hud = MobileHud.Create(session, player, cam);
            sensor = player.gameObject.AddComponent<InteractionSensor>();
            sensor.Init(session, hud);
            LoadCity();
            if (corrupt) hud.ShowNotice(catalog.Text("save.corrupt"));
        }

        void LoadCity()
        {
            city?.Destroy();
            city = new CityBuilder(session.City, materials);
            player.Teleport(CityBuilder.ToVector(session.City.playerSpawn));
            dayNight.SetCity(city);
            sensor.SetCity(city);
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
