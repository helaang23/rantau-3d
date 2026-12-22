using System;

namespace Rantau.Player
{
    [Serializable]
    public class VehicleSpec
    {
        public string id;
        public string name;
        /// <summary>bebek | matic</summary>
        public string type;
        public string color;
        /// <summary>Satuan m/s dan m/s².</summary>
        public float maxSpeed, acceleration, braking;
        /// <summary>Derajat per detik saat pelan; berkurang saat kencang.</summary>
        public float turnRate;
    }

    /// <summary>Fisika arkade motor. Angka murni supaya bisa diuji tanpa Unity.</summary>
    public static class MotorPhysics
    {
        /// <param name="throttle">0..1; nol berarti mengerem.</param>
        public static float Speed(VehicleSpec v, float speed, float throttle, float dt)
        {
            var target = v.maxSpeed * Math.Max(0, Math.Min(1, throttle));
            return target > speed ? Math.Min(target, speed + v.acceleration * dt) : Math.Max(target, speed - v.braking * dt);
        }

        /// <summary>Motor yang diam tidak bisa berputar di tempat; motor yang kencang berbelok lebih lebar.</summary>
        public static float TurnRate(VehicleSpec v, float speed)
        {
            var grip = Math.Min(1, speed / 2f);
            var fast = v.maxSpeed <= 0 ? 0 : Math.Min(1, speed / v.maxSpeed);
            return v.turnRate * grip * (1 - 0.6f * fast);
        }
    }

    /// <summary>Napas untuk sprint dan dash. Kapasitasnya ditentukan statistik Stamina.</summary>
    public sealed class SprintMeter
    {
        const float RecoverPerSecond = 0.8f, ResumeAt = 0.25f;
        float used;
        bool exhausted;

        /// <summary>Detik sprint penuh: 3 detik di Stamina 0, 9 detik di Stamina 100.</summary>
        public static float Capacity(int stamina) => 3 + 0.06f * stamina;

        public float Fraction(int stamina) => 1 - Math.Min(1, used / Capacity(stamina));

        /// <returns>True bila sprint boleh berjalan pada frame ini.</returns>
        public bool Tick(bool wantsSprint, int stamina, float dt)
        {
            var capacity = Capacity(stamina);
            if (exhausted && Fraction(stamina) >= ResumeAt) exhausted = false;
            if (wantsSprint && !exhausted)
            {
                used = Math.Min(capacity, used + dt);
                if (used >= capacity) exhausted = true;
                return true;
            }
            used = Math.Max(0, used - RecoverPerSecond * dt);
            return false;
        }

        public bool TrySpend(float seconds, int stamina)
        {
            if (exhausted || used + seconds > Capacity(stamina)) return false;
            used += seconds;
            return true;
        }
    }
}
