using System;
using System.IO;
using System.Linq;
using System.Reflection;
using SinRastro.Persistence;
using SinRastro.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using InputContext = UnityEngine.InputSystem.InputAction.CallbackContext;

[InitializeOnLoad]
internal static class SinRastroStabilizationTest
{
    private const string Key = "SinRastro.StabilizationTest";
    private const string Scenes = "Assets/Scenes/";
    private static string _directory;
    private static string _next;
    private static string _runtimeError;
    private static int _step, _frames;
    private static double _start;
    static SinRastroStabilizationTest()
    {
        if (SessionState.GetString(Key, "") == "armed") EditorApplication.delayCall += Start;
        else if (SessionState.GetString(Key, "") == "starting") EditorApplication.playModeStateChanged += Changed;
    }
    [MenuItem("Tools/Sin Rastro/Run Stabilization Regression")]
    private static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != Scenes + "MainMenu.unity" || SceneManager.GetActiveScene().isDirty)
        {
            Debug.LogWarning("Abre MainMenu y guarda sus cambios antes de ejecutar la regresión.");
            return;
        }
        Start();
    }
    [MenuItem("Tools/Sin Rastro/Run Save Regression (Edit Mode)")]
    private static void CheckSaveEditMode()
    {
        string folder = Path.Combine(Path.GetTempPath(), "SinRastro-edit-" + Guid.NewGuid().ToString("N"));
        GameObject owner = null;
        var setup = UnityEditor.SceneManagement.EditorSceneManager.GetSceneManagerSetup();
        try
        {
            if (SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save the current scene first.");
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scenes + "SchoolScene.unity");
            Directory.CreateDirectory(folder);
            SetDirectory(folder);
            owner = new GameObject("Temporary Save Test");
            var save = owner.AddComponent<SaveManager>();
            save.Current.ScenePath = Scenes + "SchoolScene.unity";
            save.Current.Money = 83;
            save.Current.Inventory.Add("arcade-kit");
            save.Current.ReconDay["rival-1"] = 1;
            File.WriteAllText(Path.Combine(folder,"slot-2.json"),"broken");
            File.WriteAllText(Path.Combine(folder,"slot-3.json"),"{\"ScenePath\":\"Assets/Scenes/SampleScene.unity\"}");
            Check(!save.TryLoadSlot(2,out _) && !save.TryLoadSlot(3,out _),"Broken or retired slots were accepted");
            Check(save.TryAdvanceDay(out var error),error);
            save.Current.Money = 0;
            save.Current.Inventory.Clear();
            Check(save.TryLoadSlot(1,out error),error);
            Check(save.Current.Day==2 && save.Current.Money==83 && save.Current.Inventory.Contains("arcade-kit") && save.Current.ReconDay["rival-1"]==1,"Progress did not round-trip");
            var blocked = Path.Combine(folder,"blocked");
            File.WriteAllText(blocked,"not a folder");
            SetDirectory(blocked);
            Check(!save.TryAdvanceDay(out _) && save.Current.Day==2,"Failed write did not roll back the day");
            Check(File.ReadAllText(Path.Combine(folder,"slot-2.json"))=="broken","Corrupt slot changed");
            SessionState.SetString(Key+".Edit", "PASS: JSON round-trip, retirement/corruption rejection, failed write rollback, original slots untouched.");
        }
        catch (Exception ex) { SessionState.SetString(Key+".Edit", "FAIL: " + ex); }
        finally
        {
            if (owner != null) UnityEngine.Object.DestroyImmediate(owner);
            SetDirectory(null);
            if (Directory.Exists(folder)) Directory.Delete(folder,true);
            if (setup.Length>0) UnityEditor.SceneManagement.EditorSceneManager.RestoreSceneManagerSetup(setup);
        }
    }
    private static void Start()
    {
        SessionState.SetString(Key, "starting");
        EditorApplication.playModeStateChanged += Changed;
        EditorApplication.isPlaying = true;
    }
    private static void Changed(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredPlayMode) return;
        EditorApplication.playModeStateChanged -= Changed;
        _directory = Path.Combine(Path.GetTempPath(), "SinRastro-test-" + Guid.NewGuid().ToString("N"));
        SetDirectory(_directory);
        _start = EditorApplication.timeSinceStartup;
        _step = _frames = 0;
        _next = "MainMenu";
        _runtimeError = null;
        Application.logMessageReceived += Observe;
        EditorApplication.update += Tick;
    }
    private static void SetDirectory(string value) => typeof(SaveManager).GetProperty("EditorSaveDirectoryOverride", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, value);
    private static void Observe(string msg, string trace, LogType type) { if (type == LogType.Error || type == LogType.Exception) _runtimeError = msg; }
    private static void Check(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
    private static Component Get(string type) => SceneManager.GetActiveScene().GetRootGameObjects().Select(g => g.GetComponent(type)).First(c => c != null);
    private static FieldInfo Field(Component c, string name) => c.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
    private static void Press(Component c, string method) => c.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(c, new object[] { default(InputContext) });
    private static void Travel(SaveManager saves, string scene) { Check(saves.TryTravel(Scenes + scene + ".unity", out var error), error); _next = scene; }
    private static void Tick()
    {
        try
        {
            Check(EditorApplication.timeSinceStartup - _start < 20, "Timed out at step " + _step + " waiting for " + _next);
            Check(_runtimeError == null, _runtimeError);
            if (SceneManager.GetActiveScene().name != _next) { _frames = 0; return; }
            if (++_frames < 4) return;
            _frames = 0;
            var save = SaveManager.Instance;
            Check(save != null, "Missing SaveManager");
            switch (_step++)
            {
                case 0:
                    Directory.CreateDirectory(_directory);
                    File.WriteAllText(Path.Combine(_directory,"slot-1.json"),"invalid JSON");
                    File.WriteAllText(Path.Combine(_directory,"slot-3.json"),"{\"ScenePath\":\"Assets/Scenes/SampleScene.unity\"}");
                    Check(save.FindContinuableSlot()==0 && save.FindEmptySlot()==2,"Invalid slots treated as playable or empty");
                    Check(save.TryNewGame(Scenes+"SchoolScene.unity",out var e),e);
                    _next="SchoolScene";
                    break;
                case 1:
                    Check(save.ActiveSlot==2 && save.Current.Money==100,"New game slot or balance incorrect");
                    save.Current.ReconDay["rival-1"]=save.Current.Day;
                    var campus=Get("CampusInteractions");
                    var units=(Transform[])Field(campus,"_thermalUnits").GetValue(campus);
                    var mover=(Transform)Field(campus,"_player").GetValue(campus);
                    mover.GetComponent<ThirdPersonController>().Relocate(Vector3.Lerp(units[0].position,units[1].position,.64f)-Vector3.up*.95f);
                    Check((int)campus.GetType().GetMethod("NearestThermalUnit",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(campus,null)==1,"Thermal unit selection did not choose nearest");
                    Travel(save,"PlayerHomeScene");
                    break;
                case 2:
                    var blocked=Path.Combine(_directory,"blocked");
                    File.WriteAllText(blocked,"not a directory");
                    SetDirectory(blocked);
                    Check(!save.TryAdvanceDay(out _) && save.Current.Day==1,"Failed save changed the day");
                    SetDirectory(_directory);
                    Check(save.TryAdvanceDay(out _) && save.Current.Day==2,"Successful rest did not persist");
                    var home=Get("HomeComputerController");
                    var pc=(Transform)Field(home,"_pc").GetValue(home);
                    ((Transform)Field(home,"_player").GetValue(home)).GetComponent<ThirdPersonController>().Relocate(pc.position-Vector3.forward*1.4f-Vector3.up*1.1f);
                    Field(home,"_terminal").SetValue(home,true);
                    Cursor.lockState=CursorLockMode.None;
                    Press(home,"Select");
                    Check(save.Current.Money==100,"Unlocked cursor accepted a purchase");
                    var terminalPosition = (Transform)Field(home,"_player").GetValue(home);
                    Cursor.lockState=CursorLockMode.Locked;
                    var effectiveLock = Cursor.lockState;
                    Press(home,"Select");Press(home,"Select");
                    Check(save.Current.Money==80 && save.Current.Inventory.SequenceEqual(new[]{"arcade-kit"}),
                        $"Purchase or duplicate guard failed (balance={save.Current.Money}, cursor={effectiveLock}, focus={EditorWindow.focusedWindow?.GetType().Name}, terminal={Field(home,"_terminal").GetValue(home)}, distance={Vector3.Distance(terminalPosition.position, pc.position):F2}, selected={Field(home,"_selected").GetValue(home)}, message={Field(home,"_message").GetValue(home)})");
                    save.Current.Money=0;
                    Press(home,"Next");Press(home,"Select");
                    Check(save.Current.Money==0 && save.Current.Inventory.Count==1,"Insufficient funds purchase was accepted");
                    save.Current.Money=80;
                    Press(home,"Switch");Press(home,"Next");Press(home,"Select");
                    Check(string.IsNullOrEmpty(save.Current.VisitingTarget),"Wrong rival visit accepted");
                    Field(home,"_selected").SetValue(home,0);
                    Press(home,"Select");
                    Check(save.Current.VisitingTarget=="rival-1","Valid visit rejected");
                    _next="TargetHomeScene";
                    break;
                case 3:
                    Travel(save,"MainMenu");
                    break;
                case 4:
                    Check(save.FindContinuableSlot()==2,"Continue did not find the saved slot");
                    save.Current.Day=99;save.Current.Money=0;save.Current.Inventory.Clear();
                    Check(save.TryLoadSlot(2,out var err),err);
                    Check(save.Current.Day==2 && save.Current.Money==80 && save.Current.Inventory.Contains("arcade-kit") && save.Current.VisitingTarget=="rival-1","Continue did not restore saved data");
                    _next="TargetHomeScene";
                    break;
                case 5:
                    Travel(save,"CoastChallenge");
                    break;
                case 6:
                    var course=Get("BuoyCourse");
                    var player=((Transform)Field(course,"_player").GetValue(course)).GetComponent<ThirdPersonController>();
                    player.Relocate(new Vector3(5,-1.5f,0));
                    break;
                case 7:
                    var water=Get("BuoyCourse");
                    Check(((Transform)Field(water,"_player").GetValue(water)).position.y>-.4f,"Dock recovery did not reset the player");
                    var pause=Get("PauseController");
                    Press(pause,"Toggle");
                    Check(Time.timeScale==0 && Cursor.lockState!=CursorLockMode.Locked,"Pause failed to freeze play and release cursor");
                    Press(pause,"Toggle");
                    Check(Time.timeScale>0,"Resume failed to restore time");
                    Check(File.ReadAllText(Path.Combine(_directory,"slot-1.json"))=="invalid JSON","Corrupt slot overwritten");
                    Finish("PASS: isolated slots; nearest thermal unit; failed and successful rest; PC focus, purchases and duplicate/insufficient-funds checks; correct visit; Continue reload from disk; dock fall recovery; pause and resume.");
                    break;
            }
        }
        catch (Exception ex) { Finish("FAIL: step " + _step + ": " + ex); }
    }
    private static void Finish(string result)
    {
        EditorApplication.update-=Tick;Application.logMessageReceived-=Observe;
        Time.timeScale=1;
        SetDirectory(null);
        if(Directory.Exists(_directory))Directory.Delete(_directory,true);
        SessionState.SetString(Key,result);
        EditorApplication.isPlaying=false;
    }
}
