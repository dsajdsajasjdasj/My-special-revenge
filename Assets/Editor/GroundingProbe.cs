using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class GroundingProbe
{
    private const string Key = "SinRastro.GroundingProbe";
    private static readonly List<Vector3> Vertices = new();
    private static readonly Animator[] Actors = new Animator[2];
    private static readonly string[] Names = { "Player", "Rival 01" };
    private static readonly float[] Minimum = new float[6];
    private static readonly string[] Samples = new string[6];
    private static Mesh _mesh;
    private static double _start;
    private static bool _sampled;

    static GroundingProbe()
    {
        if (SessionState.GetString(Key, "") == "starting") EditorApplication.playModeStateChanged += OnMode;
    }

    [MenuItem("Tools/Sin Rastro/Measure Grounding")]
    private static void Start()
    {
        if (SceneManager.GetActiveScene().isDirty || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().name != "SchoolScene") EditorSceneManager.OpenScene("Assets/Scenes/SchoolScene.unity");
        SessionState.SetString(Key, "starting");
        EditorApplication.playModeStateChanged -= OnMode;
        EditorApplication.playModeStateChanged += OnMode;
        EditorApplication.isPlaying = true;
    }

    private static void OnMode(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.ExitingPlayMode)
        {
            EditorApplication.playModeStateChanged -= OnMode;
            EditorApplication.update -= Tick;
            if (_mesh != null) Object.DestroyImmediate(_mesh);
            return;
        }
        if (change != PlayModeStateChange.EnteredPlayMode) return;
        _start = EditorApplication.timeSinceStartup;
        _sampled = false;
        for (int i = 0; i < Minimum.Length; i++) { Minimum[i] = float.PositiveInfinity; Samples[i] = "sin muestras"; }
        _mesh = new Mesh();
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            for (int i = 0; i < Names.Length; i++)
                if (root.name == Names[i]) Actors[i] = root.GetComponentInChildren<Animator>();
        EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        try
        {
            double elapsed = EditorApplication.timeSinceStartup - _start;
            if (elapsed < .4) return;
            if (!_sampled && elapsed > 1.25)
            {
                _sampled = true;
                var rival = Actors[1].transform.root.GetComponent("ArcadeRagdoll");
                rival.GetType().GetMethod("TryReactAndDrop").Invoke(rival, new object[] { Vector3.back, 1f });
            }
            for (int i = 0; i < Actors.Length; i++) Measure(Actors[i], i * 3);
            if (elapsed > 4.5) Finish(string.Join(" | ", Samples));
        }
        catch (System.Exception ex) { Finish("FAIL: " + ex); }
    }

    private static void Measure(Animator actor, int offset)
    {
        var skin = actor.GetComponentInChildren<SkinnedMeshRenderer>();
        var controller = actor.GetComponentInParent<CharacterController>();
        int index = offset + (!actor.enabled ? 2 : actor.GetCurrentAnimatorStateInfo(0).IsName("HitReact") ? 1 : 0);
        if (!Physics.Raycast(controller.transform.position + Vector3.up * .3f, Vector3.down, out var floor, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;
        if (floor.collider.transform.IsChildOf(controller.transform))
        {
            float nearest = float.PositiveInfinity;
            foreach (var hit in Physics.RaycastAll(controller.transform.position + Vector3.up * .3f, Vector3.down, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(controller.transform) && hit.distance < nearest) { nearest = hit.distance; floor = hit; }
            if (float.IsPositiveInfinity(nearest)) return;
        }
        if (floor.normal.y < .95f) return;
        skin.BakeMesh(_mesh);
        _mesh.GetVertices(Vertices);
        float minY = float.PositiveInfinity;
        foreach (var point in Vertices) minY = Mathf.Min(minY, skin.transform.TransformPoint(point).y);
        float clearance = minY - floor.point.y;
        if (clearance >= Minimum[index]) return;
        Minimum[index] = clearance;
        var clips = actor.enabled ? actor.GetCurrentAnimatorClipInfo(0) : System.Array.Empty<AnimatorClipInfo>();
        string clip = clips.Length > 0 ? clips[0].clip.name : "—";
        Samples[index] = $"{controller.name} {(index % 3 == 2 ? "ragdoll" : clip)} root={controller.transform.position.y:F3}, base={controller.bounds.min.y:F3}, malla={minY:F3}, suelo={floor.point.y:F3} ({floor.collider.name}), margen={clearance:F3} m";
    }

    private static void Finish(string result)
    {
        EditorApplication.update -= Tick;
        SessionState.SetString(Key, result);
        EditorApplication.isPlaying = false;
    }
}
