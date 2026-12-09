#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class SessionAudioTests : ScopeBTestFixture
{
    private const string k_systemPrefab = "Assets/ZombieWar/Prefabs/System.prefab";
    private const string k_musicPref = "UserOnMusic";
    private const string k_sfxPref = "UserOnSFX";

    [UnityTest]
    public IEnumerator SoundManager_FreshSystemsReadSavedMixedPreferences_ApplyMuteToAllSources()
    {
        var original = Object.FindAnyObjectByType<SceneController>();
        Assert.That(original, Is.Not.Null);
        Object.Destroy(original.gameObject);
        yield return null;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(k_systemPrefab);
        Assert.That(prefab, Is.Not.Null);
        GameObject system = null;
        try
        {
            for (int launch = 0; launch < 2; launch++)
            {
                bool musicOn = launch != 0;
                bool sfxOn = !musicOn;
                PlayerPrefs.SetInt(k_musicPref, musicOn ? 1 : 0);
                PlayerPrefs.SetInt(k_sfxPref, sfxOn ? 1 : 0);
                PlayerPrefs.Save();

                system = Object.Instantiate(prefab);
                system.GetComponent<MainStateManager>().enabled = false;
                var profile = system.GetComponentInChildren<UserProfile>(true);
                var serialized = new SerializedObject(profile);
                serialized.FindProperty("m_seedFakeData").boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var sound = system.GetComponentInChildren<SoundManager>(true);

                float deadline = Time.realtimeSinceStartup + 5f;
                while (!profile.IsInitialized && Time.realtimeSinceStartup < deadline)
                    yield return null;
                yield return null;
                yield return null;

                Assert.That(profile.IsInitialized, Is.True);
                Assert.That(profile.OnMusic, Is.EqualTo(musicOn));
                Assert.That(profile.OnSFX, Is.EqualTo(sfxOn));
                Assert.That(GetSource(sound, "m_musicSource").mute, Is.EqualTo(!musicOn));
                Assert.That(GetSource(sound, "m_sfxSource").mute, Is.EqualTo(!sfxOn));
                Assert.That(GetSource(sound, "m_voiceSource").mute, Is.EqualTo(!sfxOn));

                Object.Destroy(system);
                yield return null;
            }
        }
        finally
        {
            if (system != null)
                Object.Destroy(system);
        }
    }

    [UnityTest]
    public IEnumerator PauseAndResume_DuringActiveRun_PreserveBgmAndPauseOnlyGameplayVoice()
    {
        var game = GamePlayController.Instance;
        var sound = SoundManager.Instance;
        sound.SetMuteSFX(false);
        var music = GetSource(sound, "m_musicSource");
        var sfx = GetSource(sound, "m_sfxSource");
        Assert.That(game.TryStartLevel(out string error), Is.True, error);
        var gameplayClip = GetMusicClip(sound, ESoundId.Bg_MainGame);
        Assert.That(music.clip, Is.SameAs(gameplayClip));
        Assert.That(music.loop, Is.True);
        game.OnUpdate();
        yield return null;

        var clip = AudioClip.Create("Task8 test voice", 480000, 1, 48000, false);
        try
        {
            var soundData = new GameplaySound();
            var clips = typeof(GameplaySound).GetField("m_clips", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(clips, Is.Not.Null);
            clips.SetValue(soundData, new[] { clip });
            int handle = sound.PlayGameplaySound(soundData, Vector3.zero);
            Assert.That(handle, Is.GreaterThan(0));
            var voice = sound.GetComponentsInChildren<AudioSource>(true).Single(source => source.clip == clip);
            Assert.That(voice.isPlaying, Is.True);

            // A deliberate nonzero position distinguishes the same clip from a fresh playback.
            Assert.That(gameplayClip.samples, Is.GreaterThan(gameplayClip.frequency * 4));
            music.timeSamples = gameplayClip.frequency * 2;
            yield return null;
            Assert.That(music.timeSamples, Is.GreaterThan(gameplayClip.frequency));

            game.OnPause();
            game.OnUpdate();
            yield return null;
            yield return null;
            Assert.That(game.IsPaused, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(voice.isPlaying, Is.False);
            Assert.That(sound.IsGameplaySoundActive(handle), Is.True);
            int pausedSamples = voice.timeSamples;
            Assert.That(music.isPlaying, Is.True);
            Assert.That(music.clip, Is.SameAs(gameplayClip));
            int musicSamples = music.timeSamples;

            sound.OnPlaySfxAudio(clip);
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(sfx.isPlaying, Is.True);
            Assert.That(voice.timeSamples, Is.EqualTo(pausedSamples));
            Assert.That(music.timeSamples, Is.GreaterThan(musicSamples));

            game.OnResume();
            game.OnUpdate();
            game.OnUpdate();
            yield return null;
            yield return null;
            Assert.That(game.IsPaused, Is.False);
            Assert.That(game.IsGamePlaying, Is.True);
            Assert.That(voice.isPlaying, Is.True);
            Assert.That(music.clip, Is.SameAs(gameplayClip));
            Assert.That(music.timeSamples, Is.GreaterThan(musicSamples));
        }
        finally
        {
            game.OnResume();
            game.OnFreeData();
            sfx.Stop();
            Object.Destroy(clip);
        }
    }

    [UnityTest]
    public IEnumerator Settings_ToggleMusicDuringTimeLock_UpdatesDisplayAndSavedPreference()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out string error), Is.True, error);
        UIManager.Instance.ShowScreen(ScreenType.Gameplay);
        game.OnUpdate();
        game.EnterSettingPopupStatus();
        game.OnUpdate();
        game.OnUpdate();
        Assert.That(Time.timeScale, Is.Zero);

        var popup = Object.FindAnyObjectByType<UISettingPopup>();
        Assert.That(popup.IsShowing, Is.True);
        var serialized = new SerializedObject(popup);
        var toggle = serialized.FindProperty("m_musicAction").objectReferenceValue as Button;
        var label = serialized.FindProperty("m_musicState").objectReferenceValue as TMP_Text;
        Assert.That(toggle, Is.Not.Null);
        Assert.That(toggle.isActiveAndEnabled && toggle.IsInteractable(), Is.True);
        Assert.That(label, Is.Not.Null);
        Assert.That(label.isActiveAndEnabled, Is.True);
        bool desired = !UserProfile.Instance.OnMusic;
        Assert.That(label.text, Is.EqualTo(desired ? "OFF" : "ON"));
        toggle.onClick.Invoke();
        Assert.That(UserProfile.Instance.OnMusic, Is.EqualTo(desired));
        Assert.That(PlayerPrefs.GetInt(k_musicPref), Is.EqualTo(desired ? 1 : 0));
        Assert.That(GetSource(SoundManager.Instance, "m_musicSource").mute, Is.EqualTo(!desired));
        Assert.That(label.text, Is.EqualTo(desired ? "ON" : "OFF"));
        Assert.That(Time.timeScale, Is.Zero);
        yield return null;
    }

    [UnityTest]
    public IEnumerator Restart_FailedSetupRoutesHome_ReplacesGameplayTrackWithMenu()
    {
        // Keep the prototype assets while entering the same named-scene route as a build.
        var prototype = SceneManager.GetActiveScene();
        var alias = SceneManager.CreateScene(SceneController.GameplaySceneName);
        foreach (var root in prototype.GetRootGameObjects())
            SceneManager.MoveGameObjectToScene(root, alias);
        SceneManager.SetActiveScene(alias);
        yield return SceneManager.UnloadSceneAsync(prototype);

        var state = MainStateManager.Instance;
        state.enabled = true;
        float deadline = Time.realtimeSinceStartup + 5f;
        while ((state.MainState != MainStateManager.MainStateType.MainMenu || state.MainStatus != MainStateManager.MainStatusType.Update) && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(state.TryStartGameplay(), Is.True);
        var game = GamePlayController.Instance;
        deadline = Time.realtimeSinceStartup + 5f;
        while (!game.IsGamePlaying && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(game.IsGamePlaying, Is.True);
        var sound = SoundManager.Instance;
        var music = GetSource(sound, "m_musicSource");
        Assert.That(music.clip, Is.SameAs(GetMusicClip(sound, ESoundId.Bg_MainGame)));

        LevelManager.Instance.enabled = false;
        LogAssert.Expect(LogType.Error, "[GamePlayController] Cannot start: The gameplay scene needs an active LevelManager with a Player Prefab.");
        game.RestartLevel();
        yield return null;
        yield return null;
        Assert.That(state.MainState, Is.EqualTo(MainStateManager.MainStateType.MainMenu));
        Assert.That(UIManager.Instance.GetCurrentScreen(), Is.EqualTo(ScreenType.Home));
        Assert.That(state.LastStartError, Does.Contain("active LevelManager"));
        Assert.That(music.clip, Is.SameAs(GetMusicClip(sound, ESoundId.Bg_MainMenu)));
        Assert.That(music.loop, Is.True);
    }

    [UnityTest]
    public IEnumerator TryStartLevel_SetupFails_LeavesMenuMusicSelected()
    {
        var game = GamePlayController.Instance;
        var sound = SoundManager.Instance;
        var music = GetSource(sound, "m_musicSource");
        UIManager.Instance.ShowScreen(ScreenType.Home);
        var menuClip = GetMusicClip(sound, ESoundId.Bg_MainMenu);
        Assert.That(music.clip, Is.SameAs(menuClip));
        Assert.That(music.loop, Is.True);
        game.enabled = false;
        try
        {
            Assert.That(game.TryStartLevel(out string error), Is.False);
            Assert.That(error, Does.Contain("active and enabled"));
            Assert.That(music.clip, Is.SameAs(menuClip));
        }
        finally
        {
            game.enabled = true;
        }

        yield return null;
    }

    [UnityTest]
    public IEnumerator ResultThenHome_SelectsExistingVictoryDefeatAndMenuRoutes()
    {
        var game = GamePlayController.Instance;
        var sound = SoundManager.Instance;
        var music = GetSource(sound, "m_musicSource");
        var ui = UIManager.Instance;

        foreach (bool win in new[] { true, false })
        {
            game.SetRunResult(new GamePlayController.RunResult { isWin = win });
            ui.ShowPopup(PopupType.LevelComplete);
            var resultClip = GetMusicClip(sound, win ? ESoundId.Bg_Victory : ESoundId.Bg_Deafeat);
            Assert.That(music.clip, Is.SameAs(resultClip));
            Assert.That(music.loop, Is.False);
            ui.HideAllUIPopup();
        }

        ui.ShowScreen(ScreenType.Home);
        Assert.That(music.clip, Is.SameAs(GetMusicClip(sound, ESoundId.Bg_MainMenu)));
        Assert.That(music.loop, Is.True);
        yield return null;
    }

    private static AudioSource GetSource(SoundManager sound, string propertyName)
    {
        var source = new SerializedObject(sound).FindProperty(propertyName)?.objectReferenceValue as AudioSource;
        Assert.That(source, Is.Not.Null, propertyName);
        return source;
    }

    private static AudioClip GetMusicClip(SoundManager sound, ESoundId id)
    {
        var clip = sound.GetSoundMusicAudioClip(id)?.Clip;
        Assert.That(clip, Is.Not.Null, id.ToString());
        return clip;
    }
}
#endif
