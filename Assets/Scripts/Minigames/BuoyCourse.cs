using SinRastro.Persistence;
using SinRastro.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
namespace SinRastro.Minigames
{
    public sealed class BuoyCourse : MonoBehaviour
    {
        [SerializeField] private Transform _player;
        [SerializeField] private Transform[] _markers;
        [SerializeField] private TMPro.TMP_Text _hud;
        [SerializeField, Min(.1f)] private float _fallDepth = .6f;
        private ThirdPersonController _locomotion;
        private Vector3 _startPosition;
        private int _next;
        private float _started = -1f;
        private UnityEngine.InputSystem.InputAction _leave;
        private const string Home = "Assets/Scenes/PlayerHomeScene.unity";
        private void Awake()
        {
            if (_player != null) _locomotion = _player.GetComponent<ThirdPersonController>();
            if (_locomotion == null || _hud == null || _markers == null || _markers.Length == 0) { enabled=false; return; }
            foreach (var marker in _markers) if (marker == null) { Debug.LogError("Falta una boya en el circuito.", this); enabled=false; return; }
            _startPosition = _player.position;
            _leave=new UnityEngine.InputSystem.InputAction("Regresar", binding:"<Keyboard>/e");
            RefreshHud();
        }
        private void OnEnable(){ if(_leave==null)return;_leave.performed+=Leave;_leave.Enable(); }
        private void OnDisable(){ if(_leave==null)return;_leave.performed-=Leave;_leave.Disable(); }
        private void OnDestroy()=>_leave?.Dispose();
        private void Leave(UnityEngine.InputSystem.InputAction.CallbackContext _)
        {
            if (Cursor.lockState != CursorLockMode.Locked) return;
            if (SaveManager.Instance != null) { if(!SaveManager.Instance.TryTravel(Home,out var error))Debug.LogWarning(error,this); }
            else if(SceneUtility.GetBuildIndexByScenePath(Home)>=0)SceneManager.LoadSceneAsync(Home);
        }
        private void Update()
        {
            if (_player.position.y < _startPosition.y - _fallDepth)
            {
                _locomotion.Relocate(_startPosition);
                if (_next < _markers.Length) { _next = 0; _started = -1f; RefreshHud(); }
                return;
            }
            if (_next >= _markers.Length || (_markers[_next].position-_player.position).sqrMagnitude >= 3.25f) return;
            if (_started < 0f) _started = Time.time;
            _next++;
            RefreshHud();
        }
        private void RefreshHud()
        {
            string message = _next == _markers.Length ? $"RESCATE COMPLETADO · {Time.time - _started:F1} s" : $"RESCATE COSTERO · Sigue la boya {_next+1} de {_markers.Length}";
            _hud.text = message + "\nClic · Capturar cursor | WASD · Recorrer el muelle | E · Regresar";
        }
    }
}
