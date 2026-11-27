using System;
using System.Collections.Generic;
using System.Linq;
using Nightfall;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

public sealed class CharacterSetupWindow : EditorWindow
{
    [SerializeField] GameObject source;
    readonly Dictionary<HumanBodyBones,string> overrides = new();
    string[] bonePaths = Array.Empty<string>();
    string error;
    Vector2 scroll;
    bool showMapping, playing = true;
    GameObject prepared;
    GameObject instance, rifle;
    Animator animator;
    CharacterGrip.Hand leftHand, rightHand;
    int viewMode;
    Vector3 leftGrip, rightGrip;
    CharacterMeshView appearance;
    PreviewRenderUtility preview;
    PlayableGraph graph;
    AnimationClip[] clips;
    AnimationClipPlayable playable;
    int selectedClip;
    double start;
    float phase, yaw = 15, distance = 3.2f;

    [MenuItem("StandAlone/设为玩家角色")]
    static void Open()
    {
        var window = GetWindow<CharacterSetupWindow>("玩家角色");
        window.minSize = new Vector2(390,480);
        window.SetSource(Selection.activeObject as GameObject);
        if (window.source) window.PreparePreview();
        window.Show();
    }

    void SetSource(GameObject value)
    {
        Release();
        source = value;
        error = null;
        overrides.Clear();
        bonePaths = source ? source.GetComponentsInChildren<Transform>(true).Where(t => t != source.transform)
            .Select(t => AnimationUtility.CalculateTransformPath(t,source.transform)).OrderBy(p=>p).Prepend("自动映射").ToArray() : Array.Empty<string>();
        if (source)
            for (int i=0; i<(int)HumanBodyBones.LastBone; i++)
            {
                var path = EditorPrefs.GetString(MappingKey(i),"");
                if (!string.IsNullOrEmpty(path) && Array.IndexOf(bonePaths,path)>0) overrides[(HumanBodyBones)i]=path;
            }
    }

