using UnityEngine;

namespace SinRastro.Combat
{
    [DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    public sealed class CharacterGrounding : MonoBehaviour
    {
        [SerializeField] private LayerMask _supportMask = Physics.DefaultRaycastLayers;
        [SerializeField, Min(.01f)] private float _maxStepUp = .22f;
        [SerializeField, Min(.01f)] private float _maxStepDown = .25f;
        [SerializeField, Min(.01f)] private float _plantRange = .15f;
        [SerializeField, Min(1f)] private float _blendSpeed = 12f;
        [SerializeField, Min(0f)] private float _soleClearance = .01f;
        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private static readonly int Strike = Animator.StringToHash("Strike");
        private static readonly int Grab = Animator.StringToHash("ArcadeGrab");
        private static readonly int Hit = Animator.StringToHash("HitReact");
        private Animator _animator;
        private CharacterController _controller;
        private ArcadeRagdoll _ragdoll;
        private float _leftWeight, _rightWeight;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _controller = GetComponentInParent<CharacterController>();
            if (_controller != null) _ragdoll = _controller.GetComponent<ArcadeRagdoll>();
        }

        private void OnDisable() => _leftWeight = _rightWeight = 0f;

        private void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0 || !_animator.isHuman || _controller == null) return;
            bool supported = _controller.enabled && _controller.isGrounded &&
                (_ragdoll == null || (!_ragdoll.IsDown && !_ragdoll.IsReacting)) &&
                !IsAction(_animator.GetCurrentAnimatorStateInfo(0)) &&
                (!_animator.IsInTransition(0) || !IsAction(_animator.GetNextAnimatorStateInfo(0)));
            GroundFoot(AvatarIKGoal.LeftFoot, _animator.leftFeetBottomHeight, supported, ref _leftWeight);
            GroundFoot(AvatarIKGoal.RightFoot, _animator.rightFeetBottomHeight, supported, ref _rightWeight);
        }

        private static bool IsAction(AnimatorStateInfo state) =>
            state.shortNameHash == Strike || state.shortNameHash == Grab || state.shortNameHash == Hit;

        private void GroundFoot(AvatarIKGoal goal, float soleHeight, bool supported, ref float weight)
        {
            Vector3 ankle = _animator.GetIKPosition(goal);
            Quaternion rotation = _animator.GetIKRotation(goal);
            Vector3 sole = ankle - rotation * Vector3.up * soleHeight;
            float baseY = _controller.bounds.min.y;
            float top = Mathf.Max(sole.y, baseY) + _maxStepUp;
            Vector3 origin = new Vector3(sole.x, top, sole.z);
            float targetWeight = 0f;
            Vector3 target = ankle;
            Quaternion targetRotation = rotation;
            if (supported && TrySupport(origin, baseY, out var hit))
            {
                float gap = sole.y - hit.point.y;
                if (gap >= -_maxStepUp && gap < _plantRange)
                {
                    Vector3 forward = Vector3.ProjectOnPlane(rotation * Vector3.forward, hit.normal);
                    if (forward.sqrMagnitude > .0001f) targetRotation = Quaternion.LookRotation(forward, hit.normal);
                    target = hit.point + hit.normal * (soleHeight + _soleClearance);
                    targetWeight = 1f - Mathf.Clamp01(gap / _plantRange);
                }
            }
            weight = targetWeight <= 0f ? 0f : Mathf.MoveTowards(weight, targetWeight, _blendSpeed * Time.deltaTime);
            _animator.SetIKPositionWeight(goal, weight);
            _animator.SetIKRotationWeight(goal, weight);
            if (weight <= 0f) return;
            _animator.SetIKPosition(goal, target);
            _animator.SetIKRotation(goal, targetRotation);
        }

        private bool TrySupport(Vector3 origin, float baseY, out RaycastHit support)
        {
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, _hits,
                origin.y - baseY + _maxStepDown, _supportMask, QueryTriggerInteraction.Ignore);
            float minNormal = Mathf.Cos(Mathf.Min(_controller.slopeLimit, 55f) * Mathf.Deg2Rad);
            support = default;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = _hits[i];
                if (hit.distance >= nearest || hit.point.y > baseY + _maxStepUp || hit.normal.y < minNormal ||
                    hit.rigidbody != null || hit.collider is CharacterController ||
                    hit.collider.transform.IsChildOf(_controller.transform)) continue;
                nearest = hit.distance;
                support = hit;
            }
            return support.collider != null;
        }
    }
}
