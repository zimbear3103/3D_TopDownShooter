using UnityEngine;
using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

[Serializable]
public sealed class LocalScoreEntry
{
    public string runId;
    public string levelId;
    public int kills;
    public bool isWin;
    public float survivedSeconds;
    public long completedOrder;
}

public class UserProfile : PersistenceSingleton<UserProfile>
{
    [Serializable]
    private sealed class LocalScoreBoard
    {
        public int version;
        public long nextCompletedOrder;
        public string lastSubmittedRunId;
        public List<LocalScoreEntry> entries;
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
        if (string.IsNullOrWhiteSpace(levelId) || !IsValidLocalResult(runId, kills, survivedSeconds))
            return false;

        string key = GetLocalScoreKey(levelId);
        LocalScoreBoard board = ReadLocalScoreBoard(key, levelId) ?? new LocalScoreBoard
        {
            version = LocalScoreVersion,
            nextCompletedOrder = 1,
            entries = new List<LocalScoreEntry>()
        };

        if (board.lastSubmittedRunId == runId || board.nextCompletedOrder == long.MaxValue ||
            board.entries.Exists(entry => entry.runId == runId))
            return false;

        board.entries.Add(new LocalScoreEntry
        {
            runId = runId,
            levelId = levelId,
            kills = kills,
            isWin = isWin,
            survivedSeconds = survivedSeconds,
            completedOrder = board.nextCompletedOrder++
        });
        board.lastSubmittedRunId = runId;
        board.entries.Sort(CompareLocalScores);
        if (board.entries.Count > LocalScoreLimit)
            board.entries.RemoveAt(LocalScoreLimit);

        PlayerPrefs.SetString(key, JsonUtility.ToJson(board));
        PlayerPrefs.Save();
        return true;
    }

    public IReadOnlyList<LocalScoreEntry> GetLocalTop5(string levelId)
    {
        if (string.IsNullOrWhiteSpace(levelId))
            return Array.Empty<LocalScoreEntry>();

        LocalScoreBoard board = ReadLocalScoreBoard(GetLocalScoreKey(levelId), levelId);
        return board == null ? Array.Empty<LocalScoreEntry>() : board.entries.AsReadOnly();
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
                entries = new List<LocalScoreEntry>(entries.Count)
            };

            foreach (JToken row in entries)
            {
                if (row is not JObject entry || !TryReadLocalScore(entry, out LocalScoreEntry score))
                    return null;

                board.entries.Add(score);
            }

            return IsValidLocalScoreBoard(board, levelId) ? board : null;
        }
        catch (JsonException)
        {
            return null;
        }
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
            completedOrder = completedOrder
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
