using NUnit.Framework;
using Nightfall;
using UnityEngine;
using UnityEngine.InputSystem;

public abstract class GameInputFixture
{
    WeaponLoadout previousWeapons;
    static readonly System.Reflection.PropertyInfo weaponsProperty =
        typeof(InventorySession).GetProperty(nameof(InventorySession.Weapons));

    [SetUp]
    public void StartWeaponSession()
    {
        previousWeapons = InventorySession.Weapons;
        weaponsProperty.SetValue(null, new WeaponLoadout());
    }

    [TearDown]
    public void RestoreWeaponSession() => weaponsProperty.SetValue(null, previousWeapons);

    // Interaction regressions need known item footprints, reveal order or ammo tier.
    protected static void UseLootFixture(LootContainer box, params string[] items) =>
        typeof(LootContainer).GetProperty(nameof(LootContainer.Contents))
            .SetValue(box, LootContents.Create(0, items));

    protected static System.Collections.IEnumerator WaitForInventoryInput()
    {
        var page = GameObject.Find("Backpack and container").GetComponent<CanvasGroup>();
        float deadline = Time.realtimeSinceStartup + 3f;
        while (!page.interactable && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.IsTrue(page.interactable, "Inventory input should be available once the opening animation reveals the page.");
    }

    // Some regressions measure individual phalanges of the original Saki mesh.
    // Bind that fixture before loading its scene and restore the in-memory selection afterwards.
    protected void UseDetailedSaki()
    {
#if UNITY_EDITOR
        const string originalPrefabGuid = "739695acafb447449a494a7aa5062331";
        string path = UnityEditor.AssetDatabase.GUIDToAssetPath(originalPrefabGuid);
        BindFixture(path);
#else
        var animator = Resources.Load<CharacterProfile>("ActiveCharacter").prefab.GetComponentInChildren<Animator>(true);
        if (animator.GetComponentInParent<BlockCharacterRig>() || !animator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal))
            Assert.Ignore("This player build has no detailed finger mesh. Run the detailed Saki fixture in Editor PlayMode.");
#endif
    }

    protected void UseBlockSaki()
    {
#if UNITY_EDITOR
        BindFixture("Assets/Generated/Characters/BlockSaki/Character.prefab");
#else
        if (!Resources.Load<CharacterProfile>("ActiveCharacter").prefab.GetComponentInChildren<BlockCharacterRig>(true))
            Assert.Ignore("This player build has no block avatar. Run the block Saki fixture in Editor PlayMode.");
#endif
    }

#if UNITY_EDITOR
    CharacterProfile profile;
    GameObject previousPrefab;
    RuntimeAnimatorController previousController;
    Vector3 previousLeftGrip, previousRightGrip;
    InputSettings.EditorInputBehaviorInPlayMode previousRouting;
    InputSettings.BackgroundBehavior previousFocus;

    void BindFixture(string path)
    {
        var fixture = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Assert.IsNotNull(fixture, "Missing character regression fixture at " + path);
        if (!profile)
        {
            profile = Resources.Load<CharacterProfile>("ActiveCharacter");
            previousPrefab = profile.prefab;
            previousController = profile.controller;
            previousLeftGrip = profile.leftGripEuler;
            previousRightGrip = profile.rightGripEuler;
        }
        profile.prefab = fixture;
        profile.controller = fixture.GetComponentInChildren<Animator>(true).runtimeAnimatorController;
        profile.leftGripEuler = profile.rightGripEuler = Vector3.zero;
    }

    [SetUp]
    public void RouteSyntheticEventsToGame()
    {
        previousRouting = InputSystem.settings.editorInputBehaviorInPlayMode;
        previousFocus = InputSystem.settings.backgroundBehavior;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
    }

    [TearDown]
    public void RestoreEventRouting()
    {
        if (profile)
        {
            profile.prefab = previousPrefab;
            profile.controller = previousController;
            profile.leftGripEuler = previousLeftGrip;
            profile.rightGripEuler = previousRightGrip;
            profile = null;
        }
        InputSystem.settings.editorInputBehaviorInPlayMode = previousRouting;
        InputSystem.settings.backgroundBehavior = previousFocus;
    }
#endif
}
