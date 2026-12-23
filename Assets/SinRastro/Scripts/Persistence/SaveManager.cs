using System;
using System.IO;
using System.Text.Json;
using SinRastro.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SinRastro.Persistence
{
    [DisallowMultipleComponent]
    public sealed class SaveManager : MonoBehaviour
    {
        public sealed class Progress
        {
            public int Version { get; set; } = 1;
            public string ScenePath { get; set; } = "";
            public int Day { get; set; } = 1;
            public int Money { get; set; }
            public System.Collections.Generic.List<string> Inventory { get; set; } = new();
            public System.Collections.Generic.Dictionary<string, int> ReconDay { get; set; } = new();
            public string VisitingTarget { get; set; } = "";
        }

        private const int CurrentVersion = 1;
        private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

        [SerializeField, Range(1, 3)] private int _activeSlot = 1;
        [SerializeField] private bool _autosave = true;

        public static SaveManager Instance { get; private set; }
        public Progress Current { get; private set; } = new();
        public int ActiveSlot => _activeSlot;
        private bool _changingScene;
        private string _destination;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => Instance = null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.activeSceneChanged += OnActiveSceneChanged;
        }

        private const string MenuPath = "Assets/Scenes/MainMenu.unity";
        private const string OldScenePath = "Assets/Scenes/SampleScene.unity";

        private void Start()
        {
            var path = SceneManager.GetActiveScene().path;
            if (IsPlayable(path))
            {
                // Direct Editor launches have no selected slot; don't overwrite a real run.
                _autosave = false;
                Enter(path);
            }
        }

        public int FindEmptySlot()
        {
            for (int slot = 1; slot <= 3; slot++)
                if (!File.Exists(PathFor(slot))) return slot;
            return 0;
        }

        public int FindContinuableSlot()
        {
            for (int slot = 1; slot <= 3; slot++)
            {
                try
                {
                    if (!File.Exists(PathFor(slot))) continue;
                    var value = JsonSerializer.Deserialize<Progress>(File.ReadAllText(PathFor(slot)), Options);
                    if (value != null && value.Version == CurrentVersion && value.Day > 0 && value.Money >= 0 && IsPlayable(value.ScenePath)) return slot;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
            }
            return 0;
        }

        public bool TryNewGame(string path, out string error)
        {
            int slot = FindEmptySlot();
            if (slot == 0) { error = "No hay ranuras vacías. No se sobrescribió ninguna partida."; return false; }
            if (!IsPlayable(path)) { error = "El destino no es jugable."; return false; }
            if (!BeginScene(path, out error)) return false;
            _activeSlot = slot;
            Current = new Progress { Money = 100 };
            return true;
        }

        private static bool IsPlayable(string path) => !string.IsNullOrEmpty(path) && path != MenuPath &&
            path != OldScenePath && SceneUtility.GetBuildIndexByScenePath(path) >= 0;

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            if (Instance == this) Instance = null;
        }

        public bool TrySaveSlot(int slot, out string error)
        {
            if (!IsSlot(slot) || _changingScene)
            {
                error = "Ranura inválida o transición en curso.";
                return false;
            }

            var path = PathFor(slot);
            var temporary = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(temporary, JsonSerializer.Serialize(Current, Options));
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                error = ex.Message;
                return false;
            }
            error = null;
            EventBus.PublishSlotSaved(slot);
            return true;
        }

        public bool TryLoadSlot(int slot, out string error)
        {
            if (!IsSlot(slot) || _changingScene)
            {
                error = "Ranura inválida o transición en curso.";
                return false;
            }
            Progress loaded;
            try
            {
                loaded = JsonSerializer.Deserialize<Progress>(File.ReadAllText(PathFor(slot)), Options);
                if (loaded == null || loaded.Version != CurrentVersion || loaded.Day < 1 || loaded.Money < 0 ||
                    string.IsNullOrEmpty(loaded.ScenePath))
                {
                    error = "Guardado inválido o versión incompatible.";
                    return false;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                error = ex.Message;
                return false;
            }

            if (!IsPlayable(loaded.ScenePath))
            {
                error = "La escena guardada no está disponible. El archivo se ha conservado.";
                return false;
            }
            if (loaded.ScenePath != SceneManager.GetActiveScene().path && !BeginScene(loaded.ScenePath, out error))
                return false;
            Current = loaded;
            _activeSlot = slot;
            error = null;
            EventBus.PublishSlotLoaded(slot);
            return true;
        }

        public bool TryAdvanceDay(out string error)
        {
            if (Current.Day == int.MaxValue)
            {
                error = "Se alcanzó el límite de días.";
                return false;
            }
            int previous = Current.Day;
            Current.Day = previous + 1;
            if (TrySaveSlot(_activeSlot, out error)) return true;
            Current.Day = previous;
            return false;
        }

        public bool TryTravel(string scenePath, out string error)
        {
            if (!CanBegin(scenePath, out error)) return false;
            var previousPath = SceneManager.GetActiveScene().path;
            if (_autosave && IsPlayable(previousPath) && !TrySaveSlot(_activeSlot, out error)) return false;
            if (!BeginScene(scenePath, out error)) return false;
            EventBus.PublishSceneLeaving(previousPath);
            return true;
        }

        private bool BeginScene(string scenePath, out string error)
        {
            if (!CanBegin(scenePath, out error)) return false;
            _destination = scenePath;
            _changingScene = true;
            if (SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Single) != null) return true;
            _changingScene = false;
            _destination = null;
            error = "Unity no pudo iniciar la carga.";
            return false;
        }

        private bool CanBegin(string scenePath, out string error)
        {
            error = null;
            if (_changingScene) error = "Ya hay una transición en curso.";
            else if (string.IsNullOrEmpty(scenePath) || SceneUtility.GetBuildIndexByScenePath(scenePath) < 0)
                error = "Añade la escena al perfil de build activo antes de viajar.";
            else if (scenePath == SceneManager.GetActiveScene().path) error = "La escena ya está activa.";
            return error == null;
        }

        private void OnActiveSceneChanged(Scene previous, Scene next)
        {
            if (Instance != this) return;
            if (_changingScene && next.path != _destination) return;
            if (!_changingScene && !IsPlayable(previous.path) && !IsPlayable(next.path)) return;
            _changingScene = false;
            _destination = null;
            if (IsPlayable(next.path)) Enter(next.path);
            else EventBus.PublishSceneEntered(next.path);
        }

        private void Enter(string scenePath)
        {
            Current.ScenePath = scenePath;
            EventBus.PublishSceneEntered(scenePath);
            if (_autosave && !TrySaveSlot(_activeSlot, out var error)) Debug.LogWarning(error, this);
        }

        private static bool IsSlot(int slot) => slot >= 1 && slot <= 3;
#if UNITY_EDITOR
        internal static string EditorSaveDirectoryOverride { get; set; }
#endif
        private static string PathFor(int slot)
        {
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(EditorSaveDirectoryOverride))
                return Path.Combine(EditorSaveDirectoryOverride, $"slot-{slot}.json");
#endif
            return Path.Combine(Application.persistentDataPath, "SinRastro", $"slot-{slot}.json");
        }
    }
}
