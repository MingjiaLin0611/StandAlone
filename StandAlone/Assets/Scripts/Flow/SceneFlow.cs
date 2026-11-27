using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Nightfall
{
    public sealed class SceneFlow : MonoBehaviour
    {
        public static SceneFlow Instance { get; private set; }
        public bool IsLoading => state.IsLoading;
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
            Application.runInBackground = true;
        }

        public void Load(string scene)
        {
            var destination = SceneCatalog.Find(scene);
            if (destination == null || !Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError("Scene unavailable: " + scene);
                return;
            }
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
            if (Instance == this) Instance = null;
        }
    }
}
