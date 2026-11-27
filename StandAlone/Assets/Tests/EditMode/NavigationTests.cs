using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEditor;

public class NavigationTests
{
    [Test]
    public void DuplicateClickIsRejectedUntilLoadCompletes()
    {
        var state = new NavigationState();
        Assert.IsTrue(state.TryBegin("TestMap"));
        Assert.IsFalse(state.TryBegin("Hideout"));
        state.Complete();
        Assert.IsTrue(state.TryBegin("MainMenu"));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("Unknown")]
    public void InvalidDestinationDoesNotLockNavigation(string destination)
    {
        var state = new NavigationState();
        Assert.IsFalse(state.TryBegin(destination));
        Assert.IsFalse(state.IsLoading);
        Assert.IsTrue(state.TryBegin("Hideout"));
    }

    [Test]
    public void RegisteredScenesAreLoadableInPlayerOrder()
    {
        Assert.AreSame(SceneCatalog.MainMenu, SceneCatalog.All[0]);
        CollectionAssert.AreEqual(SceneCatalog.All.Select(scene => scene.AssetPath),
            EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path));
        foreach (var scene in SceneCatalog.All)
        {
            Assert.AreSame(scene, SceneCatalog.Find(scene.Id));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(scene.AssetPath), scene.AssetPath);
        }
    }
}
