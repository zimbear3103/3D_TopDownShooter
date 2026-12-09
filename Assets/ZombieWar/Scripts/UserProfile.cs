using UnityEngine;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public enum LocalLeaderboardPeriod
{
    Today,
    ThisWeek,
    AllTime
}

[Serializable]
public sealed class LocalScoreEntry
{
    public string runId;
    public string levelId;
    public int kills;
    public bool isWin;
    public float survivedSeconds;
    public long completedOrder;
    public string displayName;
    public long completedLocalDayTicks;
}

public class UserProfile : PersistenceSingleton<UserProfile>
{
    [Serializable]
    private sealed class LocalScoreDay
    {
        public long localDayTicks;
        public List<LocalScoreEntry> entries;
    }

    [Serializable]
    private sealed class LocalScoreBoard
    {
        public int version;
        public long nextCompletedOrder;
        public string lastSubmittedRunId;
        public List<LocalScoreEntry> entries;
        public List<LocalScoreDay> days;
    }

    public Action<int> OnLevelChanged;
    public Action<int> OnScoreChanged;
    public Action<int> OnStarsChanged;
    public Action OnFavoriteChanged;

    [Header("Demo Data")]
    [Tooltip("First run only: seed the profile with fake coins/stars/favorite so the Home screen doesn't look empty when presenting")]
    [SerializeField] private bool m_seedFakeData = true;

    private const string k_demoSongName = "Cartoon, Daniel Levi & Jeja - On & On (NCS Release)";
    private const int LocalScoreVersion = 1;
    private const int LocalScoreLimit = 5;
    private const int LocalScoreDayLimit = 14;
    private const int LocalNameLimit = 20;
    private const int LocalNameCodeUnitLimit = 80;
    private const string LocalNameKey = "ZombieWar.LocalPlayerName";
    private const string DefaultLocalName = "Survivor";

    private int m_level;
    private int m_coin;
    private int m_totalStars;

    public int Coin
    {
        get => m_coin;
        set
        {
            if (m_coin != value)
            {
                m_coin = value;
                OnScoreChanged?.Invoke(m_coin);
            }
        }
    }

    public int Level
    {
        get => m_level;
        set
        {
            if (m_level != value)
            {
                m_level = value;
                OnLevelChanged?.Invoke(m_level);
            }
        }
    }

    public int TotalStars
    {
        get => m_totalStars;
        private set
        {
            if (m_totalStars != value)
            {
                m_totalStars = value;
                OnStarsChanged?.Invoke(m_totalStars);
            }
        }
    }

    public bool OnMusic { set; get; } = true;
    public bool OnSFX { set; get; } = true;
    public bool OnVibration { set; get; } = true;

    public bool IsInitialized { set; get; } = false;
    public string LocalPlayerName => ReadLocalName(PlayerPrefs.GetString(LocalNameKey, string.Empty));

    private void Start()
    {
        Debug.Log("[UserProfile] called Start");
        LoadGameData();
        IsInitialized = true;
    }

    public void SaveGameData()
    {
        PlayerPrefs.SetInt("UserCoin", Coin);
        PlayerPrefs.SetInt("UserLevel", Level);
        PlayerPrefs.SetInt("UserStars", TotalStars);

        PlayerPrefs.SetInt("UserOnMusic", OnMusic ? 1 : 0);
        PlayerPrefs.SetInt("UserOnSFX", OnSFX ? 1 : 0);
    }

    public void LoadGameData()
    {
        Debug.Log("[UserProfile] called LoadGameData");

        if (m_seedFakeData && PlayerPrefs.GetInt("UserDataSeeded", 0) == 0)
            SeedFakeData();

        Coin = PlayerPrefs.GetInt("UserCoin", 0);
        Level = PlayerPrefs.GetInt("UserLevel", 0);
        TotalStars = PlayerPrefs.GetInt("UserStars", 0);

        OnMusic = PlayerPrefs.GetInt("UserOnMusic", 1) == 1;
        OnSFX = PlayerPrefs.GetInt("UserOnSFX", 1) == 1;
        OnVibration = PlayerPrefs.GetInt("UserOnVibration", 1) == 1;
    }

