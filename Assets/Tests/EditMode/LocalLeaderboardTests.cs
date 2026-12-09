using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

public class LocalLeaderboardTests
{
    private const string LocalNameKey = "ZombieWar.LocalPlayerName";
    private static readonly DateTime Sunday = new(2026, 12, 6, 23, 59, 0);
    private static readonly DateTime Monday = new(2026, 12, 7, 0, 1, 0);

    private readonly Dictionary<string, string> m_savedBoards = new();
    private GameObject m_profileObject;
    private UserProfile m_profile;
    private string m_levelId;

    [SetUp]
    public void SetUp()
    {
        m_levelId = $"scope_b_task09_edit_{Guid.NewGuid():N}";
        PrepareBoard(m_levelId);
        CreateProfile();
    }

    [TearDown]
    public void TearDown()
    {
        try
        {
            if (m_profileObject != null)
                Object.DestroyImmediate(m_profileObject);
        }
        finally
        {
            foreach (var saved in m_savedBoards)
            {
                if (saved.Value == null)
                    PlayerPrefs.DeleteKey(saved.Key);
                else
                    PlayerPrefs.SetString(saved.Key, saved.Value);
            }

            PlayerPrefs.Save();
            m_savedBoards.Clear();
        }
    }

    [Test]
    public void GetLocalTop5_MissingBoard_ReturnsEmptyWithoutCreatingKey()
    {
        Assert.That(Read(m_levelId), Is.Empty);
        Assert.That(PlayerPrefs.HasKey(BoardKey(m_levelId)), Is.False);
    }

    [Test]
    public void SubmitLocalRun_ZeroKillLoss_PersistsAllFieldsAcrossProfileInstances()
    {
        Assert.That(Submit(m_levelId, "zero", 0, false, 12.5f), Is.True);
        string json = PlayerPrefs.GetString(BoardKey(m_levelId));
        Assert.That(json, Is.Not.Empty);

        Object.DestroyImmediate(m_profileObject);
        CreateProfile();

        object entry = Read(m_levelId).Single();
        Assert.That(Field(entry, "runId"), Is.EqualTo("zero"));
        Assert.That(Field(entry, "levelId"), Is.EqualTo(m_levelId));
        Assert.That(Field(entry, "kills"), Is.EqualTo(0));
        Assert.That(Field(entry, "isWin"), Is.False);
        Assert.That(Field(entry, "survivedSeconds"), Is.EqualTo(12.5f));
        Assert.That(Convert.ToInt64(Field(entry, "completedOrder")), Is.GreaterThanOrEqualTo(0));
        Assert.That(PlayerPrefs.GetString(BoardKey(m_levelId)), Is.EqualTo(json));
    }

    [Test]
    public void SubmitLocalRun_MoreThanFiveRanks_KeepsHighestKillsAndEarliestTies()
    {
        Assert.That(Submit(m_levelId, "early", 12, false, 3f), Is.True);
        Assert.That(Submit(m_levelId, "middle", 5, true, 180f), Is.True);
        Assert.That(Submit(m_levelId, "late", 12, true, 180f), Is.True);
        Assert.That(Submit(m_levelId, "highest", 20, false, 2f), Is.True);
        Assert.That(Submit(m_levelId, "cutoff-early", 4, false, 1f), Is.True);
        Assert.That(RunIds(m_levelId), Is.EqualTo(new[] { "highest", "early", "late", "middle", "cutoff-early" }));

        Assert.That(Submit(m_levelId, "cutoff-late", 4, true, 180f), Is.True);
        Assert.That(Submit(m_levelId, "outside", 0, false, 0f), Is.True);
        object[] entries = Read(m_levelId);
        Assert.That(entries.Select(entry => Field(entry, "runId")),
            Is.EqualTo(new[] { "highest", "early", "late", "middle", "cutoff-early" }));
        Assert.That(entries.Select(entry => Field(entry, "kills")), Is.EqualTo(new[] { 20, 12, 12, 5, 4 }));
        Assert.That(Convert.ToInt64(Field(entries[1], "completedOrder")),
            Is.LessThan(Convert.ToInt64(Field(entries[2], "completedOrder"))));
        Assert.That(PlayerPrefs.GetString(BoardKey(m_levelId)), Does.Not.Contain("cutoff-late"));
    }

