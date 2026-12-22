using UnityEngine;

namespace Rantau.Player
{
    public sealed class CameraOrbitController : MonoBehaviour
    {
        const float Distance = 7f, Radius = 0.25f, DegreesPerScreenHeight = 220f;

        readonly RaycastHit[] hits = new RaycastHit[8];
        Transform target;
        float yaw, pitch = 20;

        public Camera Camera { get; private set; }

        public static CameraOrbitController Create(Transform target)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var orbit = go.AddComponent<CameraOrbitController>();
            orbit.Camera = go.AddComponent<Camera>();
            orbit.Camera.fieldOfView = 55;
            orbit.Camera.farClipPlane = 120;
            go.AddComponent<AudioListener>();
            orbit.target = target;
            return orbit;
        }

        /// <param name="pixels">Geseran jari; dinormalkan ke tinggi layar supaya sama di semua resolusi.</param>
        public void Look(Vector2 pixels)
        {
            var d = pixels * (DegreesPerScreenHeight / Screen.height);
            yaw += d.x;
            pitch = Mathf.Clamp(pitch - d.y, -5, 65);
        }

        void LateUpdate()
        {
            var rotation = Quaternion.Euler(pitch, yaw, 0);
            var pivot = target.position + Vector3.up * 0.8f;
            var back = rotation * Vector3.back;
            var distance = Distance;
            // Maju bila terhalang tembok, abaikan tubuh pemain sendiri.
            var n = Physics.SphereCastNonAlloc(pivot, Radius, back, hits, Distance);
            for (var i = 0; i < n; i++)
                if (hits[i].distance > 0 && hits[i].transform.root != target.root)
                    distance = Mathf.Min(distance, hits[i].distance);
            transform.SetPositionAndRotation(pivot + back * Mathf.Max(distance, 1f), rotation);
        }
    }
}
