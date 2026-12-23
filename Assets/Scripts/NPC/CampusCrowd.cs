using System;
using UnityEngine;

namespace SinRastro.NPC
{
    public sealed class CampusCrowd : MonoBehaviour
    {
        [Serializable]
        public struct Profile
        {
            public string id;
            [Range(0, 9)] public int hairstyle;
            [Range(0, 9)] public int outfit;
            [Range(1, 10)] public int fuerza, combate, inteligencia, popularidad;
        }

        [SerializeField] private GameObject _model;
        [SerializeField] private Profile[] _profiles;
        [SerializeField] private Transform[] _positions;
        [SerializeField] private Material[] _palette;
        [SerializeField] private int _firstProfile;
        public int ProfileCount => _profiles?.Length ?? 0;
        public int SpawnedCount { get; private set; }
        public Profile GetProfile(int index) => _profiles[index];

        private void Start()
        {
            if (_model == null || ProfileCount == 0 || _positions == null || _palette == null || _palette.Length < 10) return;
            int start = Mathf.Clamp(_firstProfile, 0, ProfileCount - 1);
            for (int i = 0; i < _positions.Length && i < ProfileCount; i++)
            {
                if (_positions[i] == null) continue;
                var profile = _profiles[(start + i) % ProfileCount];
                var actor = Instantiate(_model, _positions[i].position, _positions[i].rotation, transform);
                actor.name = profile.id;
                var skin = actor.GetComponent<SkinnedMeshRenderer>();
                Transform head = null, chest = null;
                foreach (var bone in skin.bones)
                {
                    if (bone.name == "Head") head = bone;
                    else if (bone.name == "Chest") chest = bone;
                }
                if (head != null && chest != null) Dress(head, chest, profile);
                SpawnedCount++;
            }
        }

        private void Dress(Transform head, Transform chest, Profile p)
        {
            var cloth = _palette[p.outfit];
            var dark = _palette[p.hairstyle % 3];
            int style = p.hairstyle;
            Part(head, "Pelo", new Vector3(0, .215f + (style % 3) * .014f, -.017f), new Vector3(.36f, .14f + (style % 4) * .019f, .36f), dark, style % 2 == 0 ? 0 : 12);
            Part(head, "Mechón", new Vector3((style % 5 - 2) * .05f, .181f + (style / 5) * .044f, .135f), new Vector3(.095f + (style % 4) * .025f, .13f, .108f), dark, (style - 4) * 11);
            if (style >= 5) Part(head, "Corte posterior", new Vector3(0, .10f, -.145f), new Vector3(.27f, .18f + (style - 5) * .026f, .13f), dark, 0);
            int shape = p.outfit % 5;
            if (shape <= 1)
            {
                Part(chest, "Panel de chaqueta", new Vector3(-.09f,-.105f,.115f), new Vector3(.12f,.32f,.07f),cloth,0);
                Part(chest, "Panel de chaqueta", new Vector3(.09f,-.105f,.115f), new Vector3(.12f,.32f,.07f),cloth,0);
                if (shape == 1) Part(chest,"Bolsillo", new Vector3(.086f,-.125f,.163f),new Vector3(.075f,.068f,.035f),_palette[8],0);
            }
            else if (shape == 2)
            {
                Part(chest,"Bufanda",new Vector3(0,.24f,.04f),new Vector3(.27f,.075f,.27f),cloth,0);
                Part(chest,"Extremo de bufanda",new Vector3(.08f,.10f,.148f),new Vector3(.09f,.27f,.06f),cloth,13);
            }
            else
            {
                Part(chest,shape==3?"Chaleco":"Peto",new Vector3(0,-.085f,.112f),new Vector3(shape==3?.29f:.21f,.28f,.083f),cloth,0);
                Part(chest,"Distintivo",new Vector3(.067f,.018f,.161f),new Vector3(.068f,.045f,.02f),_palette[9],-7);
            }
        }

        private static void Part(Transform bone,string title,Vector3 pos,Vector3 scale,Material material,float angle)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=title;
            var col=g.GetComponent<Collider>();
            col.enabled=false;
            Destroy(col);
            g.transform.SetParent(bone,false);
            g.transform.localPosition=pos;
            g.transform.localScale=scale;
            g.transform.localRotation=Quaternion.Euler(0,0,angle);
            g.GetComponent<MeshRenderer>().sharedMaterial=material;
        }
    }
}
