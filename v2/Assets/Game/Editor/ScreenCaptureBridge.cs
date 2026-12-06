using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Editor
{
    // Dev tool: lets an external process (e.g. an AI assistant) look at the UI without driving the editor.
    // Drop a trigger file in CaptureDir; the editor refreshes assets (recompiling if needed), rebuilds the UI scenes
    // when their version is stale, renders every UI scene (and each gameplay popup) to 1080x1920 PNGs, writes
    // "capture.done" and reopens the scene that was open. In Play mode it saves a screenshot of the Game view instead.
    // Trigger content (optional): one shot name per line to limit the capture, e.g. "Home" or "Gameplay/WinOverlay".
    [InitializeOnLoad]
    public static class ScreenCaptureBridge
    {
        private const string CaptureDir = "D:/ClaudeScratch/snake/screens";
        private const string TriggerFile = "D:/ClaudeScratch/snake/capture.trigger";
        private const string DoneFile = "D:/ClaudeScratch/snake/capture.done";
        private const string RefreshedKey = "SnakeApple.Capture.Refreshed";
        private const string ReplayKey = "SnakeApple.Capture.Replay";
        private const int Width = 1080;
        private const int Height = 1920;

        private static readonly string[] Scenes = { "Boot", "Home", "LevelSelect", "Settings", "Cosmetics", "Gameplay" };
        private static readonly string[] GameplayOverlays =
            { "PauseOverlay", "PauseSettingsOverlay", "ConfirmHomeOverlay", "WinOverlay", "LoseOverlay" };

        private static double nextPoll;

        static ScreenCaptureBridge()
        {
            EditorApplication.update += Poll;
        }

        [MenuItem("Snake Apple V2/Capture UI Screens")]
        public static void CaptureFromMenu()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(TriggerFile));
            File.WriteAllText(TriggerFile, string.Empty);
        }

        private static double pendingPlayShot;
        private static string pendingShotPath;
        private static double pendingShotDeadline;

        // Play mode only: activates a (possibly inactive) scene object by name, e.g. a popup overlay.
        private static void ShowInPlayMode(string objectName)
        {
            foreach (var transform in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (transform.name != objectName || !transform.gameObject.scene.IsValid()) continue;
                transform.gameObject.SetActive(true);
                return;
            }
        }

        private static void HideInPlayMode(string objectName)
        {
            foreach (var transform in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (transform.name == objectName && transform.gameObject.scene.IsValid()) transform.gameObject.SetActive(false);
            }
        }

        // Play mode only: presses a Button by object name (active ones only), as if tapped.
        private static void ClickInPlayMode(string objectName)
        {
            foreach (var button in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                if (button.name != objectName || !button.isActiveAndEnabled) continue;
                button.onClick.Invoke();
                return;
            }
        }

        private static void Poll()
        {
            if (pendingPlayShot > 0 && EditorApplication.isPlaying && EditorApplication.timeSinceStartup >= pendingPlayShot)
            {
                pendingPlayShot = 0;
                Directory.CreateDirectory(CaptureDir);
                var shot = $"{CaptureDir}/play_{DateTime.Now:HHmmss}.png";
                ScreenCapture.CaptureScreenshot(shot);
                File.WriteAllText(DoneFile, $"play-mode screenshot: {shot}\n");
                pendingShotPath = shot;
                pendingShotDeadline = EditorApplication.timeSinceStartup + 10;
            }

            // The shot is only written when the Game view renders, which the editor skips while it is unfocused:
            // keep repainting until the file shows up.
            if (pendingShotPath != null)
            {
                if (File.Exists(pendingShotPath) || EditorApplication.timeSinceStartup > pendingShotDeadline ||
                    !EditorApplication.isPlaying)
                {
                    pendingShotPath = null;
                }
                else
                {
                    EditorApplication.QueuePlayerLoopUpdate();
                    UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
                }
            }

            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1.0;
            if (!File.Exists(TriggerFile)) return;

            if (EditorApplication.isPlaying)
            {
                // Optional lines: "show:<ObjectName>" activates that object first (e.g. "show:WinOverlay");
                // "wait:<seconds>" delays the shot so animations can play.
                var lines = File.ReadAllLines(TriggerFile).Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
                File.Delete(TriggerFile);
                var wait = 0.0;
                // "stop" leaves Play mode; "restart" leaves it, refreshes assets (recompiles / rebuilds the UI scenes
                // when stale) and enters Play mode again. Both write the done file right away.
                if (lines.Contains("stop") || lines.Contains("restart"))
                {
                    SessionState.SetBool(ReplayKey, lines.Contains("restart"));
                    File.WriteAllText(DoneFile, lines.Contains("restart") ? "restarting play mode\n" : "stopped play mode\n");
                    EditorApplication.isPlaying = false;
                    return;
                }

                foreach (var line in lines)
                {
                    if (line.StartsWith("show:")) ShowInPlayMode(line.Substring(5).Trim());
                    else if (line.StartsWith("hide:")) HideInPlayMode(line.Substring(5).Trim());
                    else if (line.StartsWith("click:")) ClickInPlayMode(line.Substring(6).Trim());
                    else if (line.StartsWith("skin:"))
                    {
                        // Dev: own + wear a snake skin without spending coins (applies on the next level load).
                        var id = line.Substring(5).Trim();
                        SnakeApple.Infrastructure.Save.LocalProfileStore.UnlockSkin(id);
                        SnakeApple.Infrastructure.Save.LocalProfileStore.SelectedSkinId = id;
                    }
                    else if (line.StartsWith("wait:"))
                        double.TryParse(line.Substring(5), System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out wait);
                }

                pendingPlayShot = EditorApplication.timeSinceStartup + Math.Max(0.05, wait);
                return;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            // Pending "restart": once back in edit mode, pick up changes, rebuild stale UI scenes, then press Play.
            if (SessionState.GetBool(ReplayKey, false))
            {
                if (!SessionState.GetBool(RefreshedKey, false))
                {
                    SessionState.SetBool(RefreshedKey, true);
                    AssetDatabase.Refresh();
                    return;
                }

                if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                SessionState.SetBool(ReplayKey, false);
                SessionState.SetBool(RefreshedKey, false);
                if (UiSceneNeedsRebuild()) UiSceneGenerator.RebuildFromMenu();
                EnterPlayMode();
                return;
            }

            // First pass: pick up file changes made outside the editor (it does not refresh while unfocused).
            if (!SessionState.GetBool(RefreshedKey, false))
            {
                SessionState.SetBool(RefreshedKey, true);
                AssetDatabase.Refresh();
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

            var filter = File.ReadAllLines(TriggerFile).Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
            File.Delete(TriggerFile);
            SessionState.SetBool(RefreshedKey, false);

            // "play": rebuild stale UI scenes, then enter Play mode (no capture).
            if (filter.Contains("play"))
            {
                if (UiSceneNeedsRebuild()) UiSceneGenerator.RebuildFromMenu();
                File.WriteAllText(DoneFile, "entering play mode\n");
                EnterPlayMode();
                return;
            }

            var log = new StringBuilder();
            try
            {
                RunCapture(filter, log);
            }
            catch (Exception exception)
            {
                log.AppendLine("ERROR " + exception);
            }

            File.WriteAllText(DoneFile, log.ToString());
        }

        // Plays from the Boot scene, like a real launch. Skipped if the open scene has unsaved changes.
        private static void EnterPlayMode()
        {
            if (EditorSceneManager.GetActiveScene().isDirty) return;
            EditorSceneManager.OpenScene("Assets/Game/Scenes/Boot.unity", OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        private static void RunCapture(List<string> filter, StringBuilder log)
        {
            if (UiSceneNeedsRebuild())
            {
                log.AppendLine("UI version stale: rebuilding scenes");
                UiSceneGenerator.RebuildFromMenu();
            }

            var active = EditorSceneManager.GetActiveScene();
            if (active.isDirty)
            {
                log.AppendLine("SKIPPED: the open scene has unsaved changes (" + active.path + ")");
                return;
            }

            var reopen = active.path;
            Directory.CreateDirectory(CaptureDir);
            foreach (var scene in Scenes)
            {
                var wantScene = filter.Count == 0 || filter.Any(f => f == scene || f.StartsWith(scene + "/"));
                if (!wantScene) continue;
                EditorSceneManager.OpenScene($"Assets/Game/Scenes/{scene}.unity", OpenSceneMode.Single);
                if (filter.Count == 0 || filter.Contains(scene))
                {
                    Shoot($"{CaptureDir}/{scene}.png", null, log);
                }

                if (scene != "Gameplay") continue;
                foreach (var overlay in GameplayOverlays)
                {
                    var name = $"{scene}/{overlay}";
                    if (filter.Count > 0 && !filter.Contains(name) && !filter.Contains(scene)) continue;
                    Shoot($"{CaptureDir}/{scene}_{overlay}.png", overlay, log);
                }
            }

            if (!string.IsNullOrEmpty(reopen)) EditorSceneManager.OpenScene(reopen, OpenSceneMode.Single);
        }

        private static bool UiSceneNeedsRebuild()
        {
            var field = typeof(UiSceneGenerator).GetField("GeneratedVersion", BindingFlags.NonPublic | BindingFlags.Static);
            var expected = field?.GetValue(null) as string;
            var versionFile = Path.Combine(UnityEngine.Application.dataPath, "Game/UI_GENERATED_VERSION.txt");
            return expected != null && (!File.Exists(versionFile) || File.ReadAllText(versionFile).Trim() != expected);
        }

        // Renders all root canvases of the open scene through a temporary camera into a 1080x1920 texture.
        private static void Shoot(string path, string overlayToShow, StringBuilder log)
        {
            var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(c => c.isRootCanvas).ToList();
            GameObject overlay = null;
            if (overlayToShow != null)
            {
                overlay = FindInScene(overlayToShow);
                if (overlay == null)
                {
                    log.AppendLine($"missing overlay {overlayToShow}");
                    return;
                }
                overlay.SetActive(true);
                overlay.transform.SetAsLastSibling();
            }

            var cameraObject = new GameObject("CaptureCamera") { hideFlags = HideFlags.HideAndDontSave };
            var camera = cameraObject.AddComponent<Camera>();
            var texture = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = texture;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.orthographic = true;

            var saved = new List<(Canvas canvas, RenderMode mode, Camera cam, float plane)>();
            foreach (var canvas in canvases)
            {
                saved.Add((canvas, canvas.renderMode, canvas.worldCamera, canvas.planeDistance));
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 10f;
                var scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler != null)
                {
                    typeof(CanvasScaler).GetMethod("Handle", BindingFlags.Instance | BindingFlags.NonPublic)
                        ?.Invoke(scaler, null);
                }
            }

            Canvas.ForceUpdateCanvases();
            camera.Render();
            Canvas.ForceUpdateCanvases();
            camera.Render();

            var previous = RenderTexture.active;
            RenderTexture.active = texture;
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(path, image.EncodeToPNG());
            log.AppendLine("saved " + path);

            foreach (var (canvas, mode, cam, plane) in saved)
            {
                canvas.renderMode = mode;
                canvas.worldCamera = cam;
                canvas.planeDistance = plane;
            }

            if (overlay != null) overlay.SetActive(false);
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(texture);
            UnityEngine.Object.DestroyImmediate(cameraObject);
        }

        private static GameObject FindInScene(string name)
        {
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == name) return t.gameObject;
                }
            }
            return null;
        }
    }
}
