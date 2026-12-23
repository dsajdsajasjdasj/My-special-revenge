using SinRastro.Combat;
using SinRastro.NPC;
using SinRastro.Persistence;
using SinRastro.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SinRastro.Core
{
    public sealed class CampusInteractions : MonoBehaviour
    {
        [SerializeField] private Transform _player;
        [SerializeField] private TMPro.TMP_Text _hud;
        [SerializeField] private ArcadeRagdoll[] _rivals;
        [SerializeField] private TargetProfileSO[] _profiles;
        [SerializeField] private PrototypePatrol _witness;
        [SerializeField] private Transform _locker;
        [SerializeField] private Transform _workbench;
        [SerializeField] private Transform _exit;
        [SerializeField] private Transform[] _thermalUnits;
        [SerializeField] private Light _impact;
        private UnityEngine.InputSystem.InputActionMap _actions;
        private UnityEngine.InputSystem.InputAction _interact, _strike, _grapple, _prop, _sedate, _journal;
        private bool _gear, _stored, _journalOpen;
        private ArcadeCharacterVisual _visual;
        private UnityEngine.InputSystem.InputAction _guard;
        private int _observations, _incidents, _thermalIndex;
        private float _nextAction, _feedbackEnd;
        private string _feedback = "";
        private const float Reach = 2.5f;
        private const string Home = "Assets/Scenes/PlayerHomeScene.unity";

        private void Awake()
        {
            if (_player == null || _hud == null) { Debug.LogError("Falta jugador o HUD del campus.", this); enabled=false; return; }
            _actions = new UnityEngine.InputSystem.InputActionMap("Campus");
            _interact = _actions.AddAction("Interact", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/e");
            _strike = _actions.AddAction("Strike", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/f");
            _grapple = _actions.AddAction("Grapple", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/g");
            _prop = _actions.AddAction("Prop", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/h");
            _sedate = _actions.AddAction("Stun", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/t");
            _strike.AddBinding("<Keyboard>/1");
            _grapple.AddBinding("<Keyboard>/2");
            _prop.AddBinding("<Keyboard>/3");
            _sedate.AddBinding("<Keyboard>/4");
            _journal = _actions.AddAction("Journal", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/j");
            _guard = _actions.AddAction("Guard", UnityEngine.InputSystem.InputActionType.Button, "<Mouse>/rightButton");
            _player.TryGetComponent(out _visual);
            var inventory= SaveManager.Instance != null ? SaveManager.Instance.Current.Inventory : null;
            _gear = inventory != null && inventory.Contains("arcade-kit");
            if (_impact != null) _impact.enabled=false;
        }
        private void OnEnable()
        {
            if (_actions == null) return;
            _interact.performed+=Interact; _strike.performed+=Strike; _grapple.performed+=Grapple;
            _prop.performed+=Prop; _sedate.performed+=Sedate; _journal.performed+=Journal;
            _actions.Enable();
        }

        private void OnDisable()
        {
            if (_actions == null) return;
            _interact.performed-=Interact; _strike.performed-=Strike; _grapple.performed-=Grapple;
            _prop.performed-=Prop; _sedate.performed-=Sedate; _journal.performed-=Journal;
            _actions.Disable();
            if (_visual != null)
            {
                _visual.SetGuard(false);
                _visual.CancelImpact();
            }
            if (_impact != null) _impact.enabled = false;
        }
        private void OnDestroy()=> _actions?.Dispose();
        private bool CanAct => Time.timeScale > 0f && Cursor.lockState == CursorLockMode.Locked;
        private bool Near(Transform point) => point != null && (_player.position - point.position).sqrMagnitude < Reach * Reach;
        private CombatActionController _combat;
        private bool _thermalComplete;
        public int ThermalTotal => _thermalUnits?.Length ?? 0;
        public int ThermalProgress => _thermalComplete ? ThermalTotal : _thermalIndex;
        public bool HasArcadeKit => _gear;
        private void Strike(UnityEngine.InputSystem.InputAction.CallbackContext _) => Encounter(CombatActionController.Action.Strike, "Golpe arcade");
        private void Grapple(UnityEngine.InputSystem.InputAction.CallbackContext _) => Encounter(CombatActionController.Action.Grapple, "Agarre arcade");
        private void Prop(UnityEngine.InputSystem.InputAction.CallbackContext _) { if (_gear) Encounter(CombatActionController.Action.Prop, "Utilería arcade"); else if (CanAct) Feedback("Equipa utilería en el taller."); }
        private void Sedate(UnityEngine.InputSystem.InputAction.CallbackContext _) { if (_gear) Encounter(CombatActionController.Action.Stun, "Aturdimiento ficticio"); else if (CanAct) Feedback("Acción no desbloqueada. Visita el taller."); }
        private void Journal(UnityEngine.InputSystem.InputAction.CallbackContext _) { if (Time.timeScale > 0f) _journalOpen=!_journalOpen; }

        private void Encounter(CombatActionController.Action action, string label)
        {
            if (!CanAct) return;
            _combat ??= new CombatActionController(_player, _rivals, _witness, _visual, Reach);
            var status = _combat.TryResolve(action);
            if (status == CombatActionController.Status.NoTarget) { Feedback("Ningún rival a tu alcance."); return; }
            if (status != CombatActionController.Status.Accepted) return;
            var impact = _combat.LastImpact;
            _nextAction = impact.Time + (action == CombatActionController.Action.Strike ? .55f : action == CombatActionController.Action.Grapple ? .9f : .95f);
            _incidents++;
            if (impact.Witnessed) _observations++;
            Feedback(impact.Witnessed ? label + " · Testigo alertado" : label + " · Incidente registrado");
            if (_impact != null && !MainMenuController.IsCensored) { _impact.transform.position=impact.Point; _impact.enabled=true; }
        }

        private void Interact(UnityEngine.InputSystem.InputAction.CallbackContext _)
        {
            if (!CanAct) return;
            if (Near(_locker))
            {
                if (_gear) { _gear=false;_stored=true;Feedback("Utilería guardada en el casillero."); }
                else if (_stored) { _gear=true;_stored=false;Feedback("Utilería recuperada."); }
                else Feedback("Casillero vacío.");
            }
            else if (Near(_workbench)) { _gear=true;Feedback("Utilería y aturdimiento de prueba desbloqueados."); }
            else if (Near(_exit))
            {
                if (SaveManager.Instance != null) { if (!SaveManager.Instance.TryTravel(Home,out var error)) Feedback(error); }
                else if (SceneUtility.GetBuildIndexByScenePath(Home)>=0) SceneManager.LoadSceneAsync(Home);
                else Feedback("Refugio todavía no disponible.");
            }
            else
            {
                int unit = NearestThermalUnit();
                if (unit >= 0)
                {
                    if (unit!=_thermalIndex) { _thermalIndex=0;Feedback("Circuito reiniciado. Comienza en la unidad 1."); }
                    else if (++_thermalIndex==_thermalUnits.Length) { _thermalIndex=0;_thermalComplete=true;Feedback("Circuito térmico completado."); }
                    else Feedback("Unidad enlazada. Sigue con la " + (_thermalIndex+1) + ".");
                    return;
                }
                if (TryGetReconTarget(out var profile) && SaveManager.Instance != null)
                {
                    var progress=SaveManager.Instance.Current;
                    progress.ReconDay ??= new System.Collections.Generic.Dictionary<string,int>();
                    progress.ReconDay[profile.Id]=progress.Day;
                    Feedback("Reconocimiento registrado: " + profile.DisplayName + ". Puedes visitar mañana.");
                }
            }
    }

    private int NearestThermalUnit()
    {
        int nearest = -1;
        float distance = Reach * Reach;
        for (int i = 0; i < (_thermalUnits?.Length ?? 0); i++)
        {
            if (_thermalUnits[i] == null) continue;
            float sqrDistance = (_player.position - _thermalUnits[i].position).sqrMagnitude;
            if (sqrDistance >= distance) continue;
            distance = sqrDistance;
            nearest = i;
        }
        return nearest;
    }

    private bool TryGetReconTarget(out TargetProfileSO profile)
    {
        int count = Mathf.Min(_rivals?.Length ?? 0, _profiles?.Length ?? 0);
        for (int i = 0; i < count; i++)
            if (_rivals[i] != null && !_rivals[i].IsDown && _profiles[i] != null && !string.IsNullOrEmpty(_profiles[i].Id) && Near(_rivals[i].transform))
            { profile = _profiles[i]; return true; }
        profile = null;
        return false;
    }

    private (string hint, string feedback, bool journal, int incidents, int observations) _lastHud;
    private void Feedback(string message) { _feedback = message; _feedbackEnd = Time.time + 3f; }
    private void Update()
    {
        _visual?.SetGuard(CanAct && _guard.IsPressed());
        if (_impact!= null && _impact.enabled && Time.time >= _nextAction - .35f) _impact.enabled = false;
        string hint = "Clic · Capturar cursor | WASD · Mover | J · Diario";
        if (CanAct)
        {
            hint = "F · Golpe  G · Agarre  H · Utilería  T · Aturdimiento  |  J · Diario";
            if (Near(_locker)) hint = "E · Casillero";
            else if (Near(_workbench)) hint = "E · Taller";
            else if (Near(_exit)) hint = "E · Volver a casa";
            else if (NearestThermalUnit() >= 0) hint = "E · Activar unidad térmica en orden";
            else if (TryGetReconTarget(out var profile)) hint = profile.DisplayName;
        }
        var view = (hint, Time.time < _feedbackEnd ? _feedback : null, _journalOpen, _incidents, _observations);
        if (view.Equals(_lastHud)) return;
        _lastHud = view;
        if (CanAct && TryGetReconTarget(out var current) && hint == current.DisplayName) hint = "E · Reconocer a " + hint;
        if (view.Item2 != null) hint = view.Item2 + "\n" + hint;
        if (_journalOpen) hint = $"DIARIO · Incidentes: {_incidents}  |  Observaciones de testigo: {_observations}\n{hint}";
        _hud.text = hint;
    }
    }
}
