using Beacon.World;
using UnityEngine;

namespace Beacon.Player
{
    /// <summary>
    /// Walking, looking and ladder climbing. The transform pivot is at the feet.
    /// Ladder controls: forward climbs, forward while looking down descends, back at the bottom steps off,
    /// forward at the top while facing the structure steps onto the landing.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(PlayerInputReader))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] Transform cameraPivot;

        [Header("Walking")]
        [SerializeField] float walkSpeed = 2.4f;
        [SerializeField] float sprintSpeed = 4.2f;
        [SerializeField] float acceleration = 10f;
        [SerializeField] float gravity = 20f;

        [Header("Looking")]
        [SerializeField] float mouseSensitivity = 0.08f;
        [SerializeField] float stickSensitivity = 140f;
        [SerializeField] float maxPitch = 85f;

        [Header("Climbing")]
        [SerializeField] float climbSpeed = 2f;
        [SerializeField] float lookDownToDescend = 40f;

        [Header("Head Bob")]
        [SerializeField] float bobAmplitude = 0.03f;
        [SerializeField] float bobFrequency = 1.9f;

        readonly Collider[] overlaps = new Collider[8];
        CharacterController body;
        PlayerInputReader input;
        Vector3 velocity;
        Vector3 pivotRest;
        float pitch;
        float bobPhase;
        float ladderCooldown;

        public bool IsClimbing { get; private set; }

        /// <summary>0..1, pushed in by <see cref="Fatigue"/>: the run fades into a walk, legs and arms slow, the head sways.</summary>
        public float Weariness { get; set; }

        float Slowdown => 1f - 0.3f * Weariness * Weariness;

        /// <summary>Development fly mode: no gravity, no collisions, moves where you look.</summary>
        public bool Noclip
        {
            get => !body.enabled;
            set
            {
                body.enabled = !value;
                velocity = Vector3.zero;
            }
        }

        public float NoclipSpeed { get; set; } = 20f;

        /// <summary>Moves the player instantly, keeping physics in step.</summary>
        public void Teleport(Vector3 feet)
        {
            transform.position = feet;
            velocity = Vector3.zero;
            Physics.SyncTransforms();
        }

        void Awake()
        {
            body = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputReader>();
            pivotRest = cameraPivot.localPosition;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Look(dt);

            if (Noclip)
            {
                var direction = cameraPivot.forward * input.Move.y + transform.right * input.Move.x;
                transform.position += Vector3.ClampMagnitude(direction, 1f) * (NoclipSpeed * (input.Sprint ? 4f : 1f) * dt);
                return;
            }

            ladderCooldown -= dt;
            var ladder = ladderCooldown > 0f ? null : FindLadder();
            IsClimbing = ladder != null;
            if (IsClimbing) Climb(ladder, dt);
            else Walk(dt);

            Bob(dt);
        }

        void Look(float dt)
        {
            var delta = input.MouseLook * mouseSensitivity + input.StickLook * (stickSensitivity * dt);
            transform.Rotate(0f, delta.x, 0f);
            pitch = Mathf.Clamp(pitch - delta.y, -maxPitch, maxPitch);
            float sway = Weariness * Weariness * 2.5f * Mathf.Sin(Time.time * 0.7f);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, sway);
        }

        void Walk(float dt)
        {
            var wish = transform.TransformDirection(new Vector3(input.Move.x, 0f, input.Move.y));
            float speed = input.Sprint ? Mathf.Lerp(sprintSpeed, walkSpeed, Weariness) : walkSpeed;
            wish = Vector3.ClampMagnitude(wish, 1f) * (speed * Slowdown);

            var horizontal = Vector3.MoveTowards(new Vector3(velocity.x, 0f, velocity.z), wish, acceleration * dt);
            float vertical = body.isGrounded ? -1f : velocity.y - gravity * dt;
            velocity = new Vector3(horizontal.x, vertical, horizontal.z);
            body.Move(velocity * dt);
        }

        void Climb(Ladder ladder, float dt)
        {
            float feet = transform.position.y;
            float push = input.Move.y;
            float direction = pitch > lookDownToDescend ? -1f : 1f;
            float vertical = push * direction * climbSpeed * Slowdown;
            bool facingStructure = Vector3.Dot(transform.forward, -ladder.Outward) > 0.3f;

            // Top: step onto the landing, or refuse to climb past it.
            if (feet >= ladder.TopY && vertical > 0f)
            {
                if (facingStructure)
                {
                    Move(-ladder.Outward * walkSpeed + Vector3.up * climbSpeed, dt);
                    return;
                }
                vertical = 0f;
            }

            // Bottom: stepping back off the ladder.
            if (body.isGrounded && vertical < 0f)
            {
                ladderCooldown = 0.5f;
                velocity = ladder.Outward * walkSpeed;
                body.Move(velocity * dt);
                return;
            }

            // Hold the climber on the ladder line while moving vertically.
            var toLine = ladder.ClimbPoint(transform.position) - transform.position;
            var snap = Vector3.ClampMagnitude(toLine, 4f * dt) / dt;
            Move(snap + Vector3.up * vertical, dt);
        }

        void Move(Vector3 newVelocity, float dt)
        {
            velocity = newVelocity;
            body.Move(velocity * dt);
            bobPhase = 0f;
        }

        Ladder FindLadder()
        {
            float radius = body.radius;
            var bottom = transform.position + Vector3.up * radius;
            var top = transform.position + Vector3.up * (body.height - radius);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, overlaps, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
                if (overlaps[i].isTrigger && overlaps[i].TryGetComponent(out Ladder ladder)) return ladder;
            return null;
        }

        void Bob(float dt)
        {
            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            bool walking = !IsClimbing && body.isGrounded && speed > 0.2f;
            bobPhase = walking ? bobPhase + dt * bobFrequency * speed / walkSpeed * Mathf.PI * 2f : 0f;
            var target = pivotRest + Vector3.up * (Mathf.Sin(bobPhase) * bobAmplitude * (1f + 2f * Weariness * Weariness));
            cameraPivot.localPosition = Vector3.Lerp(cameraPivot.localPosition, target, 12f * dt);
        }
    }
}
