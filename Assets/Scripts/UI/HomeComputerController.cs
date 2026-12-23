using SinRastro.Data;
using SinRastro.NPC;
using SinRastro.Persistence;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SinRastro.UI
{
    public sealed class HomeComputerController : MonoBehaviour
    {
        [SerializeField] private Transform _player, _pc, _bed, _shower, _door, _desk, _coast;
        [SerializeField] private TMPro.TMP_Text _hud;
        [SerializeField] private ItemDefinition[] _shop;
        [SerializeField] private TargetProfileSO[] _profiles;
        [SerializeField] private bool _residence;
        private UnityEngine.InputSystem.InputActionMap _map;
        private UnityEngine.InputSystem.InputAction _interact, _next, _switchTab, _select;
        private bool _terminal, _visits;
        private int _selected;
        private float _messageEnd;
        private string _message = "";
        private const string School="Assets/Scenes/SchoolScene.unity", Home="Assets/Scenes/PlayerHomeScene.unity", Residence="Assets/Scenes/TargetHomeScene.unity", Coast="Assets/Scenes/CoastChallenge.unity";
        private SaveManager Saves => SaveManager.Instance;
        private int Count => _visits ? _profiles?.Length ?? 0 : _shop?.Length ?? 0;
        private bool Near(Transform t) => t!=null && (t.position-_player.position).sqrMagnitude<5.5f;

        private void Awake()
        {
            if(_player==null || _hud==null) { Debug.LogError("Falta jugador o HUD en la casa.",this);enabled=false;return; }
            _map=new UnityEngine.InputSystem.InputActionMap("Casa");
            _interact=_map.AddAction("Usar",UnityEngine.InputSystem.InputActionType.Button,"<Keyboard>/e");
            _next=_map.AddAction("Siguiente",UnityEngine.InputSystem.InputActionType.Button,"<Keyboard>/2");
            _switchTab=_map.AddAction("Cambiar pestaña",UnityEngine.InputSystem.InputActionType.Button,"<Keyboard>/1");
            _select=_map.AddAction("Confirmar",UnityEngine.InputSystem.InputActionType.Button,"<Keyboard>/3");
        }
        private void OnEnable()
        {
            if(_map==null)return;
            _interact.performed+=Use;_next.performed+=Next;_switchTab.performed+=Switch;_select.performed+=Select;_map.Enable();
        }
        private void OnDisable()
        {
            if(_map==null)return;
            _interact.performed-=Use;_next.performed-=Next;_switchTab.performed-=Switch;_select.performed-=Select;_map.Disable();
        }
        private void OnDestroy()=>_map?.Dispose();
        private void Use(UnityEngine.InputSystem.InputAction.CallbackContext _)
        {
            if(Cursor.lockState!=CursorLockMode.Locked)return;
            if(_terminal) { _terminal=false;return; }
            if(Near(_door)) { Travel(_residence?Home:School);return; }
            if(_residence) { if(Near(_desk)) { var p=FindProfile(Saves?.Current.VisitingTarget);Say(p==null?"Esta residencia no tiene una visita activa.":"Conversación con " + p.DisplayName + " registrada en la visita."); }return; }
            if(Near(_coast)) Travel(Coast);
            else if(Near(_pc)) _terminal=true;
            else if (Near(_bed))
            {
                var saves = Saves;
                if (saves == null) Say("Abre una partida desde el menú para avanzar el día.");
                else if (!saves.TryAdvanceDay(out var error)) Say(error);
                else Say("Día " + saves.Current.Day);
            }
            else if(Near(_shower)) Say("Ducha completada. El expediente no cambia.");
        }
        private bool CanUseTerminal => Cursor.lockState == CursorLockMode.Locked && _terminal && Near(_pc);
        private void Next(UnityEngine.InputSystem.InputAction.CallbackContext _) { if(CanUseTerminal && Count>0) _selected=(_selected+1)%Count; }
        private void Switch(UnityEngine.InputSystem.InputAction.CallbackContext _) { if(CanUseTerminal) { _visits=!_visits;_selected=0; } }
        private void Select(UnityEngine.InputSystem.InputAction.CallbackContext _)
        {
            if(!CanUseTerminal || Count==0)return;
            if(Saves==null){Say("Abre una partida desde el menú.");return;}
            var p=Saves.Current;
            if(_visits)
            {
                var profile=_profiles[_selected];
                if(!CanVisit(p,profile)){Say("Requiere reconocimiento de ese rival el día anterior.");return;}
                var old=p.VisitingTarget;
                p.VisitingTarget=profile.Id;
                if(!Travel(Residence))p.VisitingTarget=old;
                return;
            }
            var item=_shop[_selected];
            if(item==null || string.IsNullOrEmpty(item.Id)){Say("Oferta no disponible.");return;}
            p.Inventory ??= new System.Collections.Generic.List<string>();
            if(p.Inventory.Contains(item.Id)){Say("Ya tienes ese objeto.");return;}
            if(p.Money<item.Price){Say("Saldo insuficiente.");return;}
            p.Money-=item.Price;p.Inventory.Add(item.Id);
            if(!Saves.TrySaveSlot(Saves.ActiveSlot,out var error)) { p.Money+=item.Price;p.Inventory.Remove(item.Id);Say(error); }
            else Say("Compra completada: " + item.DisplayName);
        }
        private static bool CanVisit(SaveManager.Progress p, TargetProfileSO t)=>p!=null && p.Day>1 && t!=null && p.ReconDay!=null && p.ReconDay.TryGetValue(t.Id,out int day) && day==p.Day-1;
        private TargetProfileSO FindProfile(string id) { foreach(var t in _profiles ?? System.Array.Empty<TargetProfileSO>()) if(t!=null && t.Id==id)return t;return null; }
        private bool Travel(string path)
        {
            if(Saves!=null){if (Saves.TryTravel(path,out var error))return true;Say(error);return false;}
            if(SceneUtility.GetBuildIndexByScenePath(path)<0){Say("Destino no disponible.");return false;}
            return SceneManager.LoadSceneAsync(path)!=null;
        }
        private void Say(string text){_message=text;_messageEnd=Time.time+3;}
        private (int day, int money, string target, string hint, string message, bool terminal, bool visits, int selection) _lastView;

        private void Update()
        {
            if (!Near(_pc) || Cursor.lockState != CursorLockMode.Locked) _terminal = false;
            var p = Saves?.Current;
            string hint = "Clic · Capturar cursor | WASD · Mover";
            if (Near(_door)) hint = "E · Salir";
            else if (_residence && Near(_desk)) hint = "E · Conversar";
            else if (Near(_pc)) hint = "E · Computador";
            else if (!_residence && Near(_bed)) hint = "E · Descansar";
            else if (!_residence && Near(_shower)) hint = "E · Ducharse";
            else if (Near(_coast)) hint = "E · Reto costero";
            var view = (p?.Day ?? 1, p?.Money ?? 0, p?.VisitingTarget, hint, Time.time < _messageEnd ? _message : null, _terminal, _visits, _selected);
            if (view.Equals(_lastView)) return;
            _lastView = view;
            string s = _residence ? "RESIDENCIA · " + (FindProfile(p?.VisitingTarget)?.DisplayName ?? "Sin visita activa") : $"REFUGIO · Día {p?.Day ?? 1} · Saldo {p?.Money ?? 0}";
            if (_terminal)
            {
                string row = "Sin entradas";
                if (_visits && Count > 0) { var t = _profiles[_selected]; row = (t != null ? t.DisplayName : "Sin perfil") + (CanVisit(p, t) ? " · Disponible" : " · Bloqueado"); }
                if (!_visits && Count > 0) { var t = _shop[_selected]; if (t != null) row = t.DisplayName + " · " + t.Price + " créditos"; }
                s += "\nPC / " + (_visits ? "EXPEDIENTES" : "TIENDA") + "  •  " + row + "\n1 · Pestaña   2 · Siguiente   3 · Confirmar   E · Cerrar";
            }
            else s += "\n" + hint;
            if (view.Item5 != null) s += "\n" + view.Item5;
            _hud.text = s;
        }
    }
}