    #region Stars
    public int GetSongStars(string songName)
    {
        return PlayerPrefs.GetInt($"stars_{songName}", 0);
    }

    // Keeps the best record per song. Returns true when the record improved.
    public bool SubmitSongStars(string songName, int stars)
    {
        int best = GetSongStars(songName);
        if (stars <= best)
            return false;

        PlayerPrefs.SetInt($"stars_{songName}", stars);
        TotalStars += stars - best;
        PlayerPrefs.SetInt("UserStars", TotalStars);
        PlayerPrefs.Save();
        return true;
    }
    #endregion //Stars

    #region Score
    public int GetBestScore(string songName)
    {
        return PlayerPrefs.GetInt($"score_{songName}", 0);
    }

    // Keeps the best score per song. Returns true when the record improved.
    public bool SubmitSongScore(string songName, int score)
    {
        if (score <= GetBestScore(songName))
            return false;

        PlayerPrefs.SetInt($"score_{songName}", score);
        PlayerPrefs.Save();
        return true;
    }

    // Returns true when a run is accepted, even if its score does not place in the Top 5.
    public bool SubmitLocalRun(string levelId, string runId, int kills, bool isWin, float survivedSeconds)
    {
        return SubmitLocalRun(levelId, runId, kills, isWin, survivedSeconds, DateTime.Now);
    }

    internal bool SubmitLocalRun(string levelId, string runId, int kills, bool isWin, float survivedSeconds, DateTime localCompletion)
    {
        if (string.IsNullOrWhiteSpace(levelId) || !IsValidLocalResult(runId, kills, survivedSeconds))
            return false;

        string key = GetLocalScoreKey(levelId);
        LocalScoreBoard board = ReadLocalScoreBoard(key, levelId) ?? new LocalScoreBoard
        {
            version = LocalScoreVersion,
            nextCompletedOrder = 1,
            entries = new List<LocalScoreEntry>(),
            days = new List<LocalScoreDay>()
        };

        if (board.lastSubmittedRunId == runId || board.nextCompletedOrder == long.MaxValue ||
            board.entries.Exists(entry => entry.runId == runId) ||
            board.days.Exists(day => day.entries.Exists(entry => entry.runId == runId)))
            return false;

        long localDayTicks = localCompletion.Date.Ticks;
        var entry = new LocalScoreEntry
        {
            runId = runId,
            levelId = levelId,
            kills = kills,
            isWin = isWin,
            survivedSeconds = survivedSeconds,
            completedOrder = board.nextCompletedOrder++,
            displayName = LocalPlayerName,
            completedLocalDayTicks = localDayTicks
        };
        board.lastSubmittedRunId = runId;
        AddLocalScore(board.entries, entry);
        AddDatedLocalScore(board.days, entry);

        PlayerPrefs.SetString(key, JsonUtility.ToJson(board));
        PlayerPrefs.Save();
        return true;
    }

    public IReadOnlyList<LocalScoreEntry> GetLocalTop5(string levelId)
    {
        return GetLocalTop5(levelId, LocalLeaderboardPeriod.AllTime);
    }

    public IReadOnlyList<LocalScoreEntry> GetLocalTop5(string levelId, LocalLeaderboardPeriod period)
    {
        return GetLocalTop5(levelId, period, DateTime.Now);
    }

