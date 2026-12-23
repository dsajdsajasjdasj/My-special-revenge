using UnityEngine;

namespace SinRastro.Data
{
    [CreateAssetMenu(menuName = "Sin Rastro/NPC")]
    public sealed class NpcDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField, Range(0, 10)] private int _strength = 5, _technique = 5, _intelligence = 5;
        [SerializeField, Range(0, 10)] private int _popularity = 5, _perception = 5, _courage = 5;

        public string Id => _id;
        public string DisplayName => _displayName;
        public int Strength => _strength;
        public int Technique => _technique;
        public int Intelligence => _intelligence;
        public int Popularity => _popularity;
        public int Perception => _perception;
        public int Courage => _courage;
    }
}
