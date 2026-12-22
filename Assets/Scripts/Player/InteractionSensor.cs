using Rantau.Core;
using Rantau.UI;
using Rantau.World;
using UnityEngine;

namespace Rantau.Player
{
    /// <summary>Mencari objek interaktif terdekat dan menawarkannya di tombol HUD.</summary>
    public sealed class InteractionSensor : MonoBehaviour
    {
        const float Range = 2.5f, Interval = 0.1f;

        GameSession session;
        CityBuilder city;
        MobileHud hud;
        float next;

        public void Init(GameSession session, MobileHud hud)
        {
            this.session = session;
            this.hud = hud;
        }

        public void SetCity(CityBuilder value) { city = value; hud.SetTarget(null); }

        void Update()
        {
            if (city == null || Time.time < next) return;
            next = Time.time + Interval;
            WorldObject best = null;
            var bestSqr = Range * Range;
            if (session.Screen == null)
                foreach (var (data, body) in city.Interactables)
                {
                    // Jarak ke permukaan, bukan ke pusat, supaya gedung besar tetap terjangkau.
                    var d = (body.ClosestPoint(transform.position) - transform.position).sqrMagnitude;
                    if (d < bestSqr) { bestSqr = d; best = data; }
                }
            hud.SetTarget(best);
        }
    }
}
