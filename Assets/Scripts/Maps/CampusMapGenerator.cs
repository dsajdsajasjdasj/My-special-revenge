using UnityEngine;

namespace SinRastro.Maps
{
    public sealed class CampusMapGenerator : MonoBehaviour
    {
        [SerializeField] private int _seed = 271;
        [SerializeField] private Material[] _palette;
        private const float FloorHeight = 3.6f;
        private Transform _root;

        public void Generate(int floors)
        {
            if (transform.Find("Generated Campus") != null) return;
            var rng = new System.Random(_seed);
            _root = new GameObject("Generated Campus").transform;
            _root.SetParent(transform, false);
            Block("Terreno", new Vector3(0, -.3f, 0), new Vector3(82, .6f, 78), 0);
            Block("Patio central", new Vector3(0, .025f, -13), new Vector3(26, .05f, 16), 3);
            Block("Sendero de entrada", new Vector3(0, .03f, -26), new Vector3(6, .06f, 13), 3);
            string[] ground = { "Aula 1", "Laboratorio", "Taller", "Cocina", "Duchas", "Baños" };
            string[] upper = { "Aula 2", "Aula 3", "Biblioteca", "Sala de estudio", "Aula 4", "Sala común" };
            for (int story = 0; story < Mathf.Clamp(floors, 1, 2); story++)
            {
                float y = story * FloorHeight;
                if (story > 0) Block("Forjado", new Vector3(0, y - .14f, 0), new Vector3(36, .28f, 14), 3);
                else Block("Piso del colegio", new Vector3(0,.03f,0), new Vector3(36,.06f,14),3);
                for (int i = 0; i < 6; i++)
                {
                    float x = -12 + (i % 3) * 12;
                    float side = i < 3 ? 1 : -1;
                    string title = story == 0 ? ground[i] : upper[i];
                    float front = side * 2.1f, back = side * 6.9f;
                    Wall(title + " / puerta izquierda", x - 3.45f, y, front, 5.1f, .22f);
                    Wall(title + " / puerta derecha", x + 3.45f, y, front, 5.1f, .22f);
                    if (!(i == 4 && story == 0)) Wall(title + " / fachada", x, y, back, 12, .25f);
                    else { Wall("Salida al patio / I", x-4.1f,y,back,3.8f,.25f); Wall("Salida al patio / D",x+4.1f,y,back,3.8f,.25f); }
                    if (i % 3 != 2) Wall("Separador", x + 6, y, side * 4.5f, .22f, 4.8f);
                    Sign(title, new Vector3(x,y+2.46f,front-side*.14f), side < 0 ? 180f : 0f);
                    for (int station = 0; station < 2; station++)
                    {
                        Block(title + " / mesa", new Vector3(x+(station==0?-3f:3f),y+.45f,side*5.1f), new Vector3(2,.9f,1.1f), 4 + rng.Next(2));
                    }
                }
                foreach (float edge in new[] {-18f,18f}) foreach (float side in new[] {-1f,1f}) Wall("Lateral",edge,y,side*4.5f,.24f,4.8f);
                if (story == 0) for (int i=0;i<6;i++) Block("Casillero " + (i+1), new Vector3(-16.8f+i*.65f,.92f,1.69f),new Vector3(.53f,1.84f,.52f),5);
            }
            if (floors > 1)
            {
                for (int i=0;i<24;i++) Block("Escalón",new Vector3(18.25f+i*.29f,(i+1)*.075f,0),new Vector3(.30f,(i+1)*.15f,2.5f),3);
                // Return ramp to the upper corridor via a landing parallel to the main flight.
                Block("Descanso exterior",new Vector3(26,3.45f,0),new Vector3(3,.3f,6),3);
                Block("Pasarela exterior",new Vector3(21,3.45f,1.83f),new Vector3(8,.3f,1.08f),3);
                Wall("Guardarraíl pasarela", 21, 3.6f, 2.40f, 8, .18f, 1.1f);
                Wall("Tope de descanso", 27.35f, 3.6f, 0, .18f, 6, 1.1f);
            }
            for (int i=0;i<5;i++)
            {
                float x= 9+i*3.05f;
                Block("Unidad térmica " + (i+1),new Vector3(x,.95f,13),new Vector3(2,1.9f,1.6f),2);
                Block("Chimenea " +(i+1),new Vector3(x+.48f,2.45f,13.3f),new Vector3(.44f,1.1f,.44f),2);
                Sign("UNIDAD " +(i+1),new Vector3(x,1.52f,12.16f),0);
            }
            Sign("COLEGIO  •  PATIO CENTRAL",new Vector3(0,3.1f,-7.04f),0);
        }

        private void Wall(string name,float x,float y,float z,float width,float depth,float h=3.45f) =>
            Block(name,new Vector3(x,y+h*.5f,z),new Vector3(width,h,depth),1);

        private void Block(string name,Vector3 pos,Vector3 size,int style)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name=name;
            go.transform.SetParent(_root,false);
            go.transform.localPosition=pos;
            go.transform.localScale=size;
            if (_palette != null && style < _palette.Length && _palette[style] != null) go.GetComponent<MeshRenderer>().sharedMaterial=_palette[style];
        }

        private void Sign(string text,Vector3 pos,float yaw)
        {
            var go=new GameObject(text,typeof(TMPro.TextMeshPro));
            go.transform.SetParent(_root,false);
            go.transform.localPosition=pos;
            go.transform.localRotation=Quaternion.Euler(0,yaw,0);
            var label=go.GetComponent<TMPro.TextMeshPro>();
            label.font=TMPro.TMP_Settings.defaultFontAsset;
            label.text=text;
            label.fontSize=2.8f;
            label.color=new Color(.14f,.23f,.28f);
            label.alignment=TMPro.TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta=new Vector2(10,1);
        }
    }
}
