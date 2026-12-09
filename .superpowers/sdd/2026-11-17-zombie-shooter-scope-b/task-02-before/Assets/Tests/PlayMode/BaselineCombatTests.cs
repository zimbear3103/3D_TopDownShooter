#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

public class BaselineCombatTests : ScopeBTestFixture
{
    [UnityTest]
    public IEnumerator Start_ValidTestScene_CreatesPlayerAndWeapon()
    {
        var game = GamePlayController.Instance;
        Assert.That(game, Is.Not.Null);
        Assert.That(game.TryStartLevel(out var error), Is.True, error);
        yield return null;
        Assert.That(game.Player, Is.Not.Null);
        Assert.That(game.Player.Stats.MaxHealth, Is.EqualTo(100f));
        Assert.That(game.Player.WeaponSocket, Is.Not.Null);
        Assert.That(game.Player.ActiveWeapon, Is.Not.Null);
        Assert.That(game.Player.GetComponent<PlayerHandIKController>(), Is.Not.Null);
    }

    [UnityTest]
    public IEnumerator PlayerInput_KeyboardAndGamepad_InvokesMoveAndAim()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out var error), Is.True, error);
        game.OnUpdate();
        var player = game.Player;
        var input = player.GetComponent<PlayerInput>();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        var gamepad = InputSystem.AddDevice<Gamepad>();
        try
        {
            input.SwitchCurrentControlScheme("Keyboard", keyboard, mouse);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.RightArrow));
            InputSystem.Update();
            Debug.Log("IMMEDIATE focus=" + Application.isFocused + " inputEnabled=" + input.inputIsActive + " actionEnabled=" + input.actions.FindAction("Move").enabled + " key=" + keyboard.wKey.isPressed + " action=" + input.actions.FindAction("Move").ReadValue<Vector2>());
            yield return null;
            yield return null;
            var moveAction = input.actions.FindAction("Move");
            var moveField = typeof(PlayerController).GetField("m_moveInput", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Debug.Log("INPUT_DIAGNOSTIC canAct=" + player.CanAct + " scheme=" + input.currentControlScheme + " paired=" + string.Join(",", input.devices) + " controls=" + string.Join(",", moveAction.controls) + " action=" + moveAction.ReadValue<Vector2>() + " callback=" + moveField.GetValue(player));
            Assert.That(input.currentControlScheme, Is.EqualTo("Keyboard"));
            Assert.That(player.IsMoving, Is.True, "W did not reach OnMove");
            Assert.That(player.IsAimingActive, Is.True, "Right Arrow did not reach OnAim");
            input.SwitchCurrentControlScheme("GamePad", gamepad);
            InputSystem.QueueStateEvent(gamepad, new GamepadState { leftStick = new Vector2(1f, 0f), rightStick = new Vector2(0f, 1f) });
            InputSystem.Update();
            Debug.Log("IMMEDIATE focus=" + Application.isFocused + " inputEnabled=" + input.inputIsActive + " actionEnabled=" + input.actions.FindAction("Move").enabled + " key=" + keyboard.wKey.isPressed + " action=" + input.actions.FindAction("Move").ReadValue<Vector2>());
            yield return null;
            Assert.That(input.currentControlScheme, Is.EqualTo("GamePad"));
            Assert.That(player.IsMoving, Is.True, "left stick did not reach OnMove");
            Assert.That(player.IsAimingActive, Is.True, "right stick did not reach OnAim");
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(gamepad);
        }
    }

    [UnityTest]
    public IEnumerator PlayerInput_UnpairedKeyboardActivity_AutoSwitchesFromGamepad()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        var gamepad = InputSystem.AddDevice<Gamepad>();
        try
        {
            var game = GamePlayController.Instance;
            Assert.That(game.TryStartLevel(out var error), Is.True, error);
            game.OnUpdate();
            var input = game.Player.GetComponent<PlayerInput>();
            input.SwitchCurrentControlScheme("GamePad", gamepad);
            Assert.That(input.currentControlScheme, Is.EqualTo("GamePad"));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            InputSystem.Update();
            yield return null;
            yield return null;
            Assert.That(input.currentControlScheme, Is.EqualTo("Keyboard"));
            Assert.That(game.Player.IsMoving, Is.True);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(gamepad);
        }
    }

    [UnityTest]
    public IEnumerator WeaponPickup_OverlappingPlayer_CollectsRifle()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out var error), Is.True, error);
        game.OnUpdate();
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ZombieWar/Prefabs/Ingame/RiflePickup.prefab");
        var pickup = Object.Instantiate(prefab, game.Player.transform.position, Quaternion.identity);
        Physics.SyncTransforms();
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.That(pickup.activeSelf, Is.False, "Rifle trigger did not collect");
        Object.Destroy(pickup);
    }

    [UnityTest]
    public IEnumerator BombPickup_OverlappingPlayer_IncreasesBombCount()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out var error), Is.True, error);
        game.OnUpdate();
        int before = game.Player.BombCount;
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ZombieWar/Prefabs/Ingame/Grenade.prefab");
        var pickup = Object.Instantiate(prefab, game.Player.transform.position, Quaternion.identity);
        Physics.SyncTransforms();
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.That(game.Player.BombCount, Is.EqualTo(before + 1));
        Assert.That(pickup.activeSelf, Is.False);
        Object.Destroy(pickup);
    }

    [UnityTest]
    public IEnumerator ReloadSwapAndGrenade_ActiveRun_KeepWorking()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out var error), Is.True, error);
        game.OnUpdate();
        var player = game.Player;
        var pistol = player.ActiveWeapon;
        int initialMagazine = pistol.AmmoInMagazine;
        Assert.That(pistol.TryFire(Vector3.forward, Time.time), Is.True);
        Assert.That(pistol.AmmoInMagazine, Is.EqualTo(initialMagazine - 1));
        player.onReloadGun();
        Assert.That(pistol.IsReloading, Is.True);
        yield return new WaitForSeconds(pistol.ReloadDuration + 0.1f);
        Assert.That(pistol.IsReloading, Is.False);
        Assert.That(pistol.AmmoInMagazine, Is.EqualTo(initialMagazine));
        var rifle = UnityEditor.AssetDatabase.LoadAssetAtPath<WeaponScriptableObject>("Assets/ZombieWar/ScriptableObjects/Rifle.asset");
        Assert.That(player.TryCollectWeapon(rifle), Is.True);
        Assert.That(player.ActiveWeapon.Data, Is.EqualTo(rifle));
        player.SwitchWeapon();
        Assert.That(player.ActiveWeapon, Is.EqualTo(pistol));
        int bombs = player.BombCount;
        Assert.That(bombs, Is.GreaterThan(0));
        player.OnThrowBomb();
        Assert.That(player.BombCount, Is.EqualTo(bombs - 1));
        var thrown = Object.FindAnyObjectByType<BombController>();
        Assert.That(thrown, Is.Not.Null);
        Assert.That(thrown.GetComponent<BombPickup>().enabled, Is.False);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.That(player.BombCount, Is.EqualTo(bombs - 1), "Thrown grenade must not be recollected");
    }

    [UnityTest]
    public IEnumerator Settings_ContinueAndRestart_ResumeGameplay()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var alias = UnityEngine.SceneManagement.SceneManager.CreateScene("GameplayZombie");
        foreach (var root in scene.GetRootGameObjects()) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, alias);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(alias);
        yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);
        var state = Object.FindAnyObjectByType<MainStateManager>(FindObjectsInactive.Include);
        Assert.That(state, Is.Not.Null);
        state.enabled = true;
        for (int i = 0; i < 6; i++) yield return null;
        Assert.That(state.MainState, Is.EqualTo(MainStateManager.MainStateType.MainMenu));
        var home = Object.FindAnyObjectByType<UIHome>(FindObjectsInactive.Include);
        var homeSO = new UnityEditor.SerializedObject(home);
        var homeSettings = homeSO.FindProperty("m_settingButton").objectReferenceValue as UnityEngine.UI.Button;
        Assert.That(homeSettings, Is.Not.Null);
        Assert.That(homeSettings.gameObject.activeInHierarchy && homeSettings.interactable, Is.True);
        homeSettings.onClick.Invoke();
        yield return null;
        var homePopup = Object.FindAnyObjectByType<UISettingPopup>(FindObjectsInactive.Include);
        Assert.That(homePopup.IsShowing, Is.True);
        var close = new UnityEditor.SerializedObject(homePopup).FindProperty("m_closeButton").objectReferenceValue as UnityEngine.UI.Button;
        close.onClick.Invoke();
        yield return null;
        Assert.That(homePopup.IsShowing, Is.False);
        var play = homeSO.FindProperty("m_playButton").objectReferenceValue as UnityEngine.UI.Button;
        Assert.That(play, Is.Not.Null);
        play.onClick.Invoke();
        for (int i = 0; i < 6; i++) yield return null;
        var game = GamePlayController.Instance;
        Assert.That(game.IsGamePlaying, Is.True, state.LastStartError);
        ScreenCapture.CaptureScreenshot(".verification/scope-b/gameplay-tuned.png");
        yield return null;
        var hud = Object.FindAnyObjectByType<UIInGame>(FindObjectsInactive.Include);
        var hudSO = new UnityEditor.SerializedObject(hud);
        var settings = hudSO.FindProperty("m_settingButton").objectReferenceValue as UnityEngine.UI.Button;
        Assert.That(settings, Is.Not.Null);
        settings.onClick.Invoke();
        for (int i = 0; i < 6; i++) yield return null;
        Assert.That(game.GameState, Is.EqualTo(GamePlayController.GameStateType.SettingIngame));
        Assert.That(Time.timeScale, Is.Zero);
        ScreenCapture.CaptureScreenshot(".verification/scope-b/settings-tuned.png");
        yield return null;
        var popup = Object.FindAnyObjectByType<UISettingPopup>(FindObjectsInactive.Include);
        var popupSO = new UnityEditor.SerializedObject(popup);
        foreach (var field in new[] { "m_bgmButton", "m_sfxButton", "m_vibrationButton" })
        {
            var toggle = popupSO.FindProperty(field).objectReferenceValue as Christina.UI.ToggleSwitch;
            Assert.That(toggle, Is.Not.Null);
            GameObject hiddenRow = null;
            if (!toggle.gameObject.activeInHierarchy)
            {
                hiddenRow = toggle.transform.parent.parent.gameObject;
                hiddenRow.SetActive(true);
            }
            Assert.That(toggle.gameObject.activeInHierarchy, Is.True, field);
            var target = toggle.onToggleOn.GetPersistentTarget(0) as ToggleSwitchButton;
            Assert.That(target, Is.Not.Null);
            var text = new UnityEditor.SerializedObject(target).FindProperty("m_textHandle").objectReferenceValue as TMPro.TextMeshProUGUI;
            Assert.That(text, Is.Not.Null);
            bool initial = toggle.CurrentValue;
            toggle.OnPointerClick(null);
            Assert.That(text.text, Is.EqualTo(initial ? "Off" : "On"));
            toggle.OnPointerClick(null);
            Assert.That(text.text, Is.EqualTo(initial ? "On" : "Off"));
            if (hiddenRow != null) hiddenRow.SetActive(false);
        }

        var middle = popupSO.FindProperty("m_middleButton").objectReferenceValue as UnityEngine.UI.Button;
        Assert.That(middle.gameObject.activeInHierarchy && middle.interactable, Is.True);
        middle.onClick.Invoke();
        for (int i = 0; i < 6; i++) yield return null;
        Assert.That(game.IsGamePlaying, Is.True);
        Assert.That(Time.timeScale, Is.GreaterThan(0));
        settings.onClick.Invoke();
        for (int i = 0; i < 6; i++) yield return null;
        var previous = game.Player;
        var restart = popupSO.FindProperty("m_leftButton").objectReferenceValue as UnityEngine.UI.Button;
        Assert.That(restart.gameObject.activeInHierarchy && restart.interactable, Is.True);
        restart.onClick.Invoke();
        for (int i = 0; i < 6; i++) yield return null;
        Assert.That(game.Player, Is.Not.Null);
        Assert.That(game.Player, Is.Not.EqualTo(previous));
        Assert.That(game.IsGamePlaying, Is.True);
        Assert.That(Time.timeScale, Is.GreaterThan(0));
    }

    [UnityTest]
    public IEnumerator MissingWeaponSocket_NonNullPlayer_ReturnsControlledError()
    {
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ZombieWar/Prefabs/Ingame/Tests/ScopeBPlayer.prefab");
        var malformed = Object.Instantiate(prefab);
        try
        {
            var controller = malformed.GetComponent<PlayerController>();
            var playerSO = new UnityEditor.SerializedObject(controller);
            playerSO.FindProperty("m_weaponSocket").objectReferenceValue = null;
            playerSO.ApplyModifiedPropertiesWithoutUndo();
            var levelSO = new UnityEditor.SerializedObject(LevelManager.Instance);
            levelSO.FindProperty("m_playerPrefab").objectReferenceValue = malformed;
            levelSO.ApplyModifiedPropertiesWithoutUndo();
            LogAssert.Expect(LogType.Error, "Equipping a weapon requires a socket, obstruction origin and a prefab with WeaponController on its root.");
            Assert.That(GamePlayController.Instance.TryStartLevel(out var error), Is.False);
            Assert.That(error, Does.Contain("player loadout"));
            Assert.That(GamePlayController.Instance.IsRunActive, Is.False);
            Assert.That(LevelManager.Instance.CurrentPlayer, Is.Null);
            yield return null;
        }
        finally
        {
            Object.Destroy(malformed);
        }
    }

    [UnityTest]
    public IEnumerator MissingPlayerPrefab_Start_ReturnsControlledError()
    {
        var level = LevelManager.Instance;
        var field = typeof(LevelManager).GetField("m_playerPrefab", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        field.SetValue(level, null);
        Assert.That(GamePlayController.Instance.TryStartLevel(out var error), Is.False);
        Assert.That(error, Does.Contain("Player Prefab"));
        yield return null;
    }
}
#endif
