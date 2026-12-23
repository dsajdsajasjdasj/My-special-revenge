using UnityEngine;

namespace SinRastro.Combat
{
    internal sealed class CombatActionController
    {
        public enum Action { Strike, Grapple, Prop, Stun }
        public enum Status { Unavailable, NoTarget, Accepted }
        public readonly struct Impact
        {
            public readonly Action Kind;
            public readonly ArcadeRagdoll Target;
            public readonly bool Witnessed;
            public readonly Vector3 Point;
            public readonly float Time;

            public Impact(Action kind, ArcadeRagdoll target, bool witnessed, Vector3 point, float time)
            { Kind = kind; Target = target; Witnessed = witnessed; Point = point; Time = time; }
        }

        private readonly Transform _actor;
        private readonly ArcadeRagdoll[] _targets;
        private readonly SinRastro.NPC.PrototypePatrol _witness;
        private readonly ArcadeCharacterVisual _visual;
        private readonly float _reach;
        private float _nextAction;
        public Impact LastImpact { get; private set; }

        public CombatActionController(Transform actor, ArcadeRagdoll[] targets, SinRastro.NPC.PrototypePatrol witness,
            ArcadeCharacterVisual visual, float reach)
        { _actor = actor; _targets = targets; _witness = witness; _visual = visual; _reach = reach; }

        public Status TryResolve(Action action)
        {
            float now = UnityEngine.Time.time;
            if (_actor == null || now < _nextAction || _targets == null) return Status.Unavailable;
            ArcadeRagdoll target = null;
            float best = _reach * _reach;
            Vector3 origin = _actor.position + Vector3.up;
            foreach (var candidate in _targets)
            {
                if (candidate == null || !candidate.isActiveAndEnabled || candidate.IsDown || candidate.IsReacting) continue;
                Vector3 offset = candidate.transform.position - _actor.position;
                float distance = offset.sqrMagnitude;
                if (distance >= best || Vector3.Dot(_actor.forward, offset.normalized) < .2f) continue;
                if (Physics.Linecast(origin, candidate.transform.position + Vector3.up, out var hit,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(candidate.transform)) continue;
                target = candidate;
                best = distance;
            }
            if (target == null) return Status.NoTarget;

            var (duration, cooldown) = action switch
            {
                Action.Strike => (3f, .55f), Action.Grapple => (5f, .9f),
                Action.Prop => (6f, .95f), Action.Stun => (9f, .95f), _ => (0f, 0f)
            };
            if (duration <= 0f) return Status.Unavailable;
            Vector3 direction = target.transform.position - _actor.position;
            bool immediate = action == Action.Stun;
            if (!(immediate ? target.TryDrop(direction, duration) : target.TryReactAndDrop(direction, duration))) return Status.Unavailable;
            if (!immediate && _visual != null) _visual.PlayImpact(action == Action.Grapple ? ArcadeCharacterVisual.Grab : ArcadeCharacterVisual.Strike, .055f);
            _nextAction = now + cooldown;
            LastImpact = new Impact(action, target, _witness != null && _witness.CanSee(_actor), target.transform.position + Vector3.up, now);
            return Status.Accepted;
        }
    }
}
