using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ScopeBTestRunnerCaptureTests
{
    [Test]
    public void Run_ExistingXml_PreservesSentinelAndState()
    {
        string output = ".verification/scope-b/collision-" + Guid.NewGuid().ToString("N") + ".txt";
        string xml = Path.ChangeExtension(output, ".xml");
        const string sentinel = "existing XML evidence";
        File.WriteAllText(xml, sentinel);
        string before = SessionState.GetString("ScopeBTestOutput", "");
        bool pending = SessionState.GetBool("ScopeBReloadRestorePending", false);
        bool enabled = EditorSettings.enterPlayModeOptionsEnabled;
        var options = EditorSettings.enterPlayModeOptions;
        var error = Assert.Throws<ArgumentException>(() => ScopeBTestRunnerCapture.Run("EditMode", output));
        Assert.That(error.Message, Does.Contain("XML"));
        Assert.That(File.ReadAllText(xml), Is.EqualTo(sentinel));
        Assert.That(File.Exists(output), Is.False);
        Assert.That(SessionState.GetString("ScopeBTestOutput", ""), Is.EqualTo(before));
        Assert.That(SessionState.GetBool("ScopeBReloadRestorePending", false), Is.EqualTo(pending));
        Assert.That(EditorSettings.enterPlayModeOptionsEnabled, Is.EqualTo(enabled));
        Assert.That(EditorSettings.enterPlayModeOptions, Is.EqualTo(options));
    }

    [Test]
    public void Run_XmlTextPath_RejectsBeforeStateMutation()
    {
        string output = ".verification/scope-b/xml-output-" + Guid.NewGuid().ToString("N") + ".xml";
        string before = SessionState.GetString("ScopeBTestOutput", "");
        bool pending = SessionState.GetBool("ScopeBReloadRestorePending", false);
        bool enabled = EditorSettings.enterPlayModeOptionsEnabled;
        var options = EditorSettings.enterPlayModeOptions;
        var error = Assert.Throws<ArgumentException>(() => ScopeBTestRunnerCapture.Run("EditMode", output));
        Assert.That(error.Message, Does.Contain(".txt"));
        Assert.That(File.Exists(output), Is.False);
        Assert.That(SessionState.GetString("ScopeBTestOutput", ""), Is.EqualTo(before));
        Assert.That(SessionState.GetBool("ScopeBReloadRestorePending", false), Is.EqualTo(pending));
        Assert.That(EditorSettings.enterPlayModeOptionsEnabled, Is.EqualTo(enabled));
        Assert.That(EditorSettings.enterPlayModeOptions, Is.EqualTo(options));
    }

    [Test]
    public void Run_InvalidMode_PreservesSessionOutputAndOptions()
    {
        string output = ".verification/scope-b/invalid-guard-" + Guid.NewGuid().ToString("N") + ".txt";
        string before = SessionState.GetString("ScopeBTestOutput", "");
        bool enabled = EditorSettings.enterPlayModeOptionsEnabled;
        var options = EditorSettings.enterPlayModeOptions;
        bool pending = SessionState.GetBool("ScopeBReloadRestorePending", false);
        Assert.Throws<ArgumentException>(() => ScopeBTestRunnerCapture.Run("InvalidMode", output));
        Assert.That(SessionState.GetString("ScopeBTestOutput", ""), Is.EqualTo(before));
        Assert.That(SessionState.GetBool("ScopeBReloadRestorePending", false), Is.EqualTo(pending));
        Assert.That(EditorSettings.enterPlayModeOptionsEnabled, Is.EqualTo(enabled));
        Assert.That(EditorSettings.enterPlayModeOptions, Is.EqualTo(options));
        Assert.That(File.Exists(output), Is.False);
    }

    [Test]
    public void Run_DirtyOwnedScene_RejectsBeforeSessionOrOutput()
    {
        string output = ".verification/scope-b/dirty-guard-" + Guid.NewGuid().ToString("N") + ".txt";
        string before = SessionState.GetString("ScopeBTestOutput", "");
        bool beforeEnabled = EditorSettings.enterPlayModeOptionsEnabled;
        var beforeOptions = EditorSettings.enterPlayModeOptions;
        bool beforePending = SessionState.GetBool("ScopeBReloadRestorePending", false);
        for (int i = 0; i < SceneManager.sceneCount; i++)
            Assert.That(SceneManager.GetSceneAt(i).isDirty, Is.False, "Preexisting scene is dirty");
        var scene = EditorSceneManager.OpenScene("Assets/Tests/EditMode/Fixtures/DirtyGuardFixture.unity", OpenSceneMode.Additive);
        try
        {
            var temporary = new GameObject("ScopeBDirtyGuardTest");
            SceneManager.MoveGameObjectToScene(temporary, scene);
            EditorSceneManager.MarkSceneDirty(scene);
            Assert.That(scene.isDirty, Is.True);
            var error = Assert.Throws<InvalidOperationException>(() => ScopeBTestRunnerCapture.Run("EditMode", output));
            Assert.That(error.Message, Does.Contain("DirtyGuardFixture.unity"));
            Assert.That(SessionState.GetString("ScopeBTestOutput", ""), Is.EqualTo(before));
            Assert.That(File.Exists(output), Is.False);
            Assert.That(EditorSettings.enterPlayModeOptionsEnabled, Is.EqualTo(beforeEnabled));
            Assert.That(EditorSettings.enterPlayModeOptions, Is.EqualTo(beforeOptions));
            Assert.That(SessionState.GetBool("ScopeBReloadRestorePending", false), Is.EqualTo(beforePending));
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }
}
