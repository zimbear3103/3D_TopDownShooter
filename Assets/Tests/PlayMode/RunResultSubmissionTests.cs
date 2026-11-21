#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class RunResultSubmissionTests : LootTestFixture
{
    private LevelManager m_levelManager;
    private List<LevelScriptableObject> m_originalLevels;
    private LevelScriptableObject m_level;
    private string m_levelId;
    private string m_savedBoard;
    private int? m_savedBest;
    private bool m_prefsCaptured;

    private string BoardKey => $"ZombieWar.Top5.v1.{m_levelId}";
    private string BestKey => $"score_level_{m_levelId}";

    [SetUp]
    public void CreateIsolatedProfileKeys()
    {
        m_levelId = $"scope_b_task09_play_{Guid.NewGuid():N}";
        m_savedBoard = PlayerPrefs.HasKey(BoardKey) ? PlayerPrefs.GetString(BoardKey) : null;
        m_savedBest = PlayerPrefs.HasKey(BestKey) ? PlayerPrefs.GetInt(BestKey) : (int?)null;
        m_prefsCaptured = true;
        PlayerPrefs.DeleteKey(BoardKey);
        PlayerPrefs.DeleteKey(BestKey);
    }

    [UnityTearDown]
    public IEnumerator RestoreIsolatedLevelAndPrefs()
    {
        try
        {
            if (m_levelManager != null && m_originalLevels != null)
                LevelField.SetValue(m_levelManager, m_originalLevels);
            if (m_level != null)
                Object.Destroy(m_level);
        }
        finally
        {
            if (m_prefsCaptured)
            {
                if (m_savedBoard == null)
                    PlayerPrefs.DeleteKey(BoardKey);
                else
                    PlayerPrefs.SetString(BoardKey, m_savedBoard);
                if (m_savedBest.HasValue)
                    PlayerPrefs.SetInt(BestKey, m_savedBest.Value);
                else
                    PlayerPrefs.DeleteKey(BestKey);
                PlayerPrefs.Save();
            }

            m_prefsCaptured = false;
            m_originalLevels = null;
            m_levelManager = null;
            m_level = null;
        }

        yield break;
    }

    [UnityTest]
    public IEnumerator ResolveRun_RepeatedWinLoseAndShow_WritesOneSnapshot()
    {
        InstallIsolatedLevel();
        StartRun(forceAmmoRoll: false);
        var game = GamePlayController.Instance;
        FinishByTimer(game);

        Entry entry = Board().entries.Single();
        AssertEntryMatchesResult(entry, game.LastRunResult);
        Assert.That(entry.isWin, Is.True);
        Assert.That(entry.kills, Is.Zero);
        Assert.That(entry.survivedSeconds, Is.EqualTo(m_level.SurvivalDuration).Within(0.001f));

        string raw = PlayerPrefs.GetString(BoardKey);
        game.PlayerWin();
        Assert.That(game.PlayerLose(0f).MoveNext(), Is.False);
        UIManager.Instance.ShowPopup(PopupType.LevelComplete);
        UIManager.Instance.ShowPopup(PopupType.LevelComplete);
        Assert.That(PlayerPrefs.GetString(BoardKey), Is.EqualTo(raw));
        yield return null;
    }

    [UnityTest]
    public IEnumerator Show_ResultWithValidIdentity_DoesNotSubmitBeforeResolve()
    {
        InstallIsolatedLevel();
        var game = GamePlayController.Instance;
        object snapshot = new GamePlayController.RunResult
        {
            songName = m_level.LevelName,
            score = 4,
            bestScore = 4,
            isWin = false
        };
        ResultField("runId").SetValue(snapshot, Guid.NewGuid().ToString("N"));
        ResultField("levelId").SetValue(snapshot, m_levelId);
        ResultField("survivedSeconds").SetValue(snapshot, 5f);
        game.SetRunResult((GamePlayController.RunResult)snapshot);

        UIManager.Instance.ShowPopup(PopupType.LevelComplete);
        UIManager.Instance.ShowPopup(PopupType.LevelComplete);
        Assert.That(PlayerPrefs.HasKey(BoardKey), Is.False);
        Assert.That(PlayerPrefs.HasKey(BestKey), Is.False);
        yield return null;
    }

    [UnityTest]
    public IEnumerator Show_StoredLocalResults_RefreshesRowsAndEmptyStateWithoutWriting()
    {
        InstallIsolatedLevel();
        StartRun(forceAmmoRoll: false);
        var game = GamePlayController.Instance;
        FinishByTimer(game);
        game.OnUpdate();

        var popup = Object.FindAnyObjectByType<UILevelComplete>(FindObjectsInactive.Include);
        Assert.That(popup, Is.Not.Null);
        var serializedPopup = new SerializedObject(popup);
        TMP_Text title = TextReference(serializedPopup.FindProperty("m_localTopTitleText"));
        TMP_Text empty = TextReference(serializedPopup.FindProperty("m_localTopEmptyText"));
        SerializedProperty rowReferences = serializedPopup.FindProperty("m_localTopRows");
        Assert.That(rowReferences, Is.Not.Null, "The Result popup needs five fixed leaderboard row references.");
        Assert.That(rowReferences.arraySize, Is.EqualTo(5));
        TMP_Text[] rows = Enumerable.Range(0, 5)
            .Select(index => TextReference(rowReferences.GetArrayElementAtIndex(index))).ToArray();
        Assert.That(rows.Distinct().Count(), Is.EqualTo(5));

        const int legacyBest = 93;
        PlayerPrefs.SetInt(BestKey, legacyBest);
        string fullBoard = SeedBoard(
            new Entry { kills = 16, isWin = true, survivedSeconds = 180f, completedOrder = 3 },
            new Entry { kills = 12, isWin = false, survivedSeconds = 22f, completedOrder = 1 },
            new Entry { kills = 12, isWin = true, survivedSeconds = 180f, completedOrder = 4 },
            new Entry { kills = 6, isWin = false, survivedSeconds = 31f, completedOrder = 2 },
            new Entry { kills = 0, isWin = false, survivedSeconds = 9f, completedOrder = 5 });

        object snapshot = new GamePlayController.RunResult
        {
            songName = m_level.LevelName,
            score = 4,
            bestScore = 41,
            isWin = false
        };
        ResultField("runId").SetValue(snapshot, Guid.NewGuid().ToString("N"));
        ResultField("levelId").SetValue(snapshot, m_levelId);
        ResultField("survivedSeconds").SetValue(snapshot, 15f);
        game.SetRunResult((GamePlayController.RunResult)snapshot);

        UIManager.Instance.ShowPopup(PopupType.LevelComplete);
        Assert.That(popup.IsShowing, Is.True);
        Assert.That(title.isActiveAndEnabled, Is.True);
        Assert.That(title.text, Is.EqualTo($"TOP 5 LOCAL \u2014 {m_level.LevelName}"));
        TMP_Text score = TextReference(serializedPopup.FindProperty("m_scoreText"));
        TMP_Text best = TextReference(serializedPopup.FindProperty("m_scoreBestText"));
        Assert.That(score.isActiveAndEnabled, Is.True);
        Assert.That(score.text, Is.EqualTo("4"));
        Assert.That(best.isActiveAndEnabled, Is.True);
        Assert.That(best.text, Is.EqualTo("BEST: 41"));
        Assert.That(empty.isActiveAndEnabled, Is.False);
        AssertRow(rows[0], 1, 16);
        AssertRow(rows[1], 2, 12);
        AssertRow(rows[2], 3, 12);
        StringAssert.IsMatch(@"\bLOSE\b", rows[1].text.ToUpperInvariant(), "The earlier tied loss ranks first.");
        StringAssert.IsMatch(@"\bWIN\b", rows[2].text.ToUpperInvariant());
        AssertRow(rows[3], 4, 6);
        AssertRow(rows[4], 5, 0);
        yield return CaptureResultAt1080p("filled");
        Assert.That(PlayerPrefs.GetString(BoardKey), Is.EqualTo(fullBoard));
        Assert.That(PlayerPrefs.GetInt(BestKey), Is.EqualTo(legacyBest));

        PlayerPrefs.DeleteKey(BoardKey);
        UIManager.Instance.ShowPopup(PopupType.LevelComplete);
        AssertEmptyBoard(empty, rows);
        Assert.That(PlayerPrefs.HasKey(BoardKey), Is.False);
        Assert.That(best.text, Is.EqualTo("BEST: 41"));
        yield return CaptureResultAt1080p("empty");

        string partialBoard = SeedBoard(new Entry { kills = 8, isWin = false, survivedSeconds = 19f, completedOrder = 1 });
        UIManager.Instance.ShowPopup(PopupType.LevelComplete);
        Assert.That(empty.isActiveAndEnabled, Is.False);
        AssertRow(rows[0], 1, 8);
        Assert.That(rows.Skip(1).Any(row => row.isActiveAndEnabled), Is.False);
        Assert.That(PlayerPrefs.GetString(BoardKey), Is.EqualTo(partialBoard));

        const string malformed = "{invalid";
        PlayerPrefs.SetString(BoardKey, malformed);
        UIManager.Instance.ShowPopup(PopupType.LevelComplete);
        AssertEmptyBoard(empty, rows);
        Assert.That(PlayerPrefs.GetString(BoardKey), Is.EqualTo(malformed));
        Assert.That(PlayerPrefs.GetInt(BestKey), Is.EqualTo(legacyBest));
    }

    [UnityTest]
    public IEnumerator RestartLevel_CompletedRunThenPlayerDeath_RecordsNewIdentityAndElapsedTime()
    {
        InstallIsolatedLevel();
        StartRun(forceAmmoRoll: false);
        var game = GamePlayController.Instance;
        FinishByTimer(game);
        Entry first = Board().entries.Single();

        game.RestartLevel();
        Assert.That(game.IsRunActive, Is.True, game.LastSetupError);
        game.OnUpdate();
        SetRemainingTime(game, m_level.SurvivalDuration - 23.5f);
        var stats = game.Player.Stats;
        stats.TakeDamage(new DamageInfo(stats.CurrentHealth, stats.transform.position, Vector3.forward, 0f, null));

        Entry[] entries = Board().entries;
        Assert.That(entries, Has.Length.EqualTo(2));
        Assert.That(entries[0].runId, Is.EqualTo(first.runId));
        Assert.That(entries[1].runId, Is.Not.EqualTo(first.runId));
        Assert.That(entries[1].completedOrder, Is.GreaterThan(first.completedOrder));
        Assert.That(entries[1].isWin, Is.False);
        Assert.That(entries[1].survivedSeconds, Is.EqualTo(23.5f).Within(0.001f));
        AssertEntryMatchesResult(entries[1], game.LastRunResult);
        yield return null;
    }

    [UnityTest]
    public IEnumerator TryStartLevel_UnresolvedQuitHomeOrFailedSetup_DoesNotWrite()
    {
        InstallIsolatedLevel();
        var game = GamePlayController.Instance;
        StartRun(forceAmmoRoll: false);
        game.QuitLevel();
        game.PlayerWin();
        Assert.That(PlayerPrefs.HasKey(BoardKey), Is.False);
        Assert.That(PlayerPrefs.HasKey(BestKey), Is.False);

        StartRun(forceAmmoRoll: false);
        MainStateManager.Instance.ReturnHome();
        game.PlayerWin();
        Assert.That(PlayerPrefs.HasKey(BoardKey), Is.False);
        Assert.That(PlayerPrefs.HasKey(BestKey), Is.False);

        typeof(LevelScriptableObject).GetField("m_mapPrefab", m_instanceFlags).SetValue(m_level, null);
        Assert.That(game.TryStartLevel(out string error), Is.False);
        Assert.That(error, Is.Not.Empty);
        game.PlayerWin();
        Assert.That(PlayerPrefs.HasKey(BoardKey), Is.False);
        Assert.That(PlayerPrefs.HasKey(BestKey), Is.False);
        yield return null;
    }

    [UnityTest]
    public IEnumerator ResolveRun_RegularKillLootAndBoss_SavesOnlyTwoKills()
    {
        InstallIsolatedLevel();
        NamedEncounter bossEncounter = m_level.NamedEncounters.Single(encounter => encounter.Id == "boss");
        typeof(LevelScriptableObject).GetField("m_namedEncounters", m_instanceFlags).SetValue(m_level,
            new List<NamedEncounter> { bossEncounter });

        var player = StartRun();
        var game = GamePlayController.Instance;
        var spawner = Object.FindAnyObjectByType<ZombieSpawner>();

        SetReserve(player.ActiveWeapon, 0);
        Kill(SpawnZombie(), 1f, WeaponData("Rifle"));
        Assert.That(game.KillCount, Is.EqualTo(1));
        Assert.That(ActiveAmmo().Single().TryCollect(player), Is.EqualTo(12));
        var gun = ActiveDynamicGuns().Single();
        gun.transform.position = player.transform.position;
        Physics.SyncTransforms();
        for (int i = 0; i < 8 && gun.gameObject.activeSelf; i++)
            yield return new WaitForFixedUpdate();
        Assert.That(gun.gameObject.activeSelf, Is.False);
        Assert.That(player.ActiveWeapon.Data, Is.SameAs(WeaponData("Rifle")));
        Assert.That(game.KillCount, Is.EqualTo(1));

        ZombieController boss = null;
        void CaptureBoss(ZombieController spawned) => boss = spawned;
        float bossStart = m_level.Waves[bossEncounter.DueWaveNumber - 1].StartSecond;
        spawner.BossSpawned += CaptureBoss;
        try
        {
            for (int i = 0; i < 4 && boss == null; i++)
            {
                SetRemainingTime(game, m_level.SurvivalDuration - bossStart);
                game.OnUpdate();
                if (boss == null)
                    yield return null;
            }
        }
        finally
        {
            spawner.BossSpawned -= CaptureBoss;
        }

        Assert.That(boss, Is.Not.Null, "The test level's named boss must spawn through the scheduler.");
        var hit = new DamageInfo(boss.Stats.CurrentHealth, boss.transform.position, Vector3.forward, 0f, null);
        boss.Stats.TakeDamage(hit);
        boss.Stats.TakeDamage(hit);
        Assert.That(game.KillCount, Is.EqualTo(2));
        Assert.That(game.IsRunActive, Is.True);
        Assert.That(PlayerPrefs.HasKey(BoardKey), Is.False);

        FinishByTimer(game);
        Entry entry = Board().entries.Single();
        AssertEntryMatchesResult(entry, game.LastRunResult);
        Assert.That(entry.kills, Is.EqualTo(2));
        Assert.That(PlayerPrefs.GetInt(BestKey), Is.EqualTo(2));
    }

    private static FieldInfo LevelField => typeof(LevelManager).GetField("m_levels", m_instanceFlags);

    private void InstallIsolatedLevel()
    {
        m_levelManager = LevelManager.Instance;
        Assert.That(m_levelManager, Is.Not.Null);
        Assert.That(m_levelManager.SelectedLevel, Is.Not.Null);
        m_originalLevels = (List<LevelScriptableObject>)LevelField.GetValue(m_levelManager);
        m_level = Object.Instantiate(m_levelManager.SelectedLevel);
        typeof(LevelScriptableObject).GetField("m_levelId", m_instanceFlags).SetValue(m_level, m_levelId);
        var levels = new List<LevelScriptableObject>(m_originalLevels);
        levels[m_levelManager.SelectedLevelIndex] = m_level;
        LevelField.SetValue(m_levelManager, levels);
    }

    private static void SetRemainingTime(GamePlayController game, float remaining)
    {
        typeof(GamePlayController).GetField("m_remainingTime", m_instanceFlags).SetValue(game, remaining);
    }

    private static void FinishByTimer(GamePlayController game)
    {
        SetRemainingTime(game, 0f);
        game.OnUpdate();
        Assert.That(game.LastRunResult.isWin, Is.True);
    }

    private StoredBoard Board()
    {
        string raw = PlayerPrefs.GetString(BoardKey);
        Assert.That(raw, Is.Not.Empty, "The finalized result must persist under the raw level ID.");
        StoredBoard board = JsonUtility.FromJson<StoredBoard>(raw);
        Assert.That(board.entries, Is.Not.Null);
        return board;
    }

    private string SeedBoard(params Entry[] entries)
    {
        foreach (Entry entry in entries)
        {
            entry.levelId = m_levelId;
            entry.runId = Guid.NewGuid().ToString("N");
        }

        Entry latest = entries.OrderByDescending(entry => entry.completedOrder).First();
        string raw = JsonUtility.ToJson(new StoredBoard
        {
            version = 1,
            nextCompletedOrder = latest.completedOrder + 1,
            lastSubmittedRunId = latest.runId,
            entries = entries
        });
        PlayerPrefs.SetString(BoardKey, raw);
        return raw;
    }

    private static TMP_Text TextReference(SerializedProperty property)
    {
        Assert.That(property, Is.Not.Null, "A Result TMP reference is missing from UILevelComplete.");
        var text = property.objectReferenceValue as TMP_Text;
        Assert.That(text, Is.Not.Null, $"The Result TMP reference '{property.propertyPath}' must be wired.");
        return text;
    }

    private static void AssertRow(TMP_Text row, int rank, int kills)
    {
        Assert.That(row.isActiveAndEnabled, Is.True, $"Rank {rank} must be visible.");
        string text = Regex.Replace(row.text, "<[^>]+>", string.Empty);
        string[] values = Regex.Matches(text, @"\d+").Cast<Match>().Select(match => match.Value).Take(2).ToArray();
        Assert.That(values, Is.EqualTo(new[] { rank.ToString(), kills.ToString() }), row.text);
    }

    private static void AssertEmptyBoard(TMP_Text empty, TMP_Text[] rows)
    {
        Assert.That(empty.isActiveAndEnabled, Is.True);
        Assert.That(string.IsNullOrWhiteSpace(empty.text), Is.False);
        Assert.That(rows.Any(row => row.isActiveAndEnabled), Is.False, "No old or placeholder entries should remain visible.");
    }

    private static IEnumerator CaptureResultAt1080p(string state)
    {
        if (Screen.width != 1920 || Screen.height != 1080)
        {
            TestContext.WriteLine($"Result PNG pending. Set Game View to 1920x1080, current size is {Screen.width}x{Screen.height}.");
            yield break;
        }

        Canvas.ForceUpdateCanvases();
        yield return null;
        string path = $".verification/scope-b/task09-result-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{state}.png";
        ScreenCapture.CaptureScreenshot(path);
        float deadline = Time.realtimeSinceStartup + 10f;
        while ((!File.Exists(path) || new FileInfo(path).Length == 0) && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(File.Exists(path) && new FileInfo(path).Length > 0, Is.True, path);
        TestContext.WriteLine(path);
    }

    private void AssertEntryMatchesResult(Entry entry, GamePlayController.RunResult result)
    {
        Assert.That(Guid.TryParse(entry.runId, out _), Is.True);
        Assert.That(entry.levelId, Is.EqualTo(m_levelId));
        Assert.That(entry.kills, Is.EqualTo(result.score));
        Assert.That(entry.isWin, Is.EqualTo(result.isWin));
        Assert.That(result.songName, Is.EqualTo(m_level.LevelName));
        Assert.That(ResultField("runId").GetValue(result), Is.EqualTo(entry.runId));
        Assert.That(ResultField("levelId").GetValue(result), Is.EqualTo(entry.levelId));
        Assert.That(ResultField("survivedSeconds").GetValue(result), Is.EqualTo(entry.survivedSeconds));
    }

    private static FieldInfo ResultField(string name)
    {
        FieldInfo field = typeof(GamePlayController.RunResult).GetField(name);
        Assert.That(field, Is.Not.Null, $"Task 9 field missing: RunResult.{name}");
        return field;
    }

    [Serializable]
    private sealed class StoredBoard
    {
        public int version;
        public long nextCompletedOrder;
        public string lastSubmittedRunId;
        public Entry[] entries;
    }

    [Serializable]
    private sealed class Entry
    {
        public string runId;
        public string levelId;
        public int kills;
        public bool isWin;
        public float survivedSeconds;
        public long completedOrder;
    }
}
#endif

