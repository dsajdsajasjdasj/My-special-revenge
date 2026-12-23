using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class ArcadeIntegrationSmoke
{
    private const string Key = "SinRastro.ArcadeSmoke";
    private static float _start;
    private static int _step;
    private static Component _rival;
    private static Animator _animator;
    private static CharacterController _capsule;
    private static Rigidbody[] _bodies;
    private static bool _hit;
    private static string _error;
    static ArcadeIntegrationSmoke()
    {
        if (SessionState.GetString(Key, "") == "starting") EditorApplication.playModeStateChanged += Changed;
    }
    [MenuItem("Tools/Sin Rastro/Test Arcade Integration")]
    private static void Start()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().isDirty) return;
        EditorSceneManager.OpenScene("Assets/Scenes/SchoolScene.unity");
        SessionState.SetString(Key, "starting");
        EditorApplication.playModeStateChanged += Changed;
        EditorApplication.isPlaying = true;
    }
    private static void Changed(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredPlayMode) return;
        EditorApplication.playModeStateChanged -= Changed;
        EditorApplication.playModeStateChanged -= OnExit;
        EditorApplication.playModeStateChanged += OnExit;
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= Observe;
        _step = 0; _error = null; _hit = false;
        SessionState.SetString(Key, "running");
        Application.logMessageReceived += Observe;
        EditorApplication.update += Tick;
    }
    private static void OnExit(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.ExitingPlayMode) return;
        EditorApplication.playModeStateChanged -= OnExit;
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= Observe;
        _rival = null;
        _animator = null;
        _capsule = null;
        _bodies = null;
        if (SessionState.GetString(Key, "") == "running") SessionState.SetString(Key, "INTERRUPTED");
    }
    private static void Observe(string message, string trace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception) _error = message;
    }
    private static bool Down => (bool)_rival.GetType().GetProperty("IsDown").GetValue(_rival);
    private static void Assert(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    private static void Tick()
    {
        try
        {
            Assert(_error == null, _error);
            if (_step == 0)
            {
                var roots = SceneManager.GetActiveScene().GetRootGameObjects();
                var crowd = roots.Single(x => x.name == "Campus Crowd").GetComponent("CampusCrowd");
                if ((int)crowd.GetType().GetProperty("SpawnedCount").GetValue(crowd) == 0) return;
                Assert((int)crowd.GetType().GetProperty("ProfileCount").GetValue(crowd) == 100, "Expected 100 ambient profiles");
                var ambient = crowd.GetComponentsInChildren<Animator>();
                Assert(ambient.Length == 10 && ambient.All(a => a.avatar.isHuman && a.GetComponentsInChildren<MeshRenderer>().Length >= 3), "Expected 10 visibly dressed ambient humanoids");
                var models = roots.Where(x => x.GetComponent("ArcadeCharacterVisual") != null).ToArray();
                Assert(models.Length == 13 && models.All(x=>x.GetComponentInChildren<Animator>().avatar.isHuman), "Expected 13 humanoid visuals");
                _rival = roots.Single(x=>x.name=="Rival 01").GetComponent("ArcadeRagdoll");
                _animator = _rival.GetComponentInChildren<Animator>();
                _capsule = _rival.GetComponent<CharacterController>();
                _bodies = _animator.GetComponentsInChildren<Rigidbody>();
                Assert(_bodies.Length==11 && _bodies.All(b=>b.isKinematic) && _capsule.enabled,"Invalid initial animation/physics state");
                Assert((bool)_rival.GetType().GetMethod("TryReactAndDrop").Invoke(_rival,new object[] { Vector3.back, 1f }),"Reaction rejected");
                _start = Time.time; _step++; return;
            }
            Assert(Time.time-_start<5f,"Physics transition or recovery timed out");
            if (_step==1)
            {
                if (!Down) { _hit |= _animator.GetCurrentAnimatorStateInfo(0).IsName("HitReact") || _animator.GetNextAnimatorStateInfo(0).IsName("HitReact"); return; }
                Assert(_hit && !_capsule.enabled && !_animator.enabled && _bodies.All(b=>!b.isKinematic),"Reaction or physics handoff failed");
                _step++; return;
            }
            if (Down) return;
            Assert(_capsule.enabled && _animator.enabled && _bodies.All(b=>b.isKinematic),"Recovery did not restore locomotion");
            Assert((bool)_rival.GetType().GetMethod("TryDrop").Invoke(_rival,new object[]{Vector3.back,1f}) && Down,"Immediate arcade fall was delayed");
            Finish("PASS: 13 humanoids, reaction before fall, 11 dynamic bones, recovery, immediate arcade fall.");
        }
        catch(Exception e){ Finish("FAIL: "+e.Message); }
    }
    private static void Finish(string result)
    {
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= Observe;
        SessionState.SetString(Key,result);
        EditorApplication.isPlaying = false;
    }
}
