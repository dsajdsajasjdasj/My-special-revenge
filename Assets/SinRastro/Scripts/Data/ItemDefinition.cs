using UnityEngine;

namespace SinRastro.Data
{
    [CreateAssetMenu(menuName = "Sin Rastro/Objeto")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField, TextArea] private string _description;
        [SerializeField, Min(0)] private int _price;

        public string Id => _id;
        public string DisplayName => _displayName;
        public string Description => _description;
        public int Price => _price;
    }
}
