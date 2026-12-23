using UnityEngine;

namespace SinRastro.Combat
{
    public sealed class ArcadeCharacterVisual : MonoBehaviour
    {
        [SerializeField] private Animator _animator;
        [SerializeField, Min(.1f)] private float _referenceSpeed = 4f;
        private CharacterController _body;
        private SinRastro.Player.ThirdPersonController _player;
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int Crouch = Animator.StringToHash("IsCrouching");
        private static readonly int Strafe = Animator.StringToHash("Strafe");
        private static readonly int Guard = Animator.StringToHash("IsGuarding");
        public static readonly int Strike = Animator.StringToHash("Strike");
        public static readonly int Grab = Animator.StringToHash("ArcadeGrab");
        public static readonly int Hit = Animator.StringToHash("HitReact");

        private void Awake()
        {
            _body = GetComponent<CharacterController>();
            TryGetComponent(out _player);
            if (_body != null && _animator != null && _animator.isHuman &&
                !_animator.TryGetComponent<CharacterGrounding>(out _))
                _animator.gameObject.AddComponent<CharacterGrounding>();
        }

        private float _referenceMultiplier;
        private float _hitstopUntil;
        private bool _hitstopActive;

        public void PlayImpact(int trigger, float seconds)
        {
            if (_animator == null || !_animator.isActiveAndEnabled) return;
            Play(trigger);
            if (!_hitstopActive) _referenceMultiplier = _animator.speed;
            _hitstopUntil = Time.unscaledTime + seconds;
            _hitstopActive = true;
            _animator.speed = 0f;
        }

        public void CancelImpact()
        {
            if (!_hitstopActive) return;
            _hitstopActive = false;
            if (_animator != null) _animator.speed = _referenceMultiplier;
        }

        private void OnDisable() => CancelImpact();

        private void LateUpdate()
        {
            if (_hitstopActive && (Time.unscaledTime >= _hitstopUntil || Time.timeScale <= 0f)) CancelImpact();
            if (_animator == null || !_animator.isActiveAndEnabled || _body == null || !_body.enabled) return;
            var velocity = _body.velocity;
            velocity.y = 0f;
            float speed = Mathf.Clamp01(velocity.magnitude / _referenceSpeed);
            if (_player != null)
            {
                bool crouched = _player.IsCrouching;
                float strafe = speed > .1f ? _player.StrafeDirection : 0f;
                _animator.SetBool(Crouch, crouched);
                _animator.SetFloat(Strafe, strafe);
                if (!crouched && _player.State == SinRastro.Player.ThirdPersonController.MotionState.Walking)
                    speed = Mathf.Min(speed, .55f);
            }
            _animator.SetFloat(Speed, speed, .09f, Time.deltaTime);
        }

        public void Play(int trigger)
        {
            if (_animator != null && _animator.isActiveAndEnabled) _animator.SetTrigger(trigger);
        }

        public void SetGuard(bool value)
        {
            if (_animator != null && _animator.isActiveAndEnabled) _animator.SetBool(Guard, value);
        }
    }
}