    [Test]
    public void SubmitLocalRun_DuplicateRetainedOrMostRecentTrimmedId_DoesNotChangeStorage()
    {
        for (int i = 0; i < 5; i++)
            Assert.That(Submit(m_levelId, $"retained-{i}", 10 + i, false, i), Is.True);

        Assert.That(Submit(m_levelId, "trimmed", 0, false, 0f), Is.True);
        string raw = PlayerPrefs.GetString(BoardKey(m_levelId));
        Assert.That(RunIds(m_levelId), Does.Not.Contain("trimmed"));
        Assert.That(Submit(m_levelId, "trimmed", 999, true, 180f), Is.False);
        Assert.That(Submit(m_levelId, "retained-0", 999, true, 180f), Is.False);
        Assert.That(PlayerPrefs.GetString(BoardKey(m_levelId)), Is.EqualTo(raw));
    }

    [Test]
    public void SubmitLocalRun_TwoRawLevelIds_UsesIndependentBoards()
    {
        string other = $"level_{m_levelId}";
        PrepareBoard(other);

        Assert.That(Submit(m_levelId, "same-run-id", 8, true, 180f), Is.True);
        Assert.That(PlayerPrefs.HasKey(BoardKey(m_levelId)), Is.True);
        Assert.That(Read(other), Is.Empty);
        Assert.That(PlayerPrefs.HasKey(BoardKey(other)), Is.False);

        Assert.That(Submit(other, "same-run-id", 1, false, 2f), Is.True);
        Assert.That(Field(Read(m_levelId).Single(), "kills"), Is.EqualTo(8));
        Assert.That(Field(Read(other).Single(), "kills"), Is.EqualTo(1));
    }

    [TestCase(null, "run", 1, 12f)]
    [TestCase("", "run", 1, 12f)]
    [TestCase(" ", "run", 1, 12f)]
    [TestCase("fixture", null, 1, 12f)]
    [TestCase("fixture", "", 1, 12f)]
    [TestCase("fixture", " ", 1, 12f)]
    [TestCase("fixture", "run", -1, 12f)]
    [TestCase("fixture", "run", 1, -1f)]
    [TestCase("fixture", "run", 1, float.NaN)]
    [TestCase("fixture", "run", 1, float.PositiveInfinity)]
    [TestCase("fixture", "run", 1, float.NegativeInfinity)]
    public void SubmitLocalRun_InvalidInput_RejectsWithoutChangingBoard(string level, string run, int kills, float time)
    {
        string levelId = level == "fixture" ? m_levelId : level;
        string key = BoardKey(levelId);
        bool existed = PlayerPrefs.HasKey(key);
        string raw = existed ? PlayerPrefs.GetString(key) : null;
        if (levelId != m_levelId)
            m_savedBoards.Add(key, raw);

        Assert.That(Submit(levelId, run, kills, false, time), Is.False);
        Assert.That(PlayerPrefs.HasKey(key), Is.EqualTo(existed));
        if (existed)
            Assert.That(PlayerPrefs.GetString(key), Is.EqualTo(raw));
    }

    [TestCase("{invalid")]
    [TestCase("{}")]
    [TestCase("{\"version\":99,\"nextCompletedOrder\":1,\"entries\":[]}")]
    [TestCase("{\"version\":1,\"nextCompletedOrder\":0,\"entries\":[]}")]
    [TestCase("{\"version\":1,\"nextCompletedOrder\":2,\"lastSubmittedRunId\":\"broken\",\"entries\":[{\"runId\":\"broken\",\"levelId\":\"wrong-level\",\"kills\":7,\"completedOrder\":1}]}")]
    public void GetLocalTop5_CorruptBoard_LeavesBytesAndLegacyBestUntilValidSubmit(string raw)
    {
        AssertCorruptBoardCanRecover(raw);
    }

    [TestCase("\"isWin\":false,\"survivedSeconds\":0")]
    [TestCase("\"kills\":0,\"survivedSeconds\":0")]
    [TestCase("\"kills\":0,\"isWin\":false")]
    [TestCase("\"kills\":\"0\",\"isWin\":false,\"survivedSeconds\":0")]
    [TestCase("\"kills\":0,\"isWin\":\"false\",\"survivedSeconds\":0")]
    [TestCase("\"kills\":0,\"isWin\":false,\"survivedSeconds\":\"0\"")]
    public void GetLocalTop5_MissingOrMistypedResultField_LeavesBytesAndRecovers(string resultFields)
    {
        AssertCorruptBoardCanRecover(RawBoardWithResultFields(resultFields));
    }

