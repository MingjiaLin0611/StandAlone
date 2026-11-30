using Nightfall;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class HideoutPreviewWindow : EditorWindow
{
    static readonly string[] Tiers = { "空位", "1 级", "2 级", "3 级" };
    Vector2 scroll;

    [MenuItem("StandAlone/藏身处设施预览")]
    static void Open()
    {
        GetWindow<HideoutPreviewWindow>("藏身处设施预览").minSize = new Vector2(340, 280);
    }

    void OnInspectorUpdate() => Repaint();

    void OnGUI()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorGUILayout.HelpBox("进入运行模式后可在大厅内切换设施外观。退出运行模式会恢复初始布置。", MessageType.Info);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                if (GUILayout.Button("启动藏身处预览") && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    EditorSceneManager.OpenScene(SceneCatalog.Hideout.AssetPath);
                    EditorApplication.isPlaying = true;
                }
            return;
        }
        if (SceneManager.GetActiveScene().name != SceneCatalog.Hideout.Id)
        {
            EditorGUILayout.HelpBox("请从主菜单进入藏身处。", MessageType.Info);
            return;
        }

        var root = GameObject.Find("/Facilities");
        if (!root) return;
        var facilities = root.GetComponentsInChildren<HideoutFacilityView>();
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.Label("全部设施", GUILayout.Width(82));
            int tier = GUILayout.Toolbar(-1, Tiers);
            if (tier >= 0)
                foreach (var facility in facilities) facility.SetLevel(tier);
        }
        if (GUILayout.Button("恢复开局布置和临时照明"))
            foreach (var facility in facilities) facility.RestoreStartingAppearance();

        scroll = EditorGUILayout.BeginScrollView(scroll);
        foreach (var facility in facilities)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(facility.DisplayName, GUILayout.Width(82));
                int tier = GUILayout.Toolbar(facility.VisibleLevel, Tiers);
                if (tier != facility.VisibleLevel) facility.SetLevel(tier);
            }
        }
        EditorGUILayout.EndScrollView();
    }
}
