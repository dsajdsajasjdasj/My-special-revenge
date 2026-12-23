using UnityEngine;

namespace SinRastro.NPC
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PrototypePatrol : MonoBehaviour
    {
        [SerializeField] private Transform[] _waypoints;
        [SerializeField, Min(0)] private float _speed = 1.65f;
        [SerializeField, Min(0)] private float _viewRange = 12f;
        private CharacterController _body;
        private int _index;
        private float _vertical;

        private void Awake() => _body = GetComponent<CharacterController>();

        private void Update()
        {
            if (_waypoints == null || _waypoints.Length == 0 || _waypoints[_index] == null || !_body.enabled) return;
            var delta = Vector3.ProjectOnPlane(_waypoints[_index].position - transform.position, Vector3.up);
            if (delta.sqrMagnitude < .09f) { _index = (_index + 1) % _waypoints.Length; return; }
            var direction = delta.normalized;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 260f);
            _vertical = _body.isGrounded ? -1f : _vertical - 16f * Time.deltaTime;
            _body.Move((direction * _speed + Vector3.up * _vertical) * Time.deltaTime);
        }

        public bool CanSee(Transform actor)
        {
            if (!isActiveAndEnabled || actor == null) return false;
            var origin = transform.position + transform.forward * .43f + Vector3.up * 1.48f;
            var delta = actor.position + Vector3.up - origin;
            if (delta.sqrMagnitude > _viewRange * _viewRange || Vector3.Dot(transform.forward, delta.normalized) < .42f) return false;
            return !Physics.Raycast(origin, delta.normalized, out var hit, delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(actor);
        }
    }
}