    internal IReadOnlyList<LocalScoreEntry> GetLocalTop5(string levelId, LocalLeaderboardPeriod period, DateTime localNow)
    {
        if (string.IsNullOrWhiteSpace(levelId))
            return Array.Empty<LocalScoreEntry>();

        LocalScoreBoard board = ReadLocalScoreBoard(GetLocalScoreKey(levelId), levelId);
        if (board == null)
            return Array.Empty<LocalScoreEntry>();
        if (period == LocalLeaderboardPeriod.AllTime)
            return board.entries.AsReadOnly();
        if (period != LocalLeaderboardPeriod.Today && period != LocalLeaderboardPeriod.ThisWeek)
            return Array.Empty<LocalScoreEntry>();

        long today = localNow.Date.Ticks;
        int daysSinceMonday = ((int)localNow.DayOfWeek + 6) % 7;
        long start = period == LocalLeaderboardPeriod.Today
            ? today
            : Math.Max(0L, today - daysSinceMonday * TimeSpan.TicksPerDay);
        var ranked = new List<LocalScoreEntry>();
        foreach (LocalScoreDay day in board.days)
        {
            if (day.localDayTicks >= start && day.localDayTicks <= today)
                ranked.AddRange(day.entries);
        }

        ranked.Sort(CompareLocalScores);
        if (ranked.Count > LocalScoreLimit)
            ranked.RemoveRange(LocalScoreLimit, ranked.Count - LocalScoreLimit);
        return ranked.AsReadOnly();
    }

    public bool TrySetLocalRunName(string levelId, string runId, string displayName)
    {
        if (string.IsNullOrWhiteSpace(levelId) || string.IsNullOrWhiteSpace(runId) ||
            !TryNormalizeLocalName(displayName, out string normalizedName))
            return false;

        string key = GetLocalScoreKey(levelId);
        LocalScoreBoard board = ReadLocalScoreBoard(key, levelId);
        if (board == null)
            return false;

        bool found = TryRenameLocalScore(board.entries, runId, normalizedName);
        foreach (LocalScoreDay day in board.days)
            found |= TryRenameLocalScore(day.entries, runId, normalizedName);
        if (!found)
            return false;

        PlayerPrefs.SetString(key, JsonUtility.ToJson(board));
        PlayerPrefs.SetString(LocalNameKey, normalizedName);
        PlayerPrefs.Save();
        return true;
    }

    private static bool TryRenameLocalScore(List<LocalScoreEntry> entries, string runId, string name)
    {
        LocalScoreEntry entry = entries.Find(score => score.runId == runId);
        if (entry == null)
            return false;

        entry.displayName = name;
        return true;
    }

    private static string ReadLocalName(string name)
    {
        return TryNormalizeLocalName(name, out string normalizedName) ? normalizedName : DefaultLocalName;
    }

    private static bool TryNormalizeLocalName(string name, out string normalizedName)
    {
        normalizedName = name?.Trim();
        if (string.IsNullOrEmpty(normalizedName) || normalizedName.Length > LocalNameCodeUnitLimit)
            return false;
        foreach (char character in normalizedName)
        {
            if (char.IsControl(character) || character is '\u2028' or '\u2029')
                return false;
        }

        return new StringInfo(normalizedName).LengthInTextElements <= LocalNameLimit;
    }

    private static void AddLocalScore(List<LocalScoreEntry> entries, LocalScoreEntry entry)
    {
        entries.Add(entry);
        entries.Sort(CompareLocalScores);
        if (entries.Count > LocalScoreLimit)
            entries.RemoveAt(LocalScoreLimit);
    }

    private static void AddDatedLocalScore(List<LocalScoreDay> days, LocalScoreEntry entry)
    {
        LocalScoreDay day = days.Find(scoreDay => scoreDay.localDayTicks == entry.completedLocalDayTicks);
        if (day == null)
        {
            day = new LocalScoreDay
            {
                localDayTicks = entry.completedLocalDayTicks,
                entries = new List<LocalScoreEntry>()
            };
            days.Add(day);
            days.Sort((left, right) => right.localDayTicks.CompareTo(left.localDayTicks));
            if (days.Count > LocalScoreDayLimit)
                days.RemoveAt(LocalScoreDayLimit);
        }

        // Every weekly Top 5 score must also be in its own day's Top 5.
        AddLocalScore(day.entries, entry);
    }

    private static string GetLocalScoreKey(string levelId) => $"ZombieWar.Top5.v{LocalScoreVersion}.{levelId}";

