using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Nightfall
{
    public sealed class SceneFlow : MonoBehaviour
    {
        public static SceneFlow Instance { get; private set; }
        public bool IsLoading => state.IsLoading;
        readonly InventoryPersistence persistence = new(message => Debug.LogError(message));
        static bool InRaid => SceneManager.GetActiveScene().name == SceneCatalog.TestMap.Id;
        internal static void InventoryChanged() => Instance?.persistence.Changed(InRaid);
        void LateUpdate() { if (!IsLoading) persistence.Update(InRaid); }
        bool SaveBeforeQuit() => persistence.Quit(InRaid);
        void OnApplicationQuit() => SaveBeforeQuit();
        void OnGUI()
        {
            if (persistence.Notice != null)
                GUI.Box(new Rect(12, 12, Mathf.Min(460, Screen.width - 24), 36), persistence.Notice);
        }

        readonly NavigationState state = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (System.Environment.GetEnvironmentVariable("NIGHTFALL_MUTE_AUDIO") == "1")
            {
                AudioListener.volume = 0f;
                Debug.Log("Nightfall test audio muted");
            }
            if (!Instance) new GameObject("SceneFlow").AddComponent<SceneFlow>();
        }

        void Awake()
        {
            if (Instance && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            persistence.Start(SaveDirectory());
            Application.wantsToQuit += SaveBeforeQuit;
            Application.runInBackground = true;
        }

        static string SaveDirectory()
        {
            string directory = Environment.GetEnvironmentVariable("NIGHTFALL_SAVE_DIR");
            if (!string.IsNullOrEmpty(directory)) return directory;
            if (Application.isBatchMode || Environment.GetEnvironmentVariable("NIGHTFALL_PLAYER_RESULTS") != null)
                return Path.Combine(Path.GetTempPath(), "NightfallTests", Guid.NewGuid().ToString("N"));
            return Application.isEditor ? Path.Combine(Application.persistentDataPath, "Editor")
                : Application.persistentDataPath;
        }

        public void Load(string scene) => Load(scene, false);

        public void Extract() => Load(SceneCatalog.MainMenu.Id, true);

        void Load(string scene, bool extracted)
        {
            var destination = SceneCatalog.Find(scene);
            if (destination == null || !Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError("Scene unavailable: " + scene);
                return;
            }
            if (IsLoading || !persistence.Transition(InRaid && !extracted)) return;
            if (state.TryBegin(scene)) StartCoroutine(LoadRoutine(destination));
        }

        IEnumerator LoadRoutine(SceneCatalog destination)
        {
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            var canvas = Ui.Canvas("Loading", 100);
            canvas.transform.SetParent(transform, false);
            Ui.Panel(canvas.transform, Vector2.zero, Vector2.one, Ui.Ink);
            Ui.Label(canvas.transform, "正在载入", new Vector2(.08f, .29f), new Vector2(.6f, .36f), 21, Ui.Muted);
            Ui.Label(canvas.transform, destination.DisplayName, new Vector2(.078f, .145f), new Vector2(.65f, .295f), 58);
            var track = Ui.Panel(canvas.transform, new Vector2(.08f, .105f), new Vector2(.92f, .11f), Ui.Line);
            var bar = Ui.Panel(track.transform, Vector2.zero, Vector2.one, Ui.Accent);
            var percent = Ui.Label(canvas.transform, "0%", new Vector2(.72f, .16f), new Vector2(.92f, .24f),
                26, Ui.Paper, TextAnchor.MiddleRight);
            yield return null;

            const float minDisplaySeconds = .5f;
            var operation = SceneManager.LoadSceneAsync(destination.Id);
            operation.allowSceneActivation = false;
            float elapsed = 0;
            while (operation.progress < .9f || elapsed < minDisplaySeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Min(operation.progress / .9f, elapsed / minDisplaySeconds);
                bar.rectTransform.anchorMax = new Vector2(progress, 1);
                percent.text = Mathf.RoundToInt(progress * 100) + "%";
                yield return null;
            }

            operation.allowSceneActivation = true;
            while (!operation.isDone) yield return null;
            Destroy(canvas.gameObject);
            state.Complete();
        }

        void OnDestroy()
        {
            Application.wantsToQuit -= SaveBeforeQuit;
            if (Instance == this) Instance = null;
        }
    }
}
