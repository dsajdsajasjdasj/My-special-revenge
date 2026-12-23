using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class CampusHudProbe
{
    private const string Key = "SinRastro.CampusHudProbe";
    private const string Screenshot = "Assets/CampusHudVerification.png";
    private static int _ticks;
    private static string _summary;
    private static string _error;

    static CampusHudProbe()
    {
        if (SessionState.GetString(Key, "") == "starting") EditorApplication.playModeStateChanged += OnMode;
    }

    [MenuItem("Tools/Sin Rastro/Verify Campus HUD")]
    private static void Start()
    {
        if (SceneManager.GetActiveScene().name != "SchoolScene" || EditorApplication.isPlayingOrWillChangePlaymode) return;
        SessionState.SetString(Key, "starting");
        EditorApplication.playModeStateChanged -= OnMode;
        EditorApplication.playModeStateChanged += OnMode;
        EditorApplication.isPlaying = true;
    }

    private static void OnMode(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.EnteredPlayMode)
        {
            _ticks = 0;
            _summary = _error = null;
            Application.logMessageReceived += Log;
            EditorApplication.update += Tick;
        }
        else if (change == PlayModeStateChange.ExitingPlayMode)
        {
            EditorApplication.playModeStateChanged -= OnMode;
            Application.logMessageReceived -= Log;
            EditorApplication.update -= Tick;
        }
    }

    private static void Tick()
    {
        if (++_ticks < 8) return;
        try
        {
            if (_error != null) throw new System.InvalidOperationException(_error);
            if (_ticks == 8)
            {
                GameObject hud = null;
                foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects()) if (root.GetComponent("CampusHud") != null) hud = root;
                if (hud == null) throw new System.InvalidOperationException("No se encontró CampusHud.");
                Canvas.ForceUpdateCanvases();
                var card = hud.transform.Find("Scene Objectives");
                var goal = card.Find("Thermal objective").GetComponent<TMPro.TMP_Text>();
                var shortcuts = hud.transform.Find("Arcade Shortcuts");
                var map = hud.transform.Find("Mapa").GetComponent<UnityEngine.UI.Image>();
                if (!goal.text.Contains("0/5") || shortcuts.childCount != 4 || map.sprite == null || !Mathf.Approximately(map.rectTransform.rect.width, map.rectTransform.rect.height))
                    throw new System.InvalidOperationException("Contenido o forma del HUD incorrectos.");
                var corners = new Vector3[4];
                foreach (var target in new[] { (RectTransform)card, (RectTransform)shortcuts, map.rectTransform })
                {
                    target.GetWorldCorners(corners);
                    if (corners[0].x < 0 || corners[0].y < 0 || corners[2].x > Screen.width + 1 || corners[2].y > Screen.height + 1)
                        throw new System.InvalidOperationException(target.name + " fuera de pantalla.");
                }
                _summary = $"PASS: objetivo 0/5, cuatro accesos, mapa circular y tres bloques dentro de {Screen.width}x{Screen.height}.";
                ScreenCapture.CaptureScreenshot(Screenshot);
                return;
            }
            if (_ticks > 28) Finish(_summary);
        }
        catch (System.Exception ex) { Finish("FAIL: " + ex.Message); }
    }

    private static void Log(string message, string trace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception) _error = message;
    }

    private static void Finish(string message)
    {
        EditorApplication.update -= Tick;
        SessionState.SetString(Key, message);
        EditorApplication.isPlaying = false;
    }
}
