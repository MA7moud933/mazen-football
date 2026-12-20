using UnityEngine;

namespace MazenFootball
{
    /// <summary>Smooth TV broadcast camera on the side of the pitch.</summary>
    public class BroadcastCamera : MonoBehaviour
    {
        public Transform target;
        public float height = 30f;
        public float distance = 58f;
        public float followSharpness = 2.6f;
        public float maxPanX = 34f;

        private Vector3 _velocity;

        private void LateUpdate()
        {
            if (target == null) return;
            float ballX = Mathf.Clamp(target.position.x * 0.82f, -maxPanX, maxPanX);
            float zoom = Mathf.Lerp(1.08f, 0.9f, Mathf.Clamp01(Mathf.Abs(target.position.x) / 52.5f));
            Vector3 desired = new Vector3(ballX, height * zoom, -distance * zoom);
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref _velocity, 1f / followSharpness);
            Vector3 look = new Vector3(ballX * 1.08f, 0f, 4f);
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(look - transform.position, Vector3.up),
                1f - Mathf.Exp(-4f * Time.deltaTime));
        }
    }
}
