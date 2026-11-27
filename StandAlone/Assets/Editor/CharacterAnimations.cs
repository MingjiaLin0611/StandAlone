using System;
using System.Collections.Generic;
using System.Linq;
using Nightfall;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Playables;

public static class CharacterAnimations
{
    public const string Folder = "Assets/Generated/CharacterAnimations";
    internal const string ControllerPath = Folder + "/Character.controller";

    enum Gait { Standing, Walk, Run, Quiet, Crouched, CrouchWalk, CrouchQuiet, Search }
    static readonly (string name, Vector2 axis)[] DirectionsXZ = {
        ("Forward", Vector2.up), ("Back", Vector2.down), ("Left", Vector2.left), ("Right", Vector2.right)
    };

    [MenuItem("StandAlone/Animation/Rebake run cycle")]
    public static void RebuildRunClips()
    {
        if (!AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath))
            EnsureController();
        else
        {
            using var rig = new MotionRig();
            foreach (var direction in DirectionsXZ)
                Clip(rig, Gait.Run, direction.axis, "Run" + direction.name);
            AssetDatabase.SaveAssets();
        }
        Debug.Log("[CharacterAnimations] Four directional run clips baked.");
    }

    [MenuItem("StandAlone/Animation/Bake armed locomotion")]
    public static void BakeArmedLocomotion()
    {
        const string path = "Assets/Resources/ArmedLocomotion.overrideController";
        var baseController = EnsureController();
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
        if (!controller)
        {
            controller = new AnimatorOverrideController(baseController);
            AssetDatabase.CreateAsset(controller, path);
        }
        using var rig = new MotionRig();
        foreach (var gait in new[]{Gait.Walk, Gait.Quiet, Gait.CrouchWalk, Gait.CrouchQuiet, Gait.Run})
            foreach (var dir in DirectionsXZ)
            {
                string original = gait + dir.name;
                controller[original] = Clip(rig, gait, dir.axis, "Armed" + original, true);
            }
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
    }

    public static RuntimeAnimatorController EnsureController()
    {
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (existing) return existing;
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Generated", "CharacterAnimations");
        using var rig = new MotionRig();
        var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        try
        {
            foreach (string name in new[] { "Speed", "MoveX", "MoveZ" })
                controller.AddParameter(name, AnimatorControllerParameterType.Float);
            foreach (string name in new[] { "Crouched", "Quiet", "Searching" })
                controller.AddParameter(name, AnimatorControllerParameterType.Bool);
            var machine = controller.layers[0].stateMachine;
            var standing = Clip(rig, Gait.Standing, Vector2.zero, "Standing");
            var crouched = Clip(rig, Gait.Crouched, Vector2.zero, "Crouched");
            for (int mode = 0; mode < 4; mode++)
            {
                bool low = (mode & 2) != 0;
                bool quiet = (mode & 1) != 0;
                Gait gait = low ? (quiet ? Gait.CrouchQuiet : Gait.CrouchWalk) : (quiet ? Gait.Quiet : Gait.Walk);
                var speed = Tree(controller, gait + " Speed", BlendTreeType.Simple1D, "Speed");
                speed.useAutomaticThresholds = false;
                speed.AddChild(low ? crouched : standing, 0);
                speed.AddChild(Directions(controller, rig, gait), MovementSpeed.Resolve(false, quiet, low));
                if (!low && !quiet)
                    speed.AddChild(Directions(controller, rig, Gait.Run), MovementSpeed.Resolve(true, false));
                var state = machine.AddState(gait.ToString(), new Vector3(330, 60 + 70 * mode));
                state.motion = speed;
                if (mode == 0) machine.defaultState = state;
                var transition = machine.AddAnyStateTransition(state);
                transition.canTransitionToSelf = false;
                Configure(transition, "Crouched", low, .18f);
                transition.AddCondition(quiet ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, "Quiet");
            }

            controller.AddLayer("Search");
            var layers = controller.layers;
            layers[0].iKPass = true;
            var layer = layers[1];
            layer.defaultWeight = 1;
            var mask = new AvatarMask { name = "Searching arms and torso" };
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            foreach (var part in new[] { AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.RightArm,
                AvatarMaskBodyPart.Body, AvatarMaskBodyPart.Head })
                mask.SetHumanoidBodyPartActive(part, true);
            AssetDatabase.AddObjectToAsset(mask, controller);
            layer.avatarMask = mask;
            var rest = layer.stateMachine.AddState("At rest");
            var search = layer.stateMachine.AddState("Rummage");
            layer.stateMachine.defaultState = rest;
            search.motion = Clip(rig, Gait.Search, Vector2.zero, "Rummage");
            Configure(rest.AddTransition(search), "Searching", true, .24f);
            Configure(search.AddTransition(rest), "Searching", false, .22f);
            controller.layers = layers;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }
        catch
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            throw;
        }
    }

    static void Configure(AnimatorStateTransition transition, string parameter, bool enabled, float duration)
    {
        transition.hasExitTime = false;
        transition.hasFixedDuration = true;
        transition.duration = duration;
        transition.interruptionSource = TransitionInterruptionSource.SourceThenDestination;
        transition.AddCondition(enabled ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, parameter);
    }

    static BlendTree Tree(AnimatorController controller, string name, BlendTreeType type, string parameter)
    {
        var tree = new BlendTree { name = name, blendType = type, blendParameter = parameter };
        AssetDatabase.AddObjectToAsset(tree, controller);
        return tree;
    }

    static Motion Directions(AnimatorController controller, MotionRig rig, Gait gait)
    {
        var tree = Tree(controller, gait + " Direction", BlendTreeType.SimpleDirectional2D, "MoveX");
        tree.blendParameterY = "MoveZ";
        foreach (var direction in DirectionsXZ)
            tree.AddChild(Clip(rig, gait, direction.axis, gait + direction.name), direction.axis);
        return tree;
    }

    // Each loop is posed on a metre-scale reference skeleton then baked into Mecanim's
    // muscle space. No source bone paths or reference skeleton ship with the clips.
    static AnimationClip Clip(MotionRig rig, Gait gait, Vector2 direction, string name, bool armed = false)
    {
        int frames = gait == Gait.Run ? 36 : 24;
        float period = gait switch
        {
            Gait.Walk => .78f, Gait.Run => .60f, Gait.Quiet => 1.13f,
            Gait.CrouchWalk => .90f, Gait.CrouchQuiet => 1.24f, Gait.Search => 1.15f, _ => 2.7f
        };
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder + "/" + name + ".anim");
        if (!clip)
        {
            clip = new AnimationClip { name = name, frameRate = 30f };
            AssetDatabase.CreateAsset(clip, Folder + "/" + name + ".anim");
        }
        clip.ClearCurves();
        var curves = new Dictionary<string, Keyframe[]>();
        var muscleNames = HumanTrait.MuscleName;
        Quaternion previous = Quaternion.identity;
        for (int i = 0; i <= frames; i++)
        {
            float phase = (float)i / frames;
            var pose = rig.Sample(gait, direction, phase, armed);
            void Key(string property, float value)
            {
                if (!curves.TryGetValue(property, out var keys))
                    curves[property] = keys = new Keyframe[frames + 1];
                keys[i] = new Keyframe(phase * period, value);
            }
            // Muscles after the two hands belong to fingers. The reference has no finger chains.
            int end = Array.IndexOf(muscleNames, "Right Hand In-Out");
            for (int m = 0; m <= end; m++) Key(muscleNames[m], pose.muscles[m]);
            if (end < 0) throw new InvalidOperationException("Cannot find the Mecanim hand muscle range.");
            if (gait != Gait.Search)
            {
                Key("RootT.x", pose.bodyPosition.x);
                Key("RootT.y", pose.bodyPosition.y);
                Key("RootT.z", pose.bodyPosition.z);
                var q = pose.bodyRotation;
                if (Quaternion.Dot(q, previous) < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                previous = q;
                Key("RootQ.x", q.x);
                Key("RootQ.y", q.y);
                Key("RootQ.z", q.z);
                Key("RootQ.w", q.w);
            }
        }
        var bindings = new List<EditorCurveBinding>();
        var animationCurves = new List<AnimationCurve>();
        foreach (var entry in curves)
        {
            var keys = entry.Value;
            var curve = keys.All(k => Mathf.Abs(k.value - keys[0].value) < .0001f)
                ? AnimationCurve.Constant(0, period, keys[0].value)
                : new AnimationCurve(keys);
            for (int i = 0; i < curve.length; i++) curve.SmoothTangents(i, 0);
            if (gait == Gait.Run && curve.length == frames + 1)
            {
                // A foot is travelling back when the contact-to-contact loop wraps.
                // Keep its velocity through that seam when resampling at render rate.
                float tangent = (keys[1].value - keys[frames - 1].value) * frames / (2f * period);
                for (int end = 0; end <= frames; end += frames)
                {
                    var key = curve[end];
                    key.inTangent = key.outTangent = tangent;
                    curve.MoveKey(end, key);
                }
            }
            bindings.Add(EditorCurveBinding.FloatCurve("", typeof(Animator), entry.Key));
            animationCurves.Add(curve);
        }
        AnimationUtility.SetEditorCurves(clip, bindings.ToArray(), animationCurves.ToArray());
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        settings.keepOriginalOrientation = true;
        settings.keepOriginalPositionY = true;
        settings.keepOriginalPositionXZ = true;
        settings.loopBlendOrientation = true;
        settings.loopBlendPositionY = true;
        settings.loopBlendPositionXZ = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    public static void VerifyController()
    {
        var controller = EnsureController();
        using var reference = new MotionRig();
        var animator = reference.CreateAnimator(controller);
        VerifyAnimator(animator);
    }

    public static void VerifyAnimator(Animator animator)
    {
        var graph = UnityEngine.Playables.PlayableGraph.Create("Nightfall motion verification");
        try
        {
            graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
            var machine = UnityEngine.Animations.AnimatorControllerPlayable.Create(graph, animator.runtimeAnimatorController);
            var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "Character", animator);
            output.SetSourcePlayable(machine);
            graph.Play();

            Vector3 Joint(HumanBodyBones bone) =>
                animator.transform.InverseTransformPoint(animator.GetBoneTransform(bone).position);
            void Sample(string state, float time, float speed, Vector2 direction, bool low, bool quiet, bool search)
            {
                machine.SetFloat("Speed", speed);
                machine.SetFloat("MoveX", direction.x);
                machine.SetFloat("MoveZ", direction.y);
                machine.SetBool("Crouched", low);
                machine.SetBool("Quiet", quiet);
                machine.SetBool("Searching", search);
                machine.Play("Base Layer." + state, 0, time);
                machine.Play(search ? "Search.Rummage" : "Search.At rest", 1, time);
                graph.Evaluate(.001f);
            }
            void Require(bool condition, string detail)
            {
                if (!condition) throw new InvalidOperationException("Humanoid animation verification failed for " +
                    animator.name + ": " + detail);
            }
            Sample("Walk", 0, 0, Vector2.zero, false, false, false);
            float standing = Joint(HumanBodyBones.Hips).y;
            float floor = Joint(HumanBodyBones.LeftFoot).y;
            Sample("CrouchWalk", 0, 0, Vector2.zero, true, false, false);
            float drop = standing - Joint(HumanBodyBones.Hips).y;
            float scale = animator.humanScale;
            Require(drop > .14f * scale, "crouch hip drop = " + drop);
            float ankleDelta = Joint(HumanBodyBones.LeftFoot).y - floor;
            Require(Mathf.Abs(ankleDelta) < .14f * scale, "crouch ankle displacement = " + ankleDelta);
            foreach (var direction in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
            {
                Sample("Walk", 0, 3.5f, direction, false, false, false);
                var first = Joint(HumanBodyBones.LeftFoot);
                Sample("Walk", .5f, 3.5f, direction, false, false, false);
                var movement = first - Joint(HumanBodyBones.LeftFoot);
                float swing = Vector2.Dot(new Vector2(movement.x, movement.z), direction);
                Require(swing > .12f * scale, "walk " + direction + " projected foot swing = " + swing);
            }
            foreach (var move in new[] { ("Walk", 6f, false, false), ("Quiet", 1.5f, false, true),
                ("CrouchWalk", 1.8f, true, false), ("CrouchQuiet", .75f, true, true) })
            {
                Sample(move.Item1, 0, move.Item2, Vector2.up, move.Item3, move.Item4, false);
                float first = Joint(HumanBodyBones.LeftFoot).z;
                Sample(move.Item1, .5f, move.Item2, Vector2.up, move.Item3, move.Item4, false);
                Require(first - Joint(HumanBodyBones.LeftFoot).z > .08f * scale,
                    move.Item1 + " cycle has insufficient foot travel");
            }
            Sample("Walk", .12f, MovementSpeed.Resolve(true, false), Vector2.up, false, false, false);
            var leftAnkle = Joint(HumanBodyBones.LeftFoot);
            var leftHand = Joint(HumanBodyBones.LeftHand);
            Sample("Walk", .62f, MovementSpeed.Resolve(true, false), Vector2.up, false, false, false);
            Require(Joint(HumanBodyBones.LeftFoot).y - leftAnkle.y > .10f * scale, "run recovery heel does not lift");
            Require(Joint(HumanBodyBones.LeftHand).z - leftHand.z > .08f * scale, "run arm does not oppose the planted leg");

            Sample("CrouchWalk", .2f, 0, Vector2.zero, true, false, false);
            var hand = Joint(HumanBodyBones.RightHand);
            var foot = Joint(HumanBodyBones.LeftFoot);
            Sample("CrouchWalk", .2f, 0, Vector2.zero, true, false, true);
            float reach = Vector3.Distance(hand, Joint(HumanBodyBones.RightHand));
            Require(reach > .1f * scale, "search hand displacement = " + reach);
            Require(Vector3.Distance(foot, Joint(HumanBodyBones.LeftFoot)) < .03f * scale, "search moved a planted foot");
            Debug.Log($"[CharacterAnimations] {animator.name}: seven actions, four directions, search mask passed. " +
                $"Hip drop {drop:F3}, ankle delta {ankleDelta:F3}, hand reach {reach:F3}.");
        }
        finally { graph.Destroy(); }
    }
    sealed class MotionRig : IDisposable
    {
        readonly GameObject root = new("Motion reference") { hideFlags = HideFlags.HideAndDontSave };
        readonly Dictionary<HumanBodyBones, Transform> bones = new();
        readonly HumanPoseHandler handler;
        readonly Avatar avatar;
        HumanPose pose;

        public MotionRig()
        {
            var hips = Bone(HumanBodyBones.Hips, root.transform, 0, .96f, 0);
            var spine = Bone(HumanBodyBones.Spine, hips, 0, 1.08f, 0);
            var chest = Bone(HumanBodyBones.Chest, spine, 0, 1.32f, 0);
            var neck = Bone(HumanBodyBones.Neck, chest, 0, 1.51f, 0);
            Bone(HumanBodyBones.Head, neck, 0, 1.61f, 0);
            foreach (bool left in new[] { true, false })
            {
                float x = left ? -1 : 1;
                var shoulder = Bone(Side(left,"Shoulder"), chest, x * .075f, 1.45f, 0);
                var arm = Bone(Side(left,"UpperArm"), shoulder, x * .175f, 1.45f, 0);
                var elbow = Bone(Side(left,"LowerArm"), arm, x * .47f, 1.45f, 0);
                Bone(Side(left,"Hand"), elbow, x * .73f, 1.45f, 0);
                var thigh = Bone(Side(left,"UpperLeg"), hips, x * .09f, .94f, 0);
                var knee = Bone(Side(left,"LowerLeg"), thigh, x * .09f, .50f, .012f);
                var foot = Bone(Side(left,"Foot"), knee, x * .09f, .085f, 0);
                Bone(Side(left,"Toes"), foot, x * .09f, .035f, .16f);
            }
            var description = new HumanDescription
            {
                human = bones.Select(pair => new HumanBone
                {
                    boneName = pair.Value.name, humanName = HumanTrait.BoneName[(int)pair.Key],
                    limit = new HumanLimit { useDefaultValues = true }
                }).ToArray(),
                skeleton = root.GetComponentsInChildren<Transform>().Select(t => new SkeletonBone
                {
                    name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale
                }).ToArray(),
                upperArmTwist = .5f, lowerArmTwist = .5f, upperLegTwist = .5f, lowerLegTwist = .5f,
                armStretch = .05f, legStretch = .05f
            };
            avatar = AvatarBuilder.BuildHumanAvatar(root, description);
            if (!avatar.isValid || !avatar.isHuman)
                throw new InvalidOperationException("Cannot bake the humanoid motion reference.");
            handler = new HumanPoseHandler(avatar, root.transform);
        }

        public Animator CreateAnimator(RuntimeAnimatorController controller)
        {
            var animator = root.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            return animator;
        }

        Transform Bone(HumanBodyBones id, Transform parent, float x, float y, float z)
        {
            var t = new GameObject(id.ToString()).transform;
            t.SetParent(parent, false);
            t.position = new Vector3(x, y, z);
            bones.Add(id, t);
            return t;
        }

        static HumanBodyBones Side(bool left, string part) =>
            (HumanBodyBones)Enum.Parse(typeof(HumanBodyBones), (left ? "Left" : "Right") + part);

        public HumanPose Sample(Gait gait, Vector2 direction, float phase, bool armed = false)
        {
            foreach (var bone in bones.Values) bone.localRotation = Quaternion.identity;
            if (gait == Gait.Run)
            {
                PoseRun(direction, phase, armed);
                if (armed) PoseCarry(true, theta: phase * 2 * Mathf.PI);
                handler.GetHumanPose(ref pose);
                return pose;
            }
            bool low = gait == Gait.Crouched || gait == Gait.CrouchWalk || gait == Gait.CrouchQuiet;
            bool moving = direction != Vector2.zero;
            float theta = phase * Mathf.PI * 2;
            float step = gait switch { Gait.Walk => .33f, Gait.Quiet => .19f,
                Gait.CrouchWalk => .22f, Gait.CrouchQuiet => .13f, _ => 0 };
            float lift = gait switch { Gait.Walk => .115f, Gait.CrouchWalk => .07f,
                Gait.Quiet => .055f, Gait.CrouchQuiet => .04f, _ => 0 };
            float sway = armed ? .78f : 1f;
            float rise = moving ? step * .09f * sway * -Mathf.Cos(2 * theta) : .003f * Mathf.Sin(theta);
            var hips = bones[HumanBodyBones.Hips];
            hips.position = new Vector3(moving ? -.02f * sway * Mathf.Sin(theta) : 0,
                (low ? .63f : .91f) + rise, low ? -.09f : 0);
            var spine = bones[HumanBodyBones.Spine];
            spine.localRotation = Quaternion.Euler(low ? 20 : 4,
                moving ? -5 * sway * Mathf.Cos(theta) : 0, 0);
            bones[HumanBodyBones.Neck].localRotation = Quaternion.Euler(low ? -12 : -3, 0, 0);
            foreach (bool left in new[] { true, false })
            {
                float side = left ? -1 : 1;
                float p = Mathf.Repeat(phase + (left ? 0 : .5f), 1);
                float swing = Mathf.Clamp01(2 * p - 1);
                float travel = p < .5f ? 1 - 4 * p : -Mathf.Cos(Mathf.PI * swing);
                var ankle = new Vector3(side * (low ? .16f : .12f) + direction.x * step * .74f * travel,
                    .085f + lift * Mathf.Sin(Mathf.PI * swing), direction.y * step * travel);
                // During a strafe keep the swing foot in its own lane and arc it forward
                // around the planted foot as the character passes over it.
                ankle.z += direction.x * side * .10f + Mathf.Abs(direction.x) * .08f * Mathf.Sin(Mathf.PI * swing);
                var foot = bones[Side(left, "Foot")];
                Bend(bones[Side(left,"UpperLeg")], bones[Side(left,"LowerLeg")], foot, ankle,
                    new Vector3(side * .1f, 0, 1));
                foot.rotation = Quaternion.Euler(moving ? -direction.y * 12 * Mathf.Sin(2 * Mathf.PI * swing) : 0, side * 4, 0);
                var upperArm = bones[Side(left,"UpperArm")];
                var elbow = bones[Side(left,"LowerArm")];
                var hand = bones[Side(left,"Hand")];
                Vector3 wrist = upperArm.position + new Vector3(side * .05f,
                    -.43f + step * .08f * Mathf.Cos(theta), .13f - side * step * .5f * Mathf.Cos(theta));
                if (gait == Gait.Search)
                    wrist = upperArm.position + new Vector3(-side * .065f + .048f * Mathf.Sin(theta),
                        -.18f + .06f * Mathf.Sin(theta + side), .40f + side * .08f * Mathf.Cos(theta));
                Bend(upperArm, elbow, hand, wrist, new Vector3(side * .65f, -.75f, -.85f));
            }
            if (armed) PoseCarry(false, theta);
            handler.GetHumanPose(ref pose);
            return pose;
        }

        // Author both wrists about the same stock on the reference skeleton.
        // Runtime hand IK refines these retargeted poses for the selected gun and avatar.
        void PoseCarry(bool sprint, float theta)
        {
            var shoulder = bones[HumanBodyBones.RightUpperArm];
            var stock = shoulder.position + new Vector3(.015f, -.035f, .025f);
            var axis = sprint ? Quaternion.Euler(27, -52, -8) : Quaternion.identity;
            var grip = sprint ? shoulder.position + new Vector3(-.105f, -.19f, .18f)
                : stock + new Vector3(-.018f, -.065f, .235f);
            grip += new Vector3(0, .008f * Mathf.Cos(2*theta), .006f * Mathf.Sin(theta));
            foreach (bool left in new[]{false,true})
            {
                var wrist = grip + axis * (left ? new Vector3(-.075f, .026f, .22f) : Vector3.zero);
                Bend(bones[Side(left,"UpperArm")], bones[Side(left,"LowerArm")], bones[Side(left,"Hand")],
                    wrist, new Vector3(left ? -.65f : .65f, -.85f, -.48f));
            }
        }

        // One cycle starts with the left heel landing. Distances are metres on
        // the reference rig; tangents are metres (or degrees) per cycle.
        static readonly AnimationCurve RunTravel = new(
            new Keyframe(0, .35f, -2.72f, -2.72f),
            new Keyframe(.26f, -.357f, -2.72f, -2.72f),
            new Keyframe(.42f, -.53f, 0, 0),
            new Keyframe(.64f, -.19f, 2.55f, 2.55f),
            new Keyframe(.90f, .42f, .35f, .35f),
            new Keyframe(1, .35f, -2.72f, -2.72f));
        static readonly AnimationCurve RunLift = new(
            new Keyframe(0, 0), new Keyframe(.28f, 0),
            new Keyframe(.46f, .15f, 1.45f, 1.45f),
            new Keyframe(.62f, .255f), new Keyframe(.82f, .091f, -1.05f, -1.05f),
            new Keyframe(1, 0));
        static readonly AnimationCurve RunFootPitch = new(
            new Keyframe(0, -8, 65, 65), new Keyframe(.13f, 0, 25, 25),
            new Keyframe(.32f, 25, 150, 150), new Keyframe(.46f, 43),
            new Keyframe(.72f, 2, -126, -126), new Keyframe(.90f, -12),
            new Keyframe(1, -8, 65, 65));

        void PoseRun(Vector2 direction, float phase, bool armed)
        {
            float angle = 2 * Mathf.PI * phase;
            float reach = Mathf.Cos(angle);
            float compression = Mathf.Cos(2 * angle - 1.42f);
            float lateral = Mathf.Abs(direction.x);
            float forward = direction.y;
            var hips = bones[HumanBodyBones.Hips];
            float sway = armed ? .78f : 1f;
            hips.position = new Vector3(-.018f * sway * Mathf.Cos(angle - .7f),
                .875f - .038f * sway * compression, .009f * compression);
            hips.localRotation = Quaternion.Euler(1.7f * forward, 5 * reach * forward,
                -2 * direction.x + 2.5f * reach);
            bones[HumanBodyBones.Spine].localRotation = Quaternion.Euler(
                5 + 9 * Mathf.Max(0, forward) + 1.4f * compression,
                -11 * sway * reach * forward, -3 * direction.x - 2.7f * reach);
            bones[HumanBodyBones.Neck].localRotation = Quaternion.Euler(
                -4 - 4 * Mathf.Max(0, forward), 4 * reach * forward, 2 * direction.x);

            foreach (bool left in new[] { true, false })
            {
                float side = left ? -1 : 1;
                float p = Mathf.Repeat(phase + (left ? 0 : .5f), 1);
                float travel = RunTravel.Evaluate(p) * (armed ? 1.09f : 1f);
                float lift = RunLift.Evaluate(p) * (armed ? 1.12f : 1f);
                float pitch = RunFootPitch.Evaluate(p) * (forward + .24f * lateral);
                // Raise the heel around the ball of the foot on push-off.
                float toeRoll = .15f * Mathf.Max(0, Mathf.Sin(pitch * Mathf.Deg2Rad));
                var ankle = new Vector3(side * (.105f + lateral * .03f) + direction.x * travel * .67f,
                    .085f + toeRoll + lift * (1 - .30f * lateral),
                    forward * travel * (forward < 0 ? .82f : 1) + direction.x * side * .13f);
                var foot = bones[Side(left, "Foot")];
                Bend(bones[Side(left, "UpperLeg")], bones[Side(left, "LowerLeg")], foot, ankle,
                    new Vector3(side * .10f + .25f * direction.x, 0, 1));
                foot.rotation = Quaternion.Euler(pitch, side * 3 + 18 * direction.x, 0);

                // The elbow trails the leading leg on the same side. Drive
                // upper and lower segments separately to retain a bent elbow.
                float drive = -Mathf.Cos(2 * Mathf.PI * p - .1f) * (forward + .48f * lateral);
                var shoulder = bones[Side(left, "UpperArm")];
                var elbow = bones[Side(left, "LowerArm")];
                var wrist = bones[Side(left, "Hand")];
                var upper = new Vector3(side * .22f - direction.x * .12f * reach, -.92f, .83f * drive - .11f);
                var lower = new Vector3(-side * .1f, .27f + .63f * drive, .93f);
                shoulder.rotation = Quaternion.FromToRotation(elbow.position - shoulder.position, upper) * shoulder.rotation;
                elbow.rotation = Quaternion.FromToRotation(wrist.position - elbow.position, lower) * elbow.rotation;
            }
        }

        static void Bend(Transform upper, Transform lower, Transform end, Vector3 target, Vector3 pole)
        {
            float a = Vector3.Distance(upper.position, lower.position);
            float b = Vector3.Distance(lower.position, end.position);
            Vector3 line = target - upper.position;
            Vector3 axis = line.normalized;
            float distance = Mathf.Clamp(line.magnitude, Mathf.Abs(a - b) + .0001f, a + b - .0001f);
            float along = (distance * distance + a * a - b * b) / (2 * distance);
            float off = Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
            Vector3 joint = upper.position + along * axis + off * Vector3.ProjectOnPlane(pole, axis).normalized;
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, joint - upper.position) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(end.position - lower.position, target - lower.position) * lower.rotation;
        }

        public void Dispose()
        {
            handler.Dispose();
            UnityEngine.Object.DestroyImmediate(avatar);
            UnityEngine.Object.DestroyImmediate(root);
        }
    }
}

