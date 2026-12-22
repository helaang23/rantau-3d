using UnityEngine;

namespace Rantau.Player
{
    public sealed class CameraOrbitController : MonoBehaviour
    {
        const float WalkDistance = 6.5f, RideDistance = 8.5f, MinDistance = 0.6f, Radius = 0.3f;
        const float DegreesPerScreenHeight = 220, RecenterDelay = 1.5f;

        readonly RaycastHit[] hits = new RaycastHit[16];
        ThirdPersonMobileController player;
        float yaw, pitch = 18, distance = WalkDistance, lastLook = -10;

        public Camera Camera { get; private set; }

        public static CameraOrbitController Create(ThirdPersonMobileController player)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var orbit = go.AddComponent<CameraOrbitController>();
            orbit.Camera = go.AddComponent<Camera>();
            orbit.Camera.fieldOfView = 55;
            orbit.Camera.nearClipPlane = 0.1f;
            orbit.Camera.farClipPlane = 180;
            go.AddComponent<AudioListener>();
            orbit.player = player;
            return orbit;
        }

        /// <param name="pixels">Geseran jari; dinormalkan ke tinggi layar supaya sama di semua resolusi.</param>
        public void Look(Vector2 pixels)
        {
            var d = pixels * (DegreesPerScreenHeight / Screen.height);
            yaw = Mathf.Repeat(yaw + d.x, 360);
            pitch = Mathf.Clamp(pitch - d.y, -10, 70);
            lastLook = Time.time;
        }

        void LateUpdate()
        {
            // Di atas motor, kamera kembali ke belakang pengendara kalau tidak sedang digeser.
            if (player.Riding && player.Speed > 2 && Time.time - lastLook > RecenterDelay)
                yaw = Mathf.LerpAngle(yaw, player.transform.eulerAngles.y, 1 - Mathf.Exp(-1.5f * Time.deltaTime));

            var rotation = Quaternion.Euler(pitch, yaw, 0);
            var pivot = player.transform.position + Vector3.up * 0.7f;
            var free = Clearance(pivot, rotation * Vector3.back, player.Riding ? RideDistance : WalkDistance);
            // Maju seketika supaya tidak pernah tembus dinding, mundur pelan supaya tidak menyentak.
            distance = free < distance ? free : Mathf.Lerp(distance, free, 1 - Mathf.Exp(-5 * Time.deltaTime));
            transform.SetPositionAndRotation(pivot + rotation * Vector3.back * distance, rotation);
        }

        float Clearance(Vector3 pivot, Vector3 back, float max)
        {
            var result = max;
            var n = Physics.SphereCastNonAlloc(pivot, Radius, back, hits, max, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < n; i++)
            {
                if (hits[i].transform == player.transform) continue;
                // distance 0 berarti bola sudah bersentuhan di titik awal, mis. saat pemain menempel ke dinding.
                if (hits[i].distance > 0) result = Mathf.Min(result, hits[i].distance);
                else if (Physics.Raycast(pivot, back, out var near, max) && near.transform != player.transform)
                    result = Mathf.Min(result, near.distance - Radius);
            }
            return Mathf.Max(result, MinDistance);
        }
    }
}
