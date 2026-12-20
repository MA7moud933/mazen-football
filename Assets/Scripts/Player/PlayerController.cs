using UnityEngine;

namespace MazenFootball
{
    public enum PlayerRole { Goalkeeper, Defender, Midfielder, Forward }

    public class PlayerController : MonoBehaviour
    {
        public int TeamIndex { get; private set; }
        public int ShirtNumber { get; private set; }
        public PlayerRole Role { get; private set; }
        public Vector3 HomePosition { get; set; }
        public bool IsGoalkeeper => Role == PlayerRole.Goalkeeper;
        public Vector3 Velocity { get; private set; }
        public IPlayerAnimator Animator { get; private set; }

        [Header("Attributes (tune per player later)")]
        public float pace = 7.2f;
        public float acceleration = 18f;
        public float turnSpeed = 10f;

        private Vector3 _desiredVelocity;
        private bool _sprinting;
        private float _stunTimer;

        public void Initialize(int teamIndex, int shirtNumber, PlayerRole role, Vector3 homePosition, IPlayerAnimator animator)
        {
            TeamIndex = teamIndex;
            ShirtNumber = shirtNumber;
            Role = role;
            HomePosition = homePosition;
            Animator = animator;
            transform.position = homePosition;
            // Slight deterministic variation so the 22 players do not feel identical.
            pace += ((shirtNumber * 37 + teamIndex * 11) % 10 - 5) * 0.07f;
        }

        /// <summary>World-space input: x = pitch length, y = pitch width (z).</summary>
        public void SetMoveInput(Vector2 input, bool sprint)
        {
            if (input.sqrMagnitude > 1f) input.Normalize();
            float speed = pace * (sprint ? 1.38f : 1f);
            _desiredVelocity = new Vector3(input.x, 0f, input.y) * speed;
            _sprinting = sprint && input.sqrMagnitude > 0.05f;
        }

        public void MoveToward(Vector3 target, bool sprint, float arriveRadius = 0.6f)
        {
            Vector3 delta = target - transform.position;
            delta.y = 0f;
            float distance = delta.magnitude;
            if (distance < arriveRadius)
            {
                SetMoveInput(Vector2.zero, false);
                return;
            }
            float throttle = Mathf.Clamp01(distance / 4f);
            Vector3 dir = delta / distance;
            SetMoveInput(new Vector2(dir.x, dir.z) * throttle, sprint && distance > 5f);
        }

        public void Stop() { _desiredVelocity = Vector3.zero; _sprinting = false; }
        public void Stun(float seconds) { _stunTimer = Mathf.Max(_stunTimer, seconds); Stop(); }

        public void Face(Vector3 worldDirection)
        {
            worldDirection.y = 0f;
            if (worldDirection.sqrMagnitude < 0.001f) return;
            Quaternion target = Quaternion.LookRotation(worldDirection.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_stunTimer > 0f)
            {
                _stunTimer -= dt;
                _desiredVelocity = Vector3.zero;
            }

            Velocity = Vector3.MoveTowards(Velocity, _desiredVelocity, acceleration * dt);
            transform.position += Velocity * dt;
            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x, -56f, 56f);
            p.z = Mathf.Clamp(p.z, -37f, 37f);
            p.y = 0f;
            transform.position = p;

            if (Velocity.sqrMagnitude > 0.04f) Face(Velocity);
            if (Animator != null) Animator.SetLocomotion(Mathf.Clamp01(Velocity.magnitude / (pace * 1.38f)), _sprinting);
        }
    }
}