    [Test]
    public void GetLocalTop5_ExplicitZeroesAndFalse_ReturnsPersistedLoss()
    {
        string key = BoardKey(m_levelId);
        string raw = RawBoardWithResultFields("\"kills\":0,\"isWin\":false,\"survivedSeconds\":0");
        PlayerPrefs.SetString(key, raw);

        object entry = Read(m_levelId).Single();
        Assert.That(Field(entry, "kills"), Is.EqualTo(0));
        Assert.That(Field(entry, "isWin"), Is.False);
        Assert.That(Field(entry, "survivedSeconds"), Is.EqualTo(0f));
        Assert.That(PlayerPrefs.GetString(key), Is.EqualTo(raw));
    }

    [Test]
    public void GetLocalTop5_LegacyRows_RemainInAllTimeWithFallbackName()
    {
        string key = BoardKey(m_levelId);
        string legacyJson = RawBoardWithResultFields("\"kills\":50,\"isWin\":true,\"survivedSeconds\":180");
        PlayerPrefs.SetString(key, legacyJson);

        Assert.That(PeriodRows(m_levelId, "AllTime", Monday).Single().runId, Is.EqualTo("fixture-run"));
        Assert.That(DisplayName(PeriodRows(m_levelId, "AllTime", Monday).Single()), Is.EqualTo("Survivor"));
        Assert.That(PeriodRows(m_levelId, "Today", Monday), Is.Empty);
        Assert.That(PeriodRows(m_levelId, "ThisWeek", Monday), Is.Empty);
        Assert.That(PlayerPrefs.GetString(key), Is.EqualTo(legacyJson));

        Assert.That(SubmitOn(m_levelId, "new", 1, Monday), Is.True);
        Assert.That(RunIds(m_levelId), Is.EqualTo(new[] { "fixture-run", "new" }));
        Assert.That(PeriodRows(m_levelId, "Today", Monday).Select(entry => entry.runId), Is.EqualTo(new[] { "new" }));
    }

    [Test]
    public void GetLocalTop5_DayAndMondayBoundaries_FilterCompletionDates()
    {
        DateTime tuesday = Monday.AddDays(1);
        Assert.That(SubmitOn(m_levelId, "old-week", 50, Sunday), Is.True);
        Assert.That(SubmitOn(m_levelId, "monday-first", 15, Monday), Is.True);
        Assert.That(SubmitOn(m_levelId, "monday-second", 20, Monday), Is.True);
        Assert.That(SubmitOn(m_levelId, "tuesday", 20, tuesday), Is.True);
        Assert.That(SubmitOn(m_levelId, "same-monday", 10, Monday.AddHours(17)), Is.True);

        Assert.That(PeriodRows(m_levelId, "Today", Sunday).Select(entry => entry.runId),
            Is.EqualTo(new[] { "old-week" }));
        Assert.That(PeriodRows(m_levelId, "Today", Monday).Select(entry => entry.runId),
            Is.EqualTo(new[] { "monday-second", "monday-first", "same-monday" }));
        Assert.That(PeriodRows(m_levelId, "Today", tuesday).Select(entry => entry.runId),
            Is.EqualTo(new[] { "tuesday" }));
        Assert.That(PeriodRows(m_levelId, "ThisWeek", tuesday).Select(entry => entry.runId),
            Is.EqualTo(new[] { "monday-second", "tuesday", "monday-first", "same-monday" }));
        Assert.That(PeriodRows(m_levelId, "Today", tuesday.AddDays(1)), Is.Empty);
        Assert.That(PeriodRows(m_levelId, "ThisWeek", Monday.AddDays(7)), Is.Empty);
    }

    [Test]
    public void SubmitLocalRun_PeriodOutsideAllTime_DoesNotLoseMapOrTieOrder()
    {
        string other = $"other_{m_levelId}";
        PrepareBoard(other);
        for (int index = 0; index < 7; index++)
            Assert.That(SubmitOn(m_levelId, $"past-{index}", 50 + index, Sunday), Is.True);
        for (int index = 0; index < 7; index++)
            Assert.That(SubmitOn(m_levelId, $"today-{index}", 10, Monday), Is.True);
        Assert.That(SubmitOn(other, "today-0", 100, Monday), Is.True);

        Assert.That(RunIds(m_levelId), Is.EqualTo(new[] { "past-6", "past-5", "past-4", "past-3", "past-2" }));
        string[] expectedToday = { "today-0", "today-1", "today-2", "today-3", "today-4" };
        Assert.That(PeriodRows(m_levelId, "Today", Monday).Select(entry => entry.runId), Is.EqualTo(expectedToday));
        Assert.That(PeriodRows(m_levelId, "ThisWeek", Monday).Select(entry => entry.runId), Is.EqualTo(expectedToday));
        Assert.That(PeriodRows(other, "Today", Monday).Single().kills, Is.EqualTo(100));
        Assert.That(SubmitOn(m_levelId, "today-0", 999, Monday), Is.False);
    }

