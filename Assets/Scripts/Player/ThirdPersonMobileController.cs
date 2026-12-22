using UnityEngine;
using UnityEngine.InputSystem;

namespace Rantau.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonMobileController : MonoBehaviour
    {
        const float WalkSpeed = 4.5f, TurnSpeed = 720f, Gravity = -20f;

        CharacterController body;
        Transform cam;
        InputAction keyboardMove;
        float fall;

        /// <summary>Diisi joystick virtual, panjang maksimal 1.</summary>
        public Vector2 TouchMove { get; set; }
        public bool Locked { get; set; }

        public static ThirdPersonMobileController Create(Vector3 position, Material material)
        {
            var root = new GameObject("Player");
            root.transform.position = position;
            var controller = root.AddComponent<CharacterController>();
            controller.height = 2;
            controller.radius = 0.4f;
            var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(visual.GetComponent<Collider>());
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = new Vector3(0.8f, 1, 0.8f);
            if (material != null) visual.GetComponent<Renderer>().sharedMaterial = material;
            return root.AddComponent<ThirdPersonMobileController>();
        }

        void Awake()
        {
            body = GetComponent<CharacterController>();
            // Keyboard/gamepad untuk uji coba di Editor.
            keyboardMove = new InputAction("Move", InputActionType.Value, "<Gamepad>/leftStick");
            keyboardMove.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        }

        void OnEnable() => keyboardMove.Enable();
        void OnDisable() => keyboardMove.Disable();
        void OnDestroy() => keyboardMove.Dispose();

        void Update()
        {
            if (cam == null)
            {
                if (Camera.main == null) return;
                cam = Camera.main.transform;
            }
            var input = Locked ? Vector2.zero : Vector2.ClampMagnitude(TouchMove + keyboardMove.ReadValue<Vector2>(), 1);
            var move = Quaternion.Euler(0, cam.eulerAngles.y, 0) * new Vector3(input.x, 0, input.y);
            if (move.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(move), TurnSpeed * Time.deltaTime);
            fall = body.isGrounded ? -2 : fall + Gravity * Time.deltaTime;
            body.Move((move * WalkSpeed + Vector3.up * fall) * Time.deltaTime);
        }
    }
}
