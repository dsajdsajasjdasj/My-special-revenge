using SinRastro.Persistence;
using SinRastro.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SinRastro.UI
{
    public sealed class PauseController : MonoBehaviour
    {
        [SerializeField] private ThirdPersonController _locomotion;
        [SerializeField] private TMPro.TMP_Text _panel;
        private UnityEngine.InputSystem.InputActionMap _map;
        private UnityEngine.InputSystem.InputAction _toggle, _mode, _menu;
        private bool _paused, _wasMoving, _leaving;
        private float _previousTimeScale;
        private const string MenuPath = "Assets/Scenes/MainMenu.unity";

        private void Awake()
        {
            if (_locomotion == null || _panel == null) { Debug.LogError("Faltan referencias de pausa.", this); enabled = false; return; }
            _map = new UnityEngine.InputSystem.InputActionMap("Pausa");
            _toggle = _map.AddAction("Pausar", binding: "<Keyboard>/p");
            _mode = _map.AddAction("Presentación", binding: "<Keyboard>/f2");
            _menu = _map.AddAction("Menú principal", binding: "<Keyboard>/f10");
        }
        private void OnEnable()
        {
            if (_map == null) return;
            _toggle.performed += Toggle;
            _mode.performed += ChangeMode;
            _menu.performed += ReturnToMenu;
            _map.Enable();
        }
        private void OnDisable()
        {
            if (_map == null) return;
            _toggle.performed -= Toggle;
            _mode.performed -= ChangeMode;
            _menu.performed -= ReturnToMenu;
            _map.Disable();
            Resume(!_leaving);
        }
        private void OnDestroy() => _map?.Dispose();
        private void Toggle(UnityEngine.InputSystem.InputAction.CallbackContext _)
        {
            if (_leaving) return;
            if (_paused) { Resume(true); return; }
            _paused = true;
            _previousTimeScale = Time.timeScale;
            _wasMoving = _locomotion.enabled;
            _locomotion.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 0;
            _panel.transform.parent.gameObject.SetActive(true);
            Refresh(null);
        }
        private void Resume(bool restoreLocomotion)
        {
            if (!_paused) return;
            _paused = false;
            Time.timeScale = _previousTimeScale;
            if (_panel != null) _panel.transform.parent.gameObject.SetActive(false);
            if (restoreLocomotion && _locomotion != null) _locomotion.enabled = _wasMoving;
        }
        private void ChangeMode(UnityEngine.InputSystem.InputAction.CallbackContext _)
        {
            if (!_paused || _leaving) return;
            MainMenuController.SetCensored(!MainMenuController.IsCensored);
            Refresh(null);
        }
        private void ReturnToMenu(UnityEngine.InputSystem.InputAction.CallbackContext _)
        {
            if (!_paused || _leaving) return;
            var saves = SaveManager.Instance;
            string error = "No se pudo abrir el menú.";
            _leaving = saves != null ? saves.TryTravel(MenuPath, out error) : SceneUtility.GetBuildIndexByScenePath(MenuPath) >= 0 && SceneManager.LoadSceneAsync(MenuPath) != null;
            if (!_leaving) { Refresh(error); return; }
            Resume(false);
        }
        private void Refresh(string error)
        {
            string mode = MainMenuController.IsCensored ? "Censurada" : "Estilizada";
            _panel.text = $"PAUSA\n\nP · Reanudar\nF2 · Presentación: {mode}\nF10 · Menú principal" + (error == null ? "" : "\n" + error);
        }
    }
}
