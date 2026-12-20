using UnityEngine;

namespace MazenFootball
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(SphereCollider))]
    public class BallController : MonoBehaviour
    {
        public PlayerController Owner { get; private set; }
        public int LastTouchTeam { get; private set; } = -1;
        public Rigidbody Body { get; private set; }
        public float Radius => 0.22f;

        private float _curve;
        private Transform _visual;

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.mass = 0.43f;
            Body.drag = 0.12f;
            Body.angularDrag = 0.25f;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            _visual = transform.childCount > 0 ? transform.GetChild(0) : transform;
        }

        public void Attach(PlayerController owner)
        {
            Owner = owner;
            if (owner != null) LastTouchTeam = owner.TeamIndex;
            _curve = 0f;
            Body.isKinematic = true;
            Body.velocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            SnapToOwner();
        }

        public void Kick(Vector3 velocity, float curve, int teamIndex)
        {
            Owner = null;
            LastTouchTeam = teamIndex;
            _curve = curve;
            Body.isKinematic = false;
            Body.velocity = velocity;
            Body.angularVelocity = new Vector3(velocity.z, curve * 6f, -velocity.x) * 1.4f;
        }

        public void Place(Vector3 position)
        {
            Owner = null;
            _curve = 0f;
            Body.isKinematic = true;
            Body.velocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            transform.position = position;
        }

        public void Deflect(Vector3 velocity, int teamIndex)
        {
            Kick(velocity, 0f, teamIndex);
        }

        private void FixedUpdate()
        {
            if (Owner != null)
            {
                SnapToOwner();
                return;
            }
            if (!Body.isKinematic && Mathf.Abs(_curve) > 0.01f)
            {
                // Magnus effect: sideways acceleration perpendicular to travel.
                Vector3 magnus = Vector3.Cross(Vector3.up, Body.velocity) * _curve;
                Body.AddForce(magnus, ForceMode.Acceleration);
                _curve = Mathf.MoveTowards(_curve, 0f, Time.fixedDeltaTime * 0.8f);
            }
            if (_visual != null && !Body.isKinematic)
                _visual.Rotate(new Vector3(Body.velocity.z, 0f, -Body.velocity.x) * (Time.fixedDeltaTime * 160f), Space.World);
        }

        private void SnapToOwner()
        {
            if (Owner == null) return;
            float lead = 0.72f + Owner.Velocity.magnitude * 0.045f;
            Vector3 target = Owner.transform.position + Owner.transform.forward * lead;
            target.y = Radius;
            transform.position = Vector3.Lerp(transform.position, target, 0.65f);
        }
    }
}
