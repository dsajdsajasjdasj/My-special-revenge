using UnityEngine;
using SinRastro.NPC;

namespace SinRastro.Combat
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class ArcadeRagdoll : MonoBehaviour
    {
        [SerializeField] private Rigidbody[] _bones;
        [SerializeField] private Collider[] _colliders;
        [SerializeField] private PrototypePatrol _patrol;
        [SerializeField] private Animator _animation;
        private CharacterController _controller;
        private Vector3[] _standingPositions;
        private Quaternion[] _standingRotations;
        private float _wakeTime;
        private float _reactionEnd;
        private float _pendingDuration;
        private Vector3 _pendingDirection;
        private bool _patrolWasEnabled, _animationWasEnabled, _controllerWasEnabled;
        private Vector3 _standingRoot;
        public bool IsDown { get; private set; }
        public bool IsReacting { get; private set; }
        public event System.Action<bool> StateChanged;

        private void CaptureStandingState()
        {
            _standingRoot = transform.position;
            _patrolWasEnabled = _patrol != null && _patrol.enabled;
            _animationWasEnabled = _animation != null && _animation.enabled;
            _controllerWasEnabled = _controller.enabled;
            if (_patrol != null) _patrol.enabled = false;
        }

        private void OnDisable()
        {
            if (IsDown)
            {
                RestoreStanding(TryFindRecoveryPosition(out var position) ? position : _standingRoot);
            }
            else if (IsReacting)
            {
                IsReacting = false;
                if (_animation != null && _animation.isActiveAndEnabled) _animation.ResetTrigger(ArcadeCharacterVisual.Hit);
                if (_patrol != null) _patrol.enabled = _patrolWasEnabled;
            }
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (_bones == null || _colliders == null || _bones.Length == 0 || _bones.Length != _colliders.Length)
            { Debug.LogError("Ragdoll sin huesos y colliders emparejados.", this); enabled = false; return; }
            foreach (var bone in _bones) if (bone == null) { enabled = false; Debug.LogError("Falta un hueso de ragdoll.",this); return; }
            foreach (var col in _colliders) if (col == null) { enabled=false; Debug.LogError("Falta un collider de ragdoll.",this); return; }
            _standingPositions = new Vector3[_bones.Length];
            _standingRotations = new Quaternion[_bones.Length];
            for (int i = 0; i < _bones.Length; i++)
            {
                var bone = _bones[i];
                _standingPositions[i] = bone.transform.localPosition;
                _standingRotations[i] = bone.transform.localRotation;
                bone.angularDamping = Mathf.Max(.35f, bone.angularDamping);
                if (bone.TryGetComponent<CharacterJoint>(out var joint))
                {
                    var swing = joint.swingLimitSpring;
                    swing.damper = Mathf.Max(2f, swing.damper);
                    joint.swingLimitSpring = swing;
                    var twist = joint.twistLimitSpring;
                    twist.damper = Mathf.Max(2f, twist.damper);
                    joint.twistLimitSpring = twist;
                }
            }
            SetSimulation(false);
        }

        private void IgnoreInternalCollisions()
        {
            for(int i=0;i<_colliders.Length;i++)
                for(int j=i+1;j<_colliders.Length;j++)
                    Physics.IgnoreCollision(_colliders[i],_colliders[j]);
        }

        public bool TryReactAndDrop(Vector3 direction, float seconds)
        {
            if (!isActiveAndEnabled || IsDown || IsReacting || _standingPositions == null) return false;
            if (_animation == null || !_animation.isActiveAndEnabled) return TryDrop(direction, seconds);
            CaptureStandingState();
            IsReacting = true;
            _pendingDirection = direction;
            _pendingDuration = seconds;
            _reactionEnd = Time.time + .24f;
            _animation.SetTrigger(ArcadeCharacterVisual.Hit);
            return true;
        }

        public bool TryDrop(Vector3 direction,float seconds)
        {
            if (!isActiveAndEnabled || IsDown || IsReacting || _standingPositions == null) return false;
            CaptureStandingState();
            Drop(direction, seconds);
            return true;
        }

        private void Drop(Vector3 direction, float seconds)
        {
            if (_animation != null) _animation.enabled=false;
            _controller.enabled=false;
            IsDown=true;
            _wakeTime=Time.time+Mathf.Max(1,seconds);
            SetSimulation(true);
            _bones[0].AddForce((direction.normalized + Vector3.up*.15f)*2.4f, ForceMode.VelocityChange);
            StateChanged?.Invoke(true);
        }

        private void Update()
        {
            if (IsReacting && Time.time >= _reactionEnd)
            {
                IsReacting = false;
                Drop(_pendingDirection, _pendingDuration);
            }
            if (!IsDown || Time.time < _wakeTime) return;
            if (!TryFindRecoveryPosition(out var position))
            {
                _wakeTime = Time.time + .5f;
                return;
            }
            RestoreStanding(position);
        }

        private void RestoreStanding(Vector3 position)
        {
            SetSimulation(false);
            transform.position = position;
            for (int i = 0; i < _bones.Length; i++)
            {
                _bones[i].transform.localPosition = _standingPositions[i];
                _bones[i].transform.localRotation = _standingRotations[i];
            }
            _controller.enabled = _controllerWasEnabled;
            if (_animation != null) _animation.enabled = _animationWasEnabled;
            if (_patrol != null) _patrol.enabled = _patrolWasEnabled;
            IsDown = false;
            StateChanged?.Invoke(false);
        }

        private bool TryFindRecoveryPosition(out Vector3 position)
        {
            position = default;
            var hits = Physics.RaycastAll(_bones[0].position + Vector3.up * .4f, Vector3.down,
                2.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            float minGroundNormal = Mathf.Cos(Mathf.Min(55f, _controller.slopeLimit) * Mathf.Deg2Rad);
            RaycastHit floor = default;
            foreach (var hit in hits)
            {
                if (hit.distance >= nearest || hit.collider.transform.IsChildOf(transform) ||
                    hit.rigidbody != null || hit.collider is CharacterController || hit.normal.y < minGroundNormal) continue;
                nearest = hit.distance;
                floor = hit;
            }

            if (floor.collider == null) return false;

            var scale = transform.lossyScale;
            float radius = _controller.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            float halfHeight = Mathf.Max(radius, _controller.height * Mathf.Abs(scale.y) * .5f);
            float segmentHalf = halfHeight - radius;
            var centerOffset = transform.TransformVector(_controller.center);
            // Lift enough to keep the rounded base clear of supported slopes without shrinking the test capsule.
            float groundClearance = .02f + radius * (1f / floor.normal.y - 1f);
            var center = floor.point + Vector3.up * (halfHeight + groundClearance);
            var overlaps = Physics.OverlapCapsule(center - Vector3.up * segmentHalf,
                center + Vector3.up * segmentHalf, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            foreach (var overlap in overlaps)
                if (!overlap.transform.IsChildOf(transform)) return false;

            position = center - centerOffset;
            return true;
        }

        private void SetSimulation(bool active)
        {
            for(int i=0;i<_bones.Length;i++)
            {
                if (!active && !_bones[i].isKinematic) { _bones[i].linearVelocity=Vector3.zero; _bones[i].angularVelocity=Vector3.zero; }
                _bones[i].isKinematic=!active;
            }
            foreach (var collider in _colliders) collider.enabled = active;
            if (active) IgnoreInternalCollisions();
        }
    }
}
