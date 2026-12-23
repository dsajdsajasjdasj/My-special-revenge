using UnityEngine;

namespace SinRastro.Data
{
    [CreateAssetMenu(menuName = "Sin Rastro/Evidencia")]
    public sealed class EvidenceDefinition : ScriptableObject
    {
        public enum Kind { Interaction, Disturbance, Observation }

        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private Kind _kind;
        [SerializeField, Range(0f, 1f)] private float _baseWeight = 0.5f;

        public string Id => _id;
        public string DisplayName => _displayName;
        public Kind EvidenceKind => _kind;
        public float BaseWeight => _baseWeight;
    }
}
