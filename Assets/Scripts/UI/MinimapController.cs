using UnityEngine;
namespace SinRastro.UI
{
    public sealed class MinimapController : MonoBehaviour
    {
        [SerializeField] private RectTransform _map;
        [SerializeField] private Transform[] _actors;
        [SerializeField] private RectTransform[] _markers;
        [SerializeField] private TMPro.TMP_Text _floor;
        [SerializeField] private Vector2 _worldSize = new(82,78);
        private int _level = -1;
        private UnityEngine.UI.Image _face;
        private Sprite _circle;
        private Texture2D _circleTexture;

        private void Awake()
        {
            if (_map == null || !_map.TryGetComponent(out _face)) return;
            const int size = 96;
            _circleTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Campus minimap dial", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x + .5f - size * .5f, y + .5f - size * .5f).magnitude;
                byte alpha = (byte)(255 * Mathf.Clamp01(size * .5f - d));
                pixels[y * size + x] = d > size * .5f - 1.6f
                    ? new Color32(158, 103, 83, alpha) : new Color32(27, 30, 35, alpha);
            }
            _circleTexture.SetPixels32(pixels);
            _circleTexture.Apply(false, true);
            _circle = Sprite.Create(_circleTexture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
            _face.sprite = _circle;
            _face.color = Color.white;
        }

        private void OnDestroy()
        {
            if (_circle != null) Destroy(_circle);
            if (_circleTexture != null) Destroy(_circleTexture);
        }

        private void LateUpdate()
        {
            if(_map==null || _markers==null || _actors==null || _actors.Length==0 || _actors[0]==null)return;
            var bounds=_map.rect.size;
            int level=_actors[0].position.y>=3.35f?1:0;
            if(_floor!=null && level!=_level) { _level=level; _floor.text=level==0?"N  ·  CAMPUS / PB":"N  ·  CAMPUS / P1"; }
            for(int i=0;i<Mathf.Min(_actors.Length,_markers.Length);i++)
            {
                if(_markers[i]==null)continue;
                var actor=_actors[i];
                bool visible=actor!=null && actor.gameObject.activeInHierarchy && (actor.position.y>=3.35f?1:0)==level;
                if(_markers[i].gameObject.activeSelf!=visible) _markers[i].gameObject.SetActive(visible);
                if(!visible)continue;
                Vector3 p=actor.position;
                Vector2 normalized = Vector2.ClampMagnitude(new Vector2(p.x / Mathf.Max(1f, _worldSize.x), p.z / Mathf.Max(1f, _worldSize.y)), .43f);
                _markers[i].anchoredPosition = Vector2.Scale(normalized, bounds);
                if (i == 0) _markers[i].localRotation = Quaternion.Euler(0f, 0f, -actor.eulerAngles.y);
            }
        }
    }
}
