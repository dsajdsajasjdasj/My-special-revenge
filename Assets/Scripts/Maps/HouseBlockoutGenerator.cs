using UnityEngine;

namespace SinRastro.Maps
{
    public sealed class HouseBlockoutGenerator : MonoBehaviour
    {
        [SerializeField] private Material[] _palette;
        public Transform Computer { get; private set; }
        public Transform Bed { get; private set; }
        public Transform Shower { get; private set; }
        public Transform Door { get; private set; }
        public Transform Desk { get; private set; }
        public Transform Coast { get; private set; }
        private Transform _root;

        public void Generate(bool residence)
        {
            if (transform.Find("Generated House") != null) return;
            _root = new GameObject("Generated House").transform;
            _root.SetParent(transform,false);
            var w=residence?8f:7f;
            var d=residence?5f:6f;
            Block("Jardín",new Vector3(0,-.27f,0),new Vector3(40,.5f,35),0);
            Block("Piso",new Vector3(0,-.08f,0),new Vector3(2*w,.16f,2*d),4);
            Block("Fondo",new Vector3(0,1.4f,d),new Vector3(2*w,2.8f,.22f),1);
            Block("Fachada I",new Vector3(-w*.5f-.55f,1.4f,-d),new Vector3(w-1.1f,2.8f,.22f),1);
            Block("Fachada D",new Vector3(w*.5f+.55f,1.4f,-d),new Vector3(w-1.1f,2.8f,.22f),1);
            foreach (var x in new[]{-w,w}) Block("Lateral",new Vector3(x,1.4f,0),new Vector3(.22f,2.8f,2*d),1);
            Block("Tabique izquierdo",new Vector3(residence?-2.5f:-2f,1.4f,2.9f),new Vector3(.18f,2.8f,3.6f),1);
            Block("Tabique derecho",new Vector3(residence?3.5f:2.35f,1.4f,2.9f),new Vector3(.18f,2.8f,3.6f),1);
            Door=Label(residence?"Volver al refugio":"Volver al colegio",new Vector3(0,1.7f,-d-.35f));
            Bed=Block("Cama",new Vector3(-w+2.1f,.3f,d-1.8f),new Vector3(1.7f,.6f,2.15f),residence?6:5);
            Block("Almohada",Bed.position+new Vector3(0,.35f,.65f),new Vector3(1.35f,.16f,.62f),1);
            Shower=Block("Plato de ducha",new Vector3(w-1.7f,.08f,d-1.5f),new Vector3(1.65f,.16f,1.65f),5);
            Block("Mampara",Shower.position+new Vector3(.7f,1.03f,0),new Vector3(.13f,2f,1.65f),3);
            Desk=Block(residence?"Mesa de visita":"Escritorio",new Vector3(0,.43f,d-1.4f),new Vector3(2.25f,.86f,.94f),4);
            Block("Casillero doméstico",new Vector3(-w+.6f,.88f,-1.65f),new Vector3(.75f,1.76f,.8f),5);
            Block("Sofá",new Vector3(w-2.15f,.46f,-2.6f),new Vector3(2.7f,.92f,.9f),residence?6:5);
            Label(residence?"RESIDENCIA · SALA DE VISITA":"REFUGIO · SIN RASTRO",new Vector3(0,2.38f,-d-.16f));
            if (!residence)
            {
                Computer=Block("Computador",Desk.position+new Vector3(0,.72f,0),new Vector3(.85f,.56f,.12f),8);
                Block("Pantalla",Computer.position-Vector3.forward*.065f,new Vector3(.74f,.4f,.014f),5);
                Label("PC · TIENDA Y EXPEDIENTES",Computer.position+Vector3.up*.7f);
                Coast=Label("COSTA · RESCATE",new Vector3(5,1.7f,-d-3.1f));
            }
        }

        private Transform Block(string title,Vector3 p,Vector3 s,int style)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=title;g.transform.SetParent(_root,false);g.transform.localPosition=p;g.transform.localScale=s;
            if (_palette!=null && style<_palette.Length && _palette[style]!=null)g.GetComponent<MeshRenderer>().sharedMaterial=_palette[style];
            return g.transform;
        }
        private Transform Label(string title,Vector3 p)
        {
            var g=new GameObject(title,typeof(TMPro.TextMeshPro));g.transform.SetParent(_root,false);g.transform.localPosition=p;
            var t=g.GetComponent<TMPro.TextMeshPro>();t.font=TMPro.TMP_Settings.defaultFontAsset;t.text=title;t.fontSize=3;t.alignment=TMPro.TextAlignmentOptions.Center;t.rectTransform.sizeDelta=new Vector2(9,1);t.color=new Color(.12f,.29f,.34f);return g.transform;
        }
    }
}