    [Test]
    public void SubmitLocalRun_ManyDates_EvictsOldDatedRowsButKeepsAllTime()
    {
        Assert.That(SubmitOn(m_levelId, "original", 100, Monday), Is.True);
        for (int day = 1; day <= 21; day++)
        {
            for (int rank = 0; rank <= 5; rank++)
                Assert.That(SubmitOn(m_levelId, $"day-{day}-run-{rank}", rank, Monday.AddDays(day)), Is.True);
        }

        Assert.That(PeriodRows(m_levelId, "Today", Monday), Is.Empty);
        Assert.That(PeriodRows(m_levelId, "Today", Monday.AddDays(21)).Count, Is.EqualTo(5));
        Assert.That(PeriodRows(m_levelId, "ThisWeek", Monday.AddDays(20)).Count, Is.EqualTo(5));
        Assert.That(RunIds(m_levelId).First(), Is.EqualTo("original"));
        Assert.That(PlayerPrefs.GetString(BoardKey(m_levelId)).Length, Is.LessThan(20_000));
    }

    [Test]
    public void TrySetLocalRunName_ValidName_UpdatesSameRunAcrossPeriodsAndRemembersIt()
    {
        PreparePreference(LocalNameKey);
        Assert.That(ProfileName(), Is.EqualTo("Survivor"));
        Assert.That(SubmitOn(m_levelId, "to-name", 12, Monday), Is.True);
        Assert.That(SubmitOn(m_levelId, "other-run", 11, Monday), Is.True);

        Assert.That(TryName(m_levelId, "to-name", "  <b>Kiến</b>  "), Is.True);

        Object.DestroyImmediate(m_profileObject);
        CreateProfile();
        Assert.That(ProfileName(), Is.EqualTo("<b>Kiến</b>"));
        foreach (string period in new[] { "Today", "ThisWeek", "AllTime" })
        {
            var rows = PeriodRows(m_levelId, period, Monday);
            Assert.That(rows.Select(DisplayName), Is.EqualTo(new[] { "<b>Kiến</b>", "Survivor" }));
            Assert.That(rows.Select(entry => entry.completedOrder), Is.EqualTo(new long[] { 1, 2 }));
        }

        Assert.That(SubmitOn(m_levelId, "later", 13, Monday), Is.True);
        Assert.That(DisplayName(PeriodRows(m_levelId, "Today", Monday).First()), Is.EqualTo("<b>Kiến</b>"));
    }

    [Test]
    public void TrySetLocalRunName_InvalidNameOrMissingRun_LeavesPreferencesUnchanged()
    {
        PreparePreference(LocalNameKey);
        Assert.That(SubmitOn(m_levelId, "present", 12, Monday), Is.True);
        string before = PlayerPrefs.GetString(BoardKey(m_levelId));

        Assert.That(TryName(m_levelId, "present", "   "), Is.False);
        Assert.That(TryName(m_levelId, "present", new string('A', 21)), Is.False);
        Assert.That(TryName(m_levelId, "present", "A" + new string('\u0301', 80)), Is.False);
        Assert.That(TryName(m_levelId, "present", "A\nB"), Is.False);
        Assert.That(TryName(m_levelId, "present", "A\u2028B"), Is.False);
        Assert.That(TryName(m_levelId, "missing", "Rookie"), Is.False);
        Assert.That(PlayerPrefs.GetString(BoardKey(m_levelId)), Is.EqualTo(before));
        Assert.That(PlayerPrefs.HasKey(LocalNameKey), Is.False);
    }

    [Test]
    public void GetLocalTop5_RepeatedPeriodReads_DoNotSubmitOrWrite()
    {
        Assert.That(SubmitOn(m_levelId, "run", 8, Monday), Is.True);
        string before = PlayerPrefs.GetString(BoardKey(m_levelId));

        Assert.That(PeriodRows(m_levelId, "Today", Monday).Single().runId, Is.EqualTo("run"));
        Assert.That(PeriodRows(m_levelId, "ThisWeek", Monday).Single().runId, Is.EqualTo("run"));
        Assert.That(PeriodRows(m_levelId, "Today", Monday).Single().runId, Is.EqualTo("run"));
        Assert.That(PlayerPrefs.GetString(BoardKey(m_levelId)), Is.EqualTo(before));
        Assert.That(SubmitOn(m_levelId, "next", 9, Monday), Is.True);
        Assert.That(PeriodRows(m_levelId, "Today", Monday).First().completedOrder, Is.EqualTo(2));
    }

