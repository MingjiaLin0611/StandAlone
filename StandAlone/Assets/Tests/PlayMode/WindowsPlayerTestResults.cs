#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.IO;
using NUnit.Framework.Interfaces;
using UnityEngine;
using UnityEngine.TestRunner;

[assembly: TestRunCallback(typeof(WindowsPlayerTestResults))]

public sealed class WindowsPlayerTestResults : ITestRunCallback
{
    public void RunStarted(ITest tests) { }
    public void TestStarted(ITest test) { }
    public void TestFinished(ITestResult result) { }

    public void RunFinished(ITestResult result)
    {
        string path = Environment.GetEnvironmentVariable("NIGHTFALL_PLAYER_RESULTS");
        if (string.IsNullOrEmpty(path)) return;
        File.WriteAllText(path, result.ToXml(true).OuterXml);
        Application.Quit(result.ResultState.Status == TestStatus.Passed ? 0 : 1);
    }
}
#endif
