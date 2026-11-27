using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Nightfall;
public class FlowSmokeTests
{
    [UnityTest] public IEnumerator TwoRoundTripsKeepOnePlayerListenerAndUsableViews()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return null;
        if(!SceneFlow.Instance)new GameObject("SceneFlow").AddComponent<SceneFlow>();
        for(int i=0;i<2;i++)
        {
            ClickButton("藏身处");
            yield return WaitFor("Hideout");
            var h=Object.FindFirstObjectByType<HideoutCamera>();Assert.IsNotNull(h);
            Assert.AreEqual(1,Object.FindObjectsByType<FirstPersonMotor>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(1,Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length);
            var original=h.player.transform.position;h.SetFirstPerson(true);yield return null;
            Assert.IsTrue(h.player.InputEnabled);Assert.IsTrue(h.player.view.gameObject.activeInHierarchy);
            var view=Object.FindFirstObjectByType<SceneView>();view.SetPause(true);Assert.IsFalse(h.player.InputEnabled);
            view.SetPause(false);Assert.IsTrue(h.player.InputEnabled);
            h.SetFirstPerson(false);Assert.Less(Vector3.Distance(original,h.player.transform.position),.2f);
            SceneFlow.Instance.Load("MainMenu");yield return WaitFor("MainMenu");
            Assert.AreEqual(0,Object.FindObjectsByType<FirstPersonMotor>(FindObjectsSortMode.None).Length);
            ClickButton("选择行动区域");
            ClickButton("返回");
            ClickButton("选择行动区域");
            ClickButton("开始行动");
            SceneFlow.Instance.Load("Hideout");yield return WaitFor("TestMap");
            Assert.AreEqual(1,Object.FindObjectsByType<FirstPersonMotor>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(1,Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length);
            SceneFlow.Instance.Load("MainMenu");yield return WaitFor("MainMenu");
            Assert.AreEqual(CursorLockMode.None,Cursor.lockState);
        }
    }

    static void ClickButton(string label)
    {
        var button = Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
            .SingleOrDefault(candidate => candidate.name == label);
        Assert.IsNotNull(button, $"Missing visible button '{label}'");
        button.onClick.Invoke();
    }

    IEnumerator WaitFor(string name)
    {
        float deadline=Time.realtimeSinceStartup+30;
        while(SceneFlow.Instance.IsLoading && Time.realtimeSinceStartup<deadline)yield return null;
        Assert.IsFalse(SceneFlow.Instance.IsLoading,"Scene load timed out");Assert.AreEqual(name,SceneManager.GetActiveScene().name);yield return null;
    }
}