    private IReadOnlyList<LocalScoreEntry> PeriodRows(string levelId, string period, DateTime localNow)
    {
        return m_profile.GetLocalTop5(levelId, Enum.Parse<LocalLeaderboardPeriod>(period), localNow);
    }

    private bool SubmitOn(string levelId, string runId, int kills, DateTime localCompletion)
    {
        return m_profile.SubmitLocalRun(levelId, runId, kills, false, 10f, localCompletion);
    }

    private bool TryName(string levelId, string runId, string name)
    {
        return m_profile.TrySetLocalRunName(levelId, runId, name);
    }

    private string ProfileName()
    {
        return m_profile.LocalPlayerName;
    }

    private static string DisplayName(LocalScoreEntry entry) => entry.displayName;

    private string RawBoardWithResultFields(string resultFields)
    {
        return "{\"version\":1,\"nextCompletedOrder\":2,\"lastSubmittedRunId\":\"fixture-run\",\"entries\":[" +
            $"{{\"runId\":\"fixture-run\",\"levelId\":\"{m_levelId}\",\"completedOrder\":1,{resultFields}}}" +
            "]}";
    }

    private void AssertCorruptBoardCanRecover(string raw)
    {
        string key = BoardKey(m_levelId);
        string bestKey = $"score_level_{m_levelId}";
        int? previousBest = PlayerPrefs.HasKey(bestKey) ? PlayerPrefs.GetInt(bestKey) : (int?)null;
        try
        {
            PlayerPrefs.SetString(key, raw);
            PlayerPrefs.SetInt(bestKey, 77);

            Assert.That(Read(m_levelId), Is.Empty);
            Assert.That(PlayerPrefs.GetString(key), Is.EqualTo(raw));
            Assert.That(m_profile.GetBestScore($"level_{m_levelId}"), Is.EqualTo(77));
            Assert.That(Submit(m_levelId, "recovered", 2, false, 7f), Is.True);
            Assert.That(RunIds(m_levelId), Is.EqualTo(new[] { "recovered" }));
            Assert.That(PlayerPrefs.GetString(key), Is.Not.EqualTo(raw));
            Assert.That(m_profile.GetBestScore($"level_{m_levelId}"), Is.EqualTo(77));
        }
        finally
        {
            if (previousBest.HasValue)
                PlayerPrefs.SetInt(bestKey, previousBest.Value);
            else
                PlayerPrefs.DeleteKey(bestKey);
        }
    }

    private void CreateProfile()
    {
        m_profileObject = new GameObject("Task09EditModeProfile");
        m_profileObject.SetActive(false);
        m_profile = m_profileObject.AddComponent<UserProfile>();
    }

    private void PrepareBoard(string levelId)
    {
        PreparePreference(BoardKey(levelId));
    }

    private void PreparePreference(string key)
    {
        if (m_savedBoards.ContainsKey(key))
            return;

        bool existed = PlayerPrefs.HasKey(key);
        m_savedBoards.Add(key, existed ? PlayerPrefs.GetString(key) : null);
        if (existed)
            PlayerPrefs.DeleteKey(key);
    }

    // Reflection keeps the red tests compilable while the planned API is absent.
    private object Invoke(string methodName, Type[] parameterTypes, params object[] arguments)
    {
        MethodInfo method = typeof(UserProfile).GetMethod(methodName, parameterTypes);
        Assert.That(method, Is.Not.Null, $"Task 9 API missing: UserProfile.{methodName}");
        return method.Invoke(m_profile, arguments);
    }

    private bool Submit(string levelId, string runId, int kills, bool isWin, float seconds)
    {
        return (bool)Invoke("SubmitLocalRun", new[] { typeof(string), typeof(string), typeof(int), typeof(bool), typeof(float) },
            levelId, runId, kills, isWin, seconds);
    }

    private object[] Read(string levelId)
    {
        object board = Invoke("GetLocalTop5", new[] { typeof(string) }, levelId);
        Assert.That(board, Is.InstanceOf<IEnumerable>());
        return ((IEnumerable)board).Cast<object>().ToArray();
    }

    private string[] RunIds(string levelId) => Read(levelId).Select(entry => (string)Field(entry, "runId")).ToArray();

    private static object Field(object entry, string name)
    {
        FieldInfo field = entry.GetType().GetField(name);
        Assert.That(field, Is.Not.Null, $"LocalScoreEntry.{name} missing");
        return field.GetValue(entry);
    }

    private static string BoardKey(string levelId) => $"ZombieWar.Top5.v1.{levelId}";
}