    string MappingKey(int index) => "Nightfall.Rig." + Application.dataPath + "." +
        AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source)) + "." + index;

    void OnEnable() { if (source) SetSource(source); }
    void OnDisable() => Release();

    void Release()
    {
        if (graph.IsValid()) graph.Destroy();
        preview?.Cleanup();
        preview=null;
        prepared=null;
        appearance = null;
        instance=null;
        rifle=null;
        animator=null;
    }

    void PreparePreview()
    {
        Release();
        try
        {
            prepared=CharacterSetup.Prepare(source,overrides);
            preview=new PreviewRenderUtility();
            instance=preview.InstantiatePrefabInScene(prepared);
            animator=CharacterSetup.HumanAnimator(instance);
            leftHand = new CharacterGrip.Hand(animator, false);
            rightHand = new CharacterGrip.Hand(animator, true);
            appearance = new CharacterMeshView(instance);
            var active=Resources.Load<CharacterProfile>("ActiveCharacter");
            var settings=active && active.prefab==prepared ? active : CharacterSetup.SavedSettings(prepared);
            leftGrip=settings?settings.leftGripEuler:Vector3.zero;
            rightGrip=settings?settings.rightGripEuler:Vector3.zero;
            var controller=animator.runtimeAnimatorController;
            clips=controller.animationClips.Distinct().OrderBy(c=>c.name).ToArray();
            if (clips.Length==0) throw new InvalidOperationException("控制器缺少可预览动作。");
            animator.runtimeAnimatorController=null;
            graph=PlayableGraph.Create("角色动作预览");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            AnimationPlayableOutput.Create(graph,"角色",animator);
            preview.camera.nearClipPlane=.02f;
            preview.camera.farClipPlane=20;
            preview.camera.fieldOfView=36;
            preview.lights[0].intensity=1.3f;
            preview.lights[0].transform.rotation=Quaternion.Euler(35,35,0);
            preview.lights[1].intensity=1;
            preview.lights[1].transform.rotation=Quaternion.Euler(20,200,0);
            selectedClip=Mathf.Max(0,Array.FindIndex(clips,c=>c.name=="Standing"));
            viewMode=0;
            SetClip();
            error=null;
        }
        catch (Exception ex) { Release(); error=ex.Message; }
    }

    void SetClip()
    {
        if (playable.IsValid()) graph.DestroyPlayable(playable);
        playable=AnimationClipPlayable.Create(graph,clips[selectedClip]);
        graph.GetOutput(0).SetSourcePlayable(playable);
        graph.Play();
        start=EditorApplication.timeSinceStartup;
        phase=0;
    }

    void OnGUI()
    {
        var selection=(GameObject)EditorGUILayout.ObjectField("角色模型",source,typeof(GameObject),false);
        if (selection!=source) SetSource(selection);
        if (!source) { EditorGUILayout.HelpBox("请选择 Project 中带蒙皮的模型或角色预制体。",MessageType.Info);return; }
        if (!CharacterSetup.HumanAnimator(source))
        {
            showMapping=EditorGUILayout.Foldout(showMapping,"手动骨骼映射",true);
            if (showMapping)
            {
                scroll=EditorGUILayout.BeginScrollView(scroll,GUILayout.Height(Mathf.Min(240,position.height*.35f)));
                for (int i=0;i<(int)HumanBodyBones.LastBone;i++)
                {
                    var bone=(HumanBodyBones)i;
                    int old=overrides.TryGetValue(bone,out var p)?Array.IndexOf(bonePaths,p):0;
                    int next=EditorGUILayout.Popup(bone.ToString(),old,bonePaths);
                    if (next==old) continue;
                    if(next>0) overrides[bone]=bonePaths[next]; else overrides.Remove(bone);
                    Release();
                }
                EditorGUILayout.EndScrollView();
            }
        }
        if (GUILayout.Button("检查骨骼并预览")) PreparePreview();
        if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error,MessageType.Error);
        if (preview==null) return;
        int nextView=GUILayout.Toolbar(viewMode,new[]{"全身","第一人称","瞄准"});
        if(nextView!=viewMode)
        {
            viewMode=nextView;
            if(viewMode!=0 && !rifle)
            {
                rifle=RifleArt.Create();
                preview.AddSingleGO(rifle);
            }
            if(rifle) rifle.SetActive(viewMode!=0);
            if (rifle && viewMode == 0)
            {
                leftHand.Fit(rifle.transform.Find("Left wrist"), leftGrip, 0);
                rightHand.Fit(rifle.transform.Find("Right wrist"), rightGrip, 0);
            }
            appearance.SetFirstPerson(viewMode != 0);
            instance.transform.position=viewMode==0?Vector3.zero:Vector3.back*.08f;
        }
        if(viewMode!=0)
        {
            leftGrip=EditorGUILayout.Vector3Field("左手握持角度",leftGrip);
            rightGrip=EditorGUILayout.Vector3Field("右手握持角度",rightGrip);
        }
        int index=EditorGUILayout.Popup("预览动作",selectedClip,clips.Select(c=>c.name).ToArray());
        if(index!=selectedClip){selectedClip=index;SetClip();}
        float duration=Mathf.Max(.001f,clips[selectedClip].length);
        if(playing) phase=Mathf.Repeat((float)(EditorApplication.timeSinceStartup-start)/duration,1);
        using(new EditorGUILayout.HorizontalScope())
        {
            if(GUILayout.Button(playing?"暂停":"播放",GUILayout.Width(54)))
            {
                playing=!playing;
                start=EditorApplication.timeSinceStartup-phase*duration;
            }
            float target=GUILayout.HorizontalSlider(phase,0,1);
            if(Mathf.Abs(target-phase)>.001f){phase=target;playing=false;}
        }
        var rect=GUILayoutUtility.GetRect(100,100,GUILayout.ExpandWidth(true),GUILayout.ExpandHeight(true));
        var ev=Event.current;
        if(rect.Contains(ev.mousePosition))
        {
            if(ev.type==EventType.MouseDrag){yaw+=ev.delta.x;ev.Use();}
            if(ev.type==EventType.ScrollWheel){distance=Mathf.Clamp(distance+ev.delta.y*.12f,.6f,5);ev.Use();}
        }
        if(ev.type==EventType.Repaint)
        {
            playable.SetTime(phase*duration);
            graph.Evaluate(0);
            if(viewMode==0)
            {
                Vector3 focus=Vector3.up*.9f;
                preview.camera.fieldOfView=36;
                preview.camera.transform.position=focus+Quaternion.Euler(-5,yaw,0)*Vector3.forward*distance;
                preview.camera.transform.LookAt(focus);
            }
            else
            {
                var eye=Vector3.up*1.52f;
                preview.camera.fieldOfView=viewMode==2?48:70;
                preview.camera.transform.SetPositionAndRotation(eye,Quaternion.identity);
                rifle.transform.position=eye+(viewMode==2?new Vector3(0,-.158f,.37f):new Vector3(.22f,-.24f,.35f));
                rightHand.Fit(rifle.transform.Find("Right wrist"), rightGrip, 1);
                leftHand.Fit(rifle.transform.Find("Left wrist"), leftGrip, clips[selectedClip].name == "Rummage" ? 0 : 1);
            }
            preview.BeginPreview(rect,GUIStyle.none);
            preview.Render();
            GUI.DrawTexture(rect,preview.EndPreview(),ScaleMode.StretchToFill,false);
        }
        if (GUILayout.Button("使用此角色"))
        {
            try
            {
                var profile=CharacterSetup.Activate(prepared);
                profile.leftGripEuler=leftGrip;
                profile.rightGripEuler=rightGrip;
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssets();
                for(int i=0;i<(int)HumanBodyBones.LastBone;i++)
                {
                    if(overrides.TryGetValue((HumanBodyBones)i,out string path)) EditorPrefs.SetString(MappingKey(i),path);
                    else EditorPrefs.DeleteKey(MappingKey(i));
                }
                Close();
            }
            catch(Exception ex){error=ex.Message;}
        }
        if(playing) Repaint();
    }
}
