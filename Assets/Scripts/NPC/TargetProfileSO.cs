using SinRastro.Data;
using UnityEngine;

namespace SinRastro.NPC
{
    [CreateAssetMenu(menuName = "Sin Rastro/Perfil de rival")]
    public sealed class TargetProfileSO : ScriptableObject
    {
        [SerializeField] private NpcDefinition _npc;
        [SerializeField] private string _relationship;
        [SerializeField] private string[] _companions;
        public string Id => _npc != null ? _npc.Id : string.Empty;
        public string DisplayName => _npc != null ? _npc.DisplayName : "Rival desconocido";
        public string Relationship => _relationship;
        public NpcDefinition Stats => _npc;
        public System.Collections.Generic.IReadOnlyList<string> Companions => _companions ?? System.Array.Empty<string>();
    }
}
