using Rantau.Core;
using Rantau.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rantau.Player
{
    /// <summary>Jalan, lari, sprint, lompat, dash, dan naik motor. Arah selalu relatif terhadap kamera.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonMobileController : MonoBehaviour
    {
        const float WalkSpeed = 2.2f, RunSpeed = 4.8f, SprintSpeed = 7.5f, WalkZone = 0.5f;
        const float TurnSpeed = 720, Gravity = -22, JumpHeight = 1.3f;
        const float DashSpeed = 15, DashTime = 0.18f, DashCost = 1;

        readonly SprintMeter meter = new SprintMeter();
        GameSession session;
        MaterialLibrary materials;
        CharacterController body;
        Transform cam;
        InputAction keyboardMove, keyboardSprint;
        GameObject motor;
        VehicleSpec vehicle;
        float fall, dashLeft;

        /// <summary>Diisi joystick virtual, panjang maksimal 1.</summary>
        public Vector2 TouchMove { get; set; }
        public bool TouchSprint { get; set; }

        public bool Riding => vehicle != null;
        public bool Sprinting { get; private set; }
        public float Speed { get; private set; }
        public float Breath => meter.Fraction(Stamina);
        int Stamina => session.State.stats[Stats.Stamina];

        public static ThirdPersonMobileController Create(GameSession session, MaterialLibrary materials)
        {
            var root = new GameObject("Player");
            var controller = root.AddComponent<CharacterController>();
            controller.height = 2;
            controller.radius = 0.4f;
            var visual = CityBuilder.Primitive(PrimitiveType.Capsule, materials.Solid("#F2F2FA"), false).transform;
            visual.SetParent(root.transform, false);
            visual.localScale = new Vector3(0.8f, 1, 0.8f);
            var player = root.AddComponent<ThirdPersonMobileController>();
            player.session = session;
            player.materials = materials;
            return player;
        }

        void Awake()
        {
            body = GetComponent<CharacterController>();
            // Keyboard/gamepad untuk uji coba di Editor.
            keyboardMove = new InputAction("Move", InputActionType.Value, "<Gamepad>/leftStick");
            keyboardMove.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            keyboardSprint = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            keyboardSprint.AddBinding("<Gamepad>/leftStickPress");
        }

        void OnEnable() { keyboardMove.Enable(); keyboardSprint.Enable(); }
        void OnDisable() { keyboardMove.Disable(); keyboardSprint.Disable(); }
        void OnDestroy() { keyboardMove.Dispose(); keyboardSprint.Dispose(); }

        public void Teleport(Vector3 position)
        {
            // CharacterController menimpa transform.position selama aktif.
            body.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.identity);
            body.enabled = true;
            fall = Speed = 0;
        }

        /// <summary>Satu tombol: dash saat sprint, selain itu lompat.</summary>
        public void JumpOrDash()
        {
            if (Riding || session.Screen != null) return;
            if (Sprinting) { if (dashLeft <= 0 && meter.TrySpend(DashCost, Stamina)) dashLeft = DashTime; }
            else if (body.isGrounded) fall = Mathf.Sqrt(-2 * Gravity * JumpHeight);
        }

        public void ToggleVehicle()
        {
            if (session.Screen != null) return;
            if (Riding) { Dismount(); return; }
            Mount(session.Catalog.Vehicles[session.State.vehicleId]);
        }

        void Mount(VehicleSpec spec)
        {
            vehicle = spec;
            dashLeft = 0;
            motor = BuildMotor(spec);
        }

        void Dismount()
        {
            vehicle = null;
            Speed = 0;
            Destroy(motor);
        }

        GameObject BuildMotor(VehicleSpec spec)
        {
            var root = new GameObject(spec.name);
            root.transform.SetParent(transform, false);
            void Part(PrimitiveType type, string color, Vector3 position, Vector3 scale, float roll = 0)
            {
                var p = CityBuilder.Primitive(type, materials.Solid(color), false).transform;
                p.SetParent(root.transform, false);
                p.localPosition = position;
                p.localScale = scale;
                p.localRotation = Quaternion.Euler(0, 0, roll);
            }
            Part(PrimitiveType.Cylinder, "#1E1E22", new Vector3(0, -.7f, .75f), new Vector3(.6f, .07f, .6f), 90);
            Part(PrimitiveType.Cylinder, "#1E1E22", new Vector3(0, -.7f, -.65f), new Vector3(.6f, .07f, .6f), 90);
            Part(PrimitiveType.Cube, spec.color, new Vector3(0, -.3f, -.4f), new Vector3(.36f, .4f, .95f));
            Part(PrimitiveType.Cube, spec.color, new Vector3(0, -.1f, .62f), new Vector3(.34f, .8f, .16f));
            // Matic berdek rata; bebek punya rangka di tengah.
            Part(PrimitiveType.Cube, spec.color, new Vector3(0, spec.type == "matic" ? -.6f : -.35f, .2f), new Vector3(.3f, .12f, .7f));
            Part(PrimitiveType.Cube, "#1E1E22", new Vector3(0, .32f, .58f), new Vector3(.75f, .06f, .06f));
            return root;
        }

        void Update()
        {
            if (cam == null)
            {
                if (Camera.main == null) return;
                cam = Camera.main.transform;
            }
            // Motor yang diganti lewat HP langsung dipakai.
            if (Riding && vehicle.id != session.State.vehicleId)
            {
                Destroy(motor);
                Mount(session.Catalog.Vehicles[session.State.vehicleId]);
            }

            var free = session.Screen == null;
            var input = free ? Vector2.ClampMagnitude(TouchMove + keyboardMove.ReadValue<Vector2>(), 1) : Vector2.zero;
            var direction = Quaternion.Euler(0, cam.eulerAngles.y, 0) * new Vector3(input.x, 0, input.y);
            var dt = Time.deltaTime;
            var velocity = Riding ? Ride(direction, input.magnitude, dt) : Walk(direction, input.magnitude, free, dt);

            if (body.isGrounded && fall < 0) fall = -2;
            fall += Gravity * dt;
            var before = transform.position;
            body.Move((velocity + Vector3.up * fall) * dt);

            // Menabrak tembok menghentikan motor, bukan membuatnya menekan tembok dengan kecepatan penuh.
            if (Riding && dt > 0)
            {
                var moved = transform.position - before;
                moved.y = 0;
                Speed = Mathf.Min(Speed, moved.magnitude / dt + vehicle.acceleration * dt);
            }
        }

        Vector3 Ride(Vector3 direction, float throttle, float dt)
        {
            Sprinting = false;
            meter.Tick(false, Stamina, dt);
            Speed = MotorPhysics.Speed(vehicle, Speed, throttle, dt);
            if (throttle > 0.05f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction),
                    MotorPhysics.TurnRate(vehicle, Speed) * dt);
            return transform.forward * Speed;
        }

        Vector3 Walk(Vector3 direction, float amount, bool free, float dt)
        {
            var wants = free && amount > 0.1f && (TouchSprint || keyboardSprint.IsPressed());
            Sprinting = meter.Tick(wants, Stamina, dt);
            if (dashLeft > 0)
            {
                dashLeft -= dt;
                Speed = DashSpeed;
                return transform.forward * Speed;
            }
            Speed = amount < 0.05f ? 0 : Sprinting ? SprintSpeed : amount < WalkZone ? WalkSpeed : RunSpeed;
            if (Speed <= 0) return Vector3.zero;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), TurnSpeed * dt);
            return direction.normalized * Speed;
        }
    }
}
