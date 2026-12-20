using UnityEngine;

namespace MazenFootball
{
    /// <summary>
    /// Animation abstraction. The procedural implementation is only a placeholder.
    /// Replace the visual prefab with a Humanoid model + Animator Controller and
    /// HumanoidPlayerAnimator will drive the same gameplay code.
    /// Expected Animator parameters: Speed (float), Sprint (bool), Kick (trigger),
    /// Tackle (trigger), Celebrate (trigger), Save (trigger), SaveDirection (float).
    /// </summary>
    public interface IPlayerAnimator
    {
        void SetLocomotion(float speed01, bool sprinting);
        void PlayKick(float power01);
        void PlayTackle();
        void PlayCelebrate();
        void PlaySave(float direction);
    }

    public class ProceduralPlayerAnimator : MonoBehaviour, IPlayerAnimator
    {
        public Transform leftArm;
        public Transform rightArm;
        public Transform leftLeg;
        public Transform rightLeg;
        public Transform torso;

        private float _phase;
        private float _speed01;
        private float _kickTimer;
        private float _tackleTimer;
        private float _celebrateTimer;
        private float _saveTimer;
        private float _saveDirection;

        public void SetLocomotion(float speed01, bool sprinting)
        {
            _speed01 = Mathf.Clamp01(speed01);
        }

        public void PlayKick(float power01) { _kickTimer = 0.32f; }
        public void PlayTackle() { _tackleTimer = 0.45f; }
        public void PlayCelebrate() { _celebrateTimer = 2.2f; }
        public void PlaySave(float direction) { _saveTimer = 0.7f; _saveDirection = Mathf.Clamp(direction, -1f, 1f); }

        private void Update()
        {
            float dt = Time.deltaTime;
            _phase += dt * Mathf.Lerp(2f, 11f, _speed01);
            float swing = Mathf.Sin(_phase) * Mathf.Lerp(4f, 42f, _speed01);

            if (_kickTimer > 0f)
            {
                _kickTimer -= dt;
                float k = Mathf.Sin((1f - _kickTimer / 0.32f) * Mathf.PI);
                SetX(rightLeg, -75f * k);
                SetX(leftLeg, 12f * k);
                SetX(leftArm, swing * 0.5f);
                SetX(rightArm, -swing * 0.5f);
                return;
            }

            if (_tackleTimer > 0f)
            {
                _tackleTimer -= dt;
                if (torso != null) torso.localRotation = Quaternion.Euler(38f, 0f, 0f);
                SetX(rightLeg, -65f);
                SetX(leftLeg, 35f);
                return;
            }

            if (_saveTimer > 0f)
            {
                _saveTimer -= dt;
                if (torso != null) torso.localRotation = Quaternion.Euler(0f, 0f, -55f * _saveDirection);
                SetZ(leftArm, 70f * _saveDirection);
                SetZ(rightArm, 70f * _saveDirection);
                return;
            }

            if (torso != null)
            {
                float lean = _speed01 * 9f;
                float bounce = _celebrateTimer > 0f ? Mathf.Abs(Mathf.Sin(Time.time * 7f)) * 0.08f : 0f;
                torso.localRotation = Quaternion.Euler(lean, 0f, 0f);
                torso.localPosition = new Vector3(0f, bounce, 0f);
            }
            if (_celebrateTimer > 0f)
            {
                _celebrateTimer -= dt;
                SetZ(leftArm, 155f);
                SetZ(rightArm, -155f);
                SetX(leftLeg, swing * 0.4f);
                SetX(rightLeg, -swing * 0.4f);
                return;
            }

            SetX(leftLeg, swing);
            SetX(rightLeg, -swing);
            SetX(leftArm, -swing * 0.75f);
            SetX(rightArm, swing * 0.75f);
            SetZ(leftArm, 8f);
            SetZ(rightArm, -8f);
        }

        private static void SetX(Transform t, float degrees)
        {
            if (t == null) return;
            Vector3 e = t.localEulerAngles;
            t.localRotation = Quaternion.Euler(degrees, e.y, e.z);
        }

        private static void SetZ(Transform t, float degrees)
        {
            if (t == null) return;
            Vector3 e = t.localEulerAngles;
            t.localRotation = Quaternion.Euler(e.x, e.y, degrees);
        }
    }

    public class HumanoidPlayerAnimator : MonoBehaviour, IPlayerAnimator
    {
        private Animator _animator;

        public void Bind(Animator animator) { _animator = animator; }

        public void SetLocomotion(float speed01, bool sprinting)
        {
            if (_animator == null) return;
            _animator.SetFloat("Speed", speed01);
            _animator.SetBool("Sprint", sprinting);
        }

        public void PlayKick(float power01) { if (_animator != null) _animator.SetTrigger("Kick"); }
        public void PlayTackle() { if (_animator != null) _animator.SetTrigger("Tackle"); }
        public void PlayCelebrate() { if (_animator != null) _animator.SetTrigger("Celebrate"); }
        public void PlaySave(float direction)
        {
            if (_animator == null) return;
            _animator.SetFloat("SaveDirection", direction);
            _animator.SetTrigger("Save");
        }
    }
}
