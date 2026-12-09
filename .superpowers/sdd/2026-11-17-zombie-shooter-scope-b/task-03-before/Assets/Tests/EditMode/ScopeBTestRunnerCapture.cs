using System;
using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class ScopeBTestRunnerCapture
{
    private const string m_output = "ScopeBTestOutput";
    private const string m_pending = "ScopeBReloadRestorePending";
    private const string m_finished = "ScopeBReloadRunFinished";
    private const string m_originalEnabled = "ScopeBReloadOriginalEnabled";
    private const string m_originalOptions = "ScopeBReloadOriginalOptions";
    private const string m_restoreOutput = "ScopeBReloadRestoreOutput";
    private static readonly TestRunnerApi m_api;

    static ScopeBTestRunnerCapture()
    {
        m_api = ScriptableObject.CreateInstance<TestRunnerApi>();
        m_api.RegisterCallbacks(new Capture());
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        EditorApplication.update += RestoreWhenIdle;
    }

    public static void Run(string mode, string outputPath, string testFilter = null)
    {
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
        if (!string.Equals(Path.GetExtension(outputPath), ".txt", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("The text output path must use the .txt extension.");
        if (File.Exists(Path.ChangeExtension(outputPath, ".xml")))
            throw new ArgumentException("The derived XML output path already exists.");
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
            assembly = "ZombieWar.PlayMode.Tests";
        }
        else
        {
            throw new ArgumentException("Mode must be EditMode or PlayMode.");
        }

        if (SessionState.GetBool(m_pending, false))
            throw new InvalidOperationException("Previous PlayMode settings restoration is pending.");

        try
        {
            if (testMode == TestMode.PlayMode)
            {
                bool enabled = EditorSettings.enterPlayModeOptionsEnabled;
                var options = EditorSettings.enterPlayModeOptions;
                SessionState.SetBool(m_originalEnabled, enabled);
                SessionState.SetInt(m_originalOptions, (int)options);
                SessionState.SetString(m_restoreOutput, outputPath);
                SessionState.SetBool(m_finished, false);
                SessionState.SetBool(m_pending, true);
                if (enabled)
                    EditorSettings.enterPlayModeOptions = options & ~EnterPlayModeOptions.DisableDomainReload;
            }

            SessionState.SetString(m_output, outputPath);
            var filter = new Filter { testMode = testMode, assemblyNames = new[] { assembly } };
            if (!string.IsNullOrWhiteSpace(testFilter))
                filter.testNames = new[] { testFilter };
            m_api.Execute(new ExecutionSettings(filter));
        }
        catch
        {
            SessionState.EraseString(m_output);
            if (SessionState.GetBool(m_pending, false))
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                    RestoreOptions();
                else
                    SessionState.SetBool(m_finished, true);
            }
            throw;
        }
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(m_pending, false))
            SessionState.SetBool(m_finished, true);
    }

    private static void RestoreWhenIdle()
    {
        if (!SessionState.GetBool(m_pending, false) || !SessionState.GetBool(m_finished, false) ||
            EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;
        RestoreOptions();
    }

    private static void RestoreOptions()
    {
        bool enabled = SessionState.GetBool(m_originalEnabled, false);
        var options = (EnterPlayModeOptions)SessionState.GetInt(m_originalOptions, 0);
        string output = SessionState.GetString(m_restoreOutput, "");
        EditorSettings.enterPlayModeOptions = options;
        EditorSettings.enterPlayModeOptionsEnabled = enabled;
        PersistOptions(enabled, options);
        if (output != "" && File.Exists(output))
        {
            try
            {
                File.AppendAllText(output, "Restored Editor options: enabled=" + EditorSettings.enterPlayModeOptionsEnabled + " flags=" + (int)EditorSettings.enterPlayModeOptions + "\n");
            }
            catch (IOException exception)
            {
                Debug.LogWarning("Could not append settings restoration evidence: " + exception.Message);
            }
        }
        SessionState.EraseBool(m_pending);
        SessionState.EraseBool(m_finished);
        SessionState.EraseBool(m_originalEnabled);
        SessionState.EraseInt(m_originalOptions);
        SessionState.EraseString(m_restoreOutput);
    }

    private static void PersistOptions(bool enabled, EnterPlayModeOptions options)
    {
        const string path = "ProjectSettings/EditorSettings.asset";
        var objects = InternalEditorUtility.LoadSerializedFileAndForget(path);
        if (objects.Length != 1 || EditorUtility.IsPersistent(objects[0]))
            throw new InvalidOperationException("Could not load detached EditorSettings for restoration.");
        var serialized = new SerializedObject(objects[0]);
        var enabledProperty = serialized.FindProperty("m_EnterPlayModeOptionsEnabled");
        var optionsProperty = serialized.FindProperty("m_EnterPlayModeOptions");
        if (enabledProperty == null || optionsProperty == null)
            throw new InvalidOperationException("EditorSettings restoration fields are missing.");
        enabledProperty.boolValue = enabled;
        optionsProperty.intValue = (int)options;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        InternalEditorUtility.SaveToSerializedFileAndForget(objects, path, true);
        var verify = InternalEditorUtility.LoadSerializedFileAndForget(path);
        if (verify.Length != 1)
            throw new InvalidOperationException("Could not verify restored EditorSettings.");
        var readback = new SerializedObject(verify[0]);
        if (readback.FindProperty("m_EnterPlayModeOptionsEnabled").boolValue != enabled ||
            readback.FindProperty("m_EnterPlayModeOptions").intValue != (int)options)
            throw new InvalidOperationException("Restored EditorSettings do not match saved options.");
    }

    private class Capture : ICallbacks
    {
        private string Path => SessionState.GetString(m_output, "");
        public void RunStarted(ITestAdaptor tests)
        {
            if (Path == "") return;
            File.WriteAllText(Path, "Discovered tree: " + tests.TestCaseCount + " cases\n");
            if (SessionState.GetBool(m_pending, false))
                File.AppendAllText(Path, "Editor options: originalEnabled=" + SessionState.GetBool(m_originalEnabled, false) +
                    " originalFlags=" + SessionState.GetInt(m_originalOptions, 0) +
                    " runEnabled=" + EditorSettings.enterPlayModeOptionsEnabled + " runFlags=" + (int)EditorSettings.enterPlayModeOptions + "\n");
        }
        public void RunFinished(ITestResultAdaptor result)
        {
            if (Path == "") return;
            try
            {
                File.AppendAllText(Path, "Result: " + result.ResultState + " passed: " + result.PassCount + " failed: " + result.FailCount + " skipped: " + result.SkipCount + "\n");
                TestRunnerApi.SaveResultToFile(result, System.IO.Path.ChangeExtension(Path, ".xml"));
            }
            finally
            {
                SessionState.EraseString(m_output);
                if (SessionState.GetBool(m_pending, false))
                    SessionState.SetBool(m_finished, true);
            }
        }
        public void TestStarted(ITestAdaptor test) { }
        public void TestFinished(ITestResultAdaptor result)
        {
            if (Path != "") File.AppendAllText(Path, result.FullName + " " + result.ResultState + " " + result.Message + "\n" + result.StackTrace + "\n");
        }
    }
}