    private static LocalScoreBoard ReadLocalScoreBoard(string key, string levelId)
    {
        string raw = PlayerPrefs.GetString(key, string.Empty);
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        try
        {
            using var reader = new JsonTextReader(new StringReader(raw))
            {
                DateParseHandling = DateParseHandling.None,
                MaxDepth = 8
            };
            JObject data = JObject.Load(reader, new JsonLoadSettings
            {
                DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
            });
            if (reader.Read() ||
                data["version"] is not JValue { Value: long version } || version != LocalScoreVersion ||
                data["nextCompletedOrder"] is not JValue { Value: long nextCompletedOrder } ||
                data["lastSubmittedRunId"]?.Type != JTokenType.String ||
                data["entries"] is not JArray entries || entries.Count > LocalScoreLimit)
                return null;

            var board = new LocalScoreBoard
            {
                version = LocalScoreVersion,
                nextCompletedOrder = nextCompletedOrder,
                lastSubmittedRunId = (string)data["lastSubmittedRunId"],
                entries = new List<LocalScoreEntry>(entries.Count),
                days = new List<LocalScoreDay>()
            };

            foreach (JToken row in entries)
            {
                if (row is not JObject entry || !TryReadLocalScore(entry, out LocalScoreEntry score))
                    return null;

                board.entries.Add(score);
            }

            if (!IsValidLocalScoreBoard(board, levelId))
                return null;

            if (data["days"] is JArray days)
                ReadLocalScoreDays(days, board, levelId);

            return board;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static void ReadLocalScoreDays(JArray data, LocalScoreBoard board, string levelId)
    {
        if (data.Count > LocalScoreDayLimit)
            return;

        long previousDay = long.MaxValue;
        var runIds = new HashSet<string>();
        var completionOrders = new HashSet<long>();
        var days = new List<LocalScoreDay>(data.Count);
        foreach (JToken node in data)
        {
            if (node is not JObject day || day["localDayTicks"] is not JValue { Value: long date } ||
                !IsLocalDay(date) || date >= previousDay || day["entries"] is not JArray entries ||
                entries.Count < 1 || entries.Count > LocalScoreLimit)
                return;

            var localScores = new List<LocalScoreEntry>(entries.Count);
            LocalScoreEntry previousEntry = null;
            foreach (JToken row in entries)
            {
                if (row is not JObject entry || !TryReadLocalScore(entry, out LocalScoreEntry score) ||
                    score.levelId != levelId || score.completedLocalDayTicks != date ||
                    string.IsNullOrWhiteSpace(score.runId) ||
                    score.completedOrder < 1 || score.completedOrder >= board.nextCompletedOrder ||
                    !runIds.Add(score.runId) || !completionOrders.Add(score.completedOrder) ||
                    (previousEntry != null && CompareLocalScores(previousEntry, score) > 0))
                    return;

                localScores.Add(score);
                previousEntry = score;
            }

            previousDay = date;
            days.Add(new LocalScoreDay { localDayTicks = date, entries = localScores });
        }

        board.days = days;
    }

    private static bool IsLocalDay(long ticks)
    {
        return ticks >= 0 && ticks <= DateTime.MaxValue.Date.Ticks && ticks % TimeSpan.TicksPerDay == 0;
    }

    private static bool TryReadLocalScore(JObject data, out LocalScoreEntry score)
    {
        score = null;
        if (data["runId"]?.Type != JTokenType.String ||
            data["levelId"]?.Type != JTokenType.String ||
            data["kills"] is not JValue { Value: long kills } || kills < 0 || kills > int.MaxValue ||
            data["isWin"]?.Type != JTokenType.Boolean ||
            data["survivedSeconds"] is not JValue time || (time.Value is not long && time.Value is not double) ||
            data["completedOrder"] is not JValue { Value: long completedOrder })
            return false;

        double persistedSeconds = (double)time;
        float survivedSeconds = (float)persistedSeconds;
        if (persistedSeconds < 0 || float.IsNaN(survivedSeconds) || float.IsInfinity(survivedSeconds))
            return false;

        score = new LocalScoreEntry
        {
            runId = (string)data["runId"],
            levelId = (string)data["levelId"],
            kills = (int)kills,
            isWin = (bool)data["isWin"],
            survivedSeconds = survivedSeconds,
            completedOrder = completedOrder,
            displayName = ReadLocalName(data["displayName"]?.Type == JTokenType.String ? (string)data["displayName"] : null),
            completedLocalDayTicks = data["completedLocalDayTicks"] is JValue { Value: long ticks } && IsLocalDay(ticks) ? ticks : 0
        };
        return true;
    }

    private static bool IsValidLocalScoreBoard(LocalScoreBoard board, string levelId)
    {
        if (board == null || board.version != LocalScoreVersion || board.nextCompletedOrder < 2 ||
            string.IsNullOrWhiteSpace(board.lastSubmittedRunId) || board.entries == null ||
            board.entries.Count != Math.Min(LocalScoreLimit, board.nextCompletedOrder - 1))
            return false;

        var runIds = new HashSet<string>();
        var completionOrders = new HashSet<long>();
        long lastOrder = board.nextCompletedOrder - 1;
        LocalScoreEntry previous = null;
        foreach (LocalScoreEntry entry in board.entries)
        {
            if (entry == null || entry.levelId != levelId ||
                !IsValidLocalResult(entry.runId, entry.kills, entry.survivedSeconds) ||
                entry.completedOrder < 1 || entry.completedOrder > lastOrder ||
                !runIds.Add(entry.runId) || !completionOrders.Add(entry.completedOrder) ||
                (entry.runId == board.lastSubmittedRunId) != (entry.completedOrder == lastOrder) ||
                (previous != null && CompareLocalScores(previous, entry) > 0))
                return false;

            previous = entry;
        }

        return true;
    }

    private static bool IsValidLocalResult(string runId, int kills, float survivedSeconds)
    {
        return !string.IsNullOrWhiteSpace(runId) && kills >= 0 && survivedSeconds >= 0f &&
            !float.IsInfinity(survivedSeconds);
    }

    private static int CompareLocalScores(LocalScoreEntry left, LocalScoreEntry right)
    {
        int kills = right.kills.CompareTo(left.kills);
        return kills != 0 ? kills : left.completedOrder.CompareTo(right.completedOrder);
    }
    #endregion //Score

    #region Favorite
    public bool IsFavorite(string songName)
    {
        return PlayerPrefs.GetInt($"fav_{songName}", 0) == 1;
    }

    public void SetFavorite(string songName, bool isFavorite)
    {
        PlayerPrefs.SetInt($"fav_{songName}", isFavorite ? 1 : 0);
        PlayerPrefs.Save();
        OnFavoriteChanged?.Invoke();
    }
    #endregion //Favorite

    private void SeedFakeData()
    {
        PlayerPrefs.SetInt("UserDataSeeded", 1);
        PlayerPrefs.SetInt("UserCoin", 750);
        PlayerPrefs.SetInt("UserStars", 2);
        PlayerPrefs.SetInt($"stars_{k_demoSongName}", 2);
        PlayerPrefs.SetInt($"fav_{k_demoSongName}", 1);
        PlayerPrefs.Save();
        Debug.Log("[UserProfile] Seeded fake demo data");
    }

    public void SaveOnMusicGame(bool isOn)
    {
        OnMusic = isOn;
        PlayerPrefs.SetInt("UserOnMusic", OnMusic ? 1 : 0);
    }

    public void SaveOnSFXGame(bool isOn)
    {
        OnSFX = isOn;
        PlayerPrefs.SetInt("UserOnSFX", OnSFX ? 1 : 0);
    }

    public void SaveOnVibrationGame(bool isOn)
    {
        OnVibration = isOn;
        PlayerPrefs.SetInt("UserOnVibration", OnVibration ? 1 : 0);
    }
}
