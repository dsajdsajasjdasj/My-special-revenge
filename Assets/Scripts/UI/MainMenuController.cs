using SinRastro.Persistence;
using UnityEngine;

namespace SinRastro.UI
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private SaveManager _saveManager;
        [SerializeField] private UnityEngine.UI.Button _newGame;
        [SerializeField] private UnityEngine.UI.Button _continue;
        [SerializeField] private UnityEngine.UI.Button _options;
        [SerializeField] private UnityEngine.UI.Button _content;
        [SerializeField] private UnityEngine.UI.Button _quit;
        [SerializeField] private TMPro.TMP_Text _status;
        [SerializeField] private TMPro.TMP_Text _modeLabel;
        private const string SchoolPath = "Assets/Scenes/SchoolScene.unity";
        private const string ModeKey = "SinRastro.Censored";
        private SaveManager _manager;
        public static bool IsCensored => PlayerPrefs.GetInt(ModeKey, 0) != 0;

        private void OnEnable()
        {
            if (_newGame == null || _continue == null || _options == null || _content == null || _quit == null || _status == null || _modeLabel == null)
            {
                Debug.LogError("Faltan referencias del menú principal.", this);
                enabled = false;
                return;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _newGame.onClick.AddListener(NewGame);
            _continue.onClick.AddListener(Continue);
            _options.onClick.AddListener(ToggleOptions);
            _content.onClick.AddListener(ToggleContent);
            _quit.onClick.AddListener(Application.Quit);
            _content.gameObject.SetActive(false);
            RefreshMode();
        }

        private void Start()
        {
            _manager = SaveManager.Instance != null ? SaveManager.Instance : _saveManager;
            if (_manager == null) { _status.text = "No se encontró el gestor de partidas."; return; }
            _continue.interactable = _manager.FindContinuableSlot() != 0;
            _newGame.interactable = _manager.FindEmptySlot() != 0;
            if (!_newGame.interactable)
            {
                _status.text = "No hay ranuras vacías.";
                var events = UnityEngine.EventSystems.EventSystem.current;
                if (events != null) events.SetSelectedGameObject((_continue.interactable ? _continue : _options).gameObject);
            }
        }

        private void OnDisable()
        {
            if (_newGame != null) _newGame.onClick.RemoveListener(NewGame);
            if (_continue != null) _continue.onClick.RemoveListener(Continue);
            if (_options != null) _options.onClick.RemoveListener(ToggleOptions);
            if (_content != null) _content.onClick.RemoveListener(ToggleContent);
            if (_quit != null) _quit.onClick.RemoveListener(Application.Quit);
        }

        private void NewGame()
        {
            if (_manager != null && !_manager.TryNewGame(SchoolPath, out var error)) _status.text = error;
        }

        private void Continue()
        {
            if (_manager == null) return;
            int slot = _manager.FindContinuableSlot();
            if (slot == 0) { _status.text = "No hay una partida compatible."; return; }
            if (!_manager.TryLoadSlot(slot, out var error)) _status.text = error;
        }

        private void ToggleOptions() => _content.gameObject.SetActive(!_content.gameObject.activeSelf);
        private void ToggleContent()
        {
            SetCensored(!IsCensored);
            RefreshMode();
        }

        public static void SetCensored(bool value)
        {
            PlayerPrefs.SetInt(ModeKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void RefreshMode() => _modeLabel.text = IsCensored ? "Presentación: censurada" : "Presentación: estilizada";
    }
}
