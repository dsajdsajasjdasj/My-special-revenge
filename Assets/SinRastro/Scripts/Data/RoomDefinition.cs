using UnityEngine;

namespace SinRastro.Data
{
    [CreateAssetMenu(menuName = "Sin Rastro/Sala")]
    public sealed class RoomDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private int _floor;
        [SerializeField] private bool _restricted;

        public string Id => _id;
        public string DisplayName => _displayName;
        public int Floor => _floor;
        public bool Restricted => _restricted;
    }
}
