# Task review package
Git metadata is absent. This package compares complete source manifests and file preimages.
Base manifest SHA256: 5F155A05F1BECEDC45B96DC74B54E024585E5EA727DDB167EFB4588E0E227C29
Current manifest SHA256: 96DB3B286691C9881700D12F905E0648B3F0D26CF27A6E137BE580475AEA9E55
Changed/added: 2; removed: 0
## Changed-file list
- MODIFIED: Assets/Tests/EditMode/ScopeBTestRunnerCapture.cs (9175 bytes)
- MODIFIED: Assets/Tests/EditMode/ScopeBTestRunnerCaptureTests.cs (5281 bytes)
## Diffs
### Assets/Tests/EditMode/ScopeBTestRunnerCapture.cs
```diff
diff --git "a/F:\\3D_TopDownShooter\\.superpowers\\sdd\\2026-11-17-zombie-shooter-scope-b\\task-01-fix-01-before\\Assets\\Tests\\EditMode\\ScopeBTestRunnerCapture.cs" "b/F:\\3D_TopDownShooter\\Assets\\Tests\\EditMode\\ScopeBTestRunnerCapture.cs"
index cb91ca8..6fb302f 100644
--- "a/F:\\3D_TopDownShooter\\.superpowers\\sdd\\2026-11-17-zombie-shooter-scope-b\\task-01-fix-01-before\\Assets\\Tests\\EditMode\\ScopeBTestRunnerCapture.cs"
+++ "b/F:\\3D_TopDownShooter\\Assets\\Tests\\EditMode\\ScopeBTestRunnerCapture.cs"
@@ -30,20 +30,24 @@ public static class ScopeBTestRunnerCapture
         if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
             throw new InvalidOperationException("Editor must be idle before starting a test run.");
         for (int i = 0; i < SceneManager.sceneCount; i++)
         {
             var scene = SceneManager.GetSceneAt(i);
             if (scene.isLoaded && scene.isDirty)
                 throw new InvalidOperationException("Cannot run tests while scene is dirty: " + (string.IsNullOrEmpty(scene.path) ? scene.name : scene.path));
         }
         if (string.IsNullOrWhiteSpace(outputPath) || File.Exists(outputPath))
             throw new ArgumentException("Supply a new output path to preserve prior evidence.");
+        if (!string.Equals(Path.GetExtension(outputPath), ".txt", StringComparison.OrdinalIgnoreCase))
+            throw new ArgumentException("The text output path must use the .txt extension.");
+        if (File.Exists(Path.ChangeExtension(outputPath, ".xml")))
+            throw new ArgumentException("The derived XML output path already exists.");
         TestMode testMode;
         string assembly;
         if (mode == "EditMode")
         {
             testMode = TestMode.EditMode;
             assembly = "ZombieWar.EditMode.Tests";
         }
         else if (mode == "PlayMode")
         {
             testMode = TestMode.PlayMode;
```
### Assets/Tests/EditMode/ScopeBTestRunnerCaptureTests.cs
```diff
diff --git "a/F:\\3D_TopDownShooter\\.superpowers\\sdd\\2026-11-17-zombie-shooter-scope-b\\task-01-fix-01-before\\Assets\\Tests\\EditMode\\ScopeBTestRunnerCaptureTests.cs" "b/F:\\3D_TopDownShooter\\Assets\\Tests\\EditMode\\ScopeBTestRunnerCaptureTests.cs"
index 29554fc..6de18f7 100644
--- "a/F:\\3D_TopDownShooter\\.superpowers\\sdd\\2026-11-17-zombie-shooter-scope-b\\task-01-fix-01-before\\Assets\\Tests\\EditMode\\ScopeBTestRunnerCaptureTests.cs"
+++ "b/F:\\3D_TopDownShooter\\Assets\\Tests\\EditMode\\ScopeBTestRunnerCaptureTests.cs"
@@ -1,20 +1,58 @@
 using System;
 using System.IO;
 using NUnit.Framework;
 using UnityEditor;
 using UnityEditor.SceneManagement;
 using UnityEngine;
 using UnityEngine.SceneManagement;
 
 public class ScopeBTestRunnerCaptureTests
 {
+    [Test]
+    public void Run_ExistingXml_PreservesSentinelAndState()
+    {
+        string output = ".verification/scope-b/collision-" + Guid.NewGuid().ToString("N") + ".txt";
+        string xml = Path.ChangeExtension(output, ".xml");
+        const string sentinel = "existing XML evidence";
+        File.WriteAllText(xml, sentinel);
+        string before = SessionState.GetString("ScopeBTestOutput", "");
+        bool pending = SessionState.GetBool("ScopeBReloadRestorePending", false);
+        bool enabled = EditorSettings.enterPlayModeOptionsEnabled;
+        var options = EditorSettings.enterPlayModeOptions;
+        var error = Assert.Throws<ArgumentException>(() => ScopeBTestRunnerCapture.Run("EditMode", output));
+        Assert.That(error.Message, Does.Contain("XML"));
+        Assert.That(File.ReadAllText(xml), Is.EqualTo(sentinel));
+        Assert.That(File.Exists(output), Is.False);
+        Assert.That(SessionState.GetString("ScopeBTestOutput", ""), Is.EqualTo(before));
+        Assert.That(SessionState.GetBool("ScopeBReloadRestorePending", false), Is.EqualTo(pending));
+        Assert.That(EditorSettings.enterPlayModeOptionsEnabled, Is.EqualTo(enabled));
+        Assert.That(EditorSettings.enterPlayModeOptions, Is.EqualTo(options));
+    }
+
+    [Test]
+    public void Run_XmlTextPath_RejectsBeforeStateMutation()
+    {
+        string output = ".verification/scope-b/xml-output-" + Guid.NewGuid().ToString("N") + ".xml";
+        string before = SessionState.GetString("ScopeBTestOutput", "");
+        bool pending = SessionState.GetBool("ScopeBReloadRestorePending", false);
+        bool enabled = EditorSettings.enterPlayModeOptionsEnabled;
+        var options = EditorSettings.enterPlayModeOptions;
+        var error = Assert.Throws<ArgumentException>(() => ScopeBTestRunnerCapture.Run("EditMode", output));
+        Assert.That(error.Message, Does.Contain(".txt"));
+        Assert.That(File.Exists(output), Is.False);
+        Assert.That(SessionState.GetString("ScopeBTestOutput", ""), Is.EqualTo(before));
+        Assert.That(SessionState.GetBool("ScopeBReloadRestorePending", false), Is.EqualTo(pending));
+        Assert.That(EditorSettings.enterPlayModeOptionsEnabled, Is.EqualTo(enabled));
+        Assert.That(EditorSettings.enterPlayModeOptions, Is.EqualTo(options));
+    }
+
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
```
