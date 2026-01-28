using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Alteruna;
using Alteruna.Scoreboard;
using Alteruna.Trinity;
using TMPro;
using UnityEngine;

public class ScoreBoard : Synchronizable
{
    private static ScoreBoard _instance;
    public static ScoreBoard Instance
    {
        get
        {
            return _instance;
        }
    }

    [SerializeField]
    private ScoreSetup[] _scoreSetups;

    [SerializeField, Tooltip("The prefab to spawn as a new row in the score board")]
    private GameObject _scoreRowPrefab;
    [SerializeField, Tooltip("The parent to spawn new rows under")]
    private Transform _scoreRowParent;

    private List<ScoreBoardRow> _rows = new List<ScoreBoardRow>();
    private List<IScoreObject> _scoreObjects = new List<IScoreObject>();
    [SerializeField] private GameObject winPanel;
    [SerializeField] private TMP_Text winText;
    [SerializeField] private GameObject startGamePanel;
    [SerializeField] private TMP_Text countdownText;
    private List<KeyValuePair<int, ushort>> _serialationQueue = new List<KeyValuePair<int, ushort>>();

    private int _scoreIndexScore;
    private int _scoreIndexKills;
    private int _scoreIndexDeaths;

    private bool _forceSync;
    private bool _gameStarted = false;
    private Coroutine _countdownCoroutine;
    private bool _isWinConditionActive = false;

    private void Awake()
    {
        if (_instance != null && _instance != this)
            Destroy(gameObject);
        else
            _instance = this;

        _scoreObjects.Capacity = _scoreSetups.Length;
        for (var i = 0; i < _scoreSetups.Length; i++)
        {
            _scoreObjects.Add(_scoreSetups[i].Type.TypeToScoreObject(_scoreSetups[i].Name));
            _scoreObjects[i].OnChanged += ScoreObjectChanged;
        }

        _scoreIndexScore = _scoreObjects.GetScoreID<int>("Score");
        _scoreIndexKills = _scoreObjects.GetScoreID<int>("Kills");
        _scoreIndexDeaths = _scoreObjects.GetScoreID<int>("Deaths");
    }

    private void Start()
    {
        Multiplayer.OnRoomJoined.AddListener(OnRoomJoined);
        Multiplayer.OnOtherUserJoined.AddListener(OtherUserJoined);
        Multiplayer.OnOtherUserLeft.AddListener(OtherUserLeft);

        transform.GetChild(0).gameObject.SetActive(false);

        // Ensure panels are hidden initially
        if (startGamePanel != null)
            startGamePanel.SetActive(false);
        if (winPanel != null)
            winPanel.SetActive(false);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            transform.GetChild(0).gameObject.SetActive(true);
        }
        else if (Input.GetKeyUp(KeyCode.Tab))
        {
            transform.GetChild(0).gameObject.SetActive(false);
        }
    }

    public void CheckWinCondition(ushort userID)
    {
        if (!_gameStarted)
        {
            Debug.Log($"Win condition skipped - game not started yet for user {userID}");
            return;
        }

        int kills = _scoreObjects.GetScore<int>("Kills", userID);
        Debug.Log($"Checking win condition for player {userID}: {kills} Kills, GameStarted: {_gameStarted}");

        if (kills >= 1)
        {
            Debug.Log($"WIN CONDITION MET! Player {userID} wins!");
            ShowWinPanel(userID);
        }
    }

    private void ShowWinPanel(ushort winnerID)
    {
        if (winPanel != null)
        {
            _isWinConditionActive = true;
            _gameStarted = false;

            // Stop the game
            

            // Set winner text if available
            if (winText != null)
            {
                User winner = Multiplayer.GetUser(winnerID);
                string winnerName = winner != null ? winner.Name : $"Player {winnerID}";
                winText.text = $"{winnerName} Wins!";
            }

            winPanel.SetActive(true);

            // Start reset countdown
            if (_countdownCoroutine != null)
                StopCoroutine(_countdownCoroutine);
            _countdownCoroutine = StartCoroutine(ResetAfterWin());
        }
    }

    private IEnumerator ResetAfterWin()
    {
        yield return new WaitForSecondsRealtime(3f);

        // Reset the game
        
        _isWinConditionActive = false;

        if (winPanel != null)
            winPanel.SetActive(false);

        // Reset all scores
        foreach (var user in Multiplayer.GetUsers())
        {
            _scoreObjects.SetScore("Kills", user.Index, 0);
            _scoreObjects.SetScore("Deaths", user.Index, 0);
            _scoreObjects.SetScore("Score", user.Index, 0);
        }

        // Force sync the reset
        _forceSync = true;
        Commit();

        Debug.Log("Game reset after win!");
    }

    private void LateUpdate()
    {
        if (_serialationQueue.Count > 0)
        {
            Multiplayer.Sync(this, Reliability.Reliable);
        }
    }

    private void OnRoomJoined(Multiplayer arg0, Room arg1, User arg2)
    {
        AddRow(arg2.Index, arg2.Name);
        CheckStartGameCondition();
    }

    private void OtherUserJoined(Multiplayer multiplayer, User user)
    {
        AddRow(user.Index, user.Name);
        CheckStartGameCondition();
    }

    private void OtherUserLeft(Multiplayer multiplayer, User user)
    {
        RemoveRow(user.Index);
        if (_gameStarted && GetActivePlayerCount() < 2)
        {
            _gameStarted = false;
            Debug.Log("Game paused - waiting for players");
        }
        CheckStartGameCondition();
    }

    private void CheckStartGameCondition()
    {
        int activePlayers = GetActivePlayerCount();
        Debug.Log($"CheckStartGameCondition - Active: {activePlayers}, GameStarted: {_gameStarted}, Coroutine: {_countdownCoroutine != null}");

        // Log all active rows
        foreach (var row in _rows.Where(r => r.gameObject.activeInHierarchy))
        {
            Debug.Log($"Active Row - ID: {row.ID}, Name: {row.Name}");
        }

        if (!_gameStarted && activePlayers >= 2 && _countdownCoroutine == null)
        {
            Debug.Log("Starting game countdown!");
            _countdownCoroutine = StartCoroutine(StartGameCountdown());
        }
        else if (activePlayers < 2 && _countdownCoroutine != null)
        {
            Debug.Log("Stopping countdown - not enough players");
            StopCoroutine(_countdownCoroutine);
            _countdownCoroutine = null;
            if (startGamePanel != null)
                startGamePanel.SetActive(false);
        }
    }

    private int GetActivePlayerCount()
    {
        return _rows.Count(r => r.gameObject.activeInHierarchy);
    }

    private IEnumerator StartGameCountdown()
    {
        if (startGamePanel == null || countdownText == null)
        {
            Debug.LogError("Start game panel or countdown text not assigned!");
            yield break;
        }

        Debug.Log("Starting game countdown...");
        startGamePanel.SetActive(true);

        // Countdown from 3
        for (int i = 3; i > 0; i--)
        {
            countdownText.text = i.ToString();
            yield return new WaitForSecondsRealtime(2f);
        }

        countdownText.text = "GO!";
        yield return new WaitForSecondsRealtime(1f);

        startGamePanel.SetActive(false);
        _gameStarted = true;
        _countdownCoroutine = null;

        Debug.Log("Game Started!");

        // Reset scores when game starts
        foreach (var user in Multiplayer.GetUsers())
        {
            _scoreObjects.SetScore("Kills", user.Index, 0);
            _scoreObjects.SetScore("Deaths", user.Index, 0);
            _scoreObjects.SetScore("Score", user.Index, 0);
        }

        _forceSync = true;
        Commit();
    }

    private void ScoreObjectChanged(int userID, IScoreObject scoreObj)
    {
        Debug.Log($"Score changed - UserID: {userID}, ScoreObj: {scoreObj}");

        if (userID >= 0)
        {
            var row = _rows.FirstOrDefault(r => r.ID == userID);
            if (row == null)
            {
                Debug.LogWarning($"Creating row for user {userID} on demand");
                User user = Multiplayer.GetUser((ushort)userID);
                string userName = user != null ? user.Name : $"Player {userID}";
                row = AddRow((ushort)userID, userName);
            }

            if (row != null)
            {
                row.UpdateScore(scoreObj);
            }
        }
        else // userID == -1 means all values have been changed
        {
            for (int i = 0; i < scoreObj.Size; i++)
            {
                var row = _rows.FirstOrDefault(r => r.ID == (ushort)i);
                if (row == null)
                {
                    User user = Multiplayer.GetUser((ushort)i);
                    string userName = user != null ? user.Name : $"Player {i}";
                    row = AddRow((ushort)i, userName);
                }
                if (row != null)
                {
                    row.UpdateScore(scoreObj);
                }
            }
        }
        SortRows();
    }

    public ScoreBoardRow AddRow(ushort userID, string name)
    {
        // Check if row already exists (even if inactive)
        var existingRow = _rows.FirstOrDefault(r => r.ID == userID);
        if (existingRow != null)
        {
            existingRow.gameObject.SetActive(true);
            bool resetStats = Multiplayer.GetUser(userID) == null;
            existingRow.Initialize(userID, name, resetStats);
            return existingRow;
        }

        // Create new row
        if (_scoreRowPrefab == null)
        {
            Debug.LogError("ScoreRowPrefab is not assigned!");
            return null;
        }

        if (_scoreRowParent == null)
        {
            Debug.LogError("ScoreRowParent is not assigned!");
            return null;
        }

        var newRow = Instantiate(_scoreRowPrefab, _scoreRowParent).GetComponent<ScoreBoardRow>();
        if (newRow == null)
        {
            Debug.LogError("ScoreRowPrefab doesn't have ScoreBoardRow component!");
            return null;
        }

        newRow.gameObject.SetActive(true);
        newRow.Initialize(userID, name);

        // Safely add text references
        if (_scoreIndexScore >= 0 && _scoreIndexScore < _scoreSetups.Length)
            _scoreSetups[_scoreIndexScore].Texts.Add(newRow.scoreText);

        if (_scoreIndexKills >= 0 && _scoreIndexKills < _scoreSetups.Length)
            _scoreSetups[_scoreIndexKills].Texts.Add(newRow.killsText);

        if (_scoreIndexDeaths >= 0 && _scoreIndexDeaths < _scoreSetups.Length)
            _scoreSetups[_scoreIndexDeaths].Texts.Add(newRow.deathsText);

        _rows.Add(newRow);
        return newRow;
    }

    public void RemoveRow(ushort userID)
    {
        // Resets all values in _scoreObjects for userID;
        _scoreObjects.AddUser(userID);

        ScoreBoardRow row = _rows.FirstOrDefault(r => r.ID == userID);
        if (row != null)
        {
            row.gameObject.SetActive(false);

            // Remove text references to prevent errors
            if (_scoreIndexScore >= 0 && _scoreIndexScore < _scoreSetups.Length)
                _scoreSetups[_scoreIndexScore].Texts.Remove(row.scoreText);

            if (_scoreIndexKills >= 0 && _scoreIndexKills < _scoreSetups.Length)
                _scoreSetups[_scoreIndexKills].Texts.Remove(row.killsText);

            if (_scoreIndexDeaths >= 0 && _scoreIndexDeaths < _scoreSetups.Length)
                _scoreSetups[_scoreIndexDeaths].Texts.Remove(row.deathsText);
        }
    }

    public void SortRows()
    {
        var sortedRows = _rows.OrderByDescending(r => r.Score).ThenByDescending(r => r.Kills).ThenBy(r => r.Deaths).ToList();
        for (int i = 0; i < sortedRows.Count; i++)
        {
            sortedRows[i].transform.SetSiblingIndex(i);
        }
    }

    #region Update Stats

    public void AddScore(ushort userID, int amount)
    {
        // Don't allow scoring if game hasn't started
        if (!_gameStarted) return;

        // Ensure row exists before updating score
        if (_rows.FirstOrDefault(r => r.ID == userID) == null)
        {
            User user = Multiplayer.GetUser(userID);
            string userName = user != null ? user.Name : $"Player {userID}";
            AddRow(userID, userName);
        }

        _scoreObjects.AppendScore("Score", userID, amount);
        _serialationQueue.Add(new KeyValuePair<int, ushort>(_scoreIndexScore, userID));
        Commit();
    }

    public void AddKills(ushort userID, int amount = 1)
    {
        // Don't allow killing if game hasn't started
        if (!_gameStarted) return;

        // Ensure row exists before updating kills
        if (_rows.FirstOrDefault(r => r.ID == userID) == null)
        {
            User user = Multiplayer.GetUser(userID);
            string userName = user != null ? user.Name : $"Player {userID}";
            AddRow(userID, userName);
        }

        _scoreObjects.AppendScore("Kills", userID, amount);
        _serialationQueue.Add(new KeyValuePair<int, ushort>(_scoreIndexKills, userID));
        Commit();

        CheckWinCondition(userID);
    }

    public void AddDeaths(ushort userID, int amount = 1)
    {
        // Don't allow deaths if game hasn't started
        if (!_gameStarted) return;

        // Ensure row exists before updating deaths
        if (_rows.FirstOrDefault(r => r.ID == userID) == null)
        {
            User user = Multiplayer.GetUser(userID);
            string userName = user != null ? user.Name : $"Player {userID}";
            AddRow(userID, userName);
        }

        _scoreObjects.AppendScore("Deaths", userID, amount);
        _serialationQueue.Add(new KeyValuePair<int, ushort>(_scoreIndexDeaths, userID));
        Commit();

        CheckWinCondition(userID);
    }

    #endregion

    public override void Serialize(ITransportStreamWriter processor, byte LOD, bool forceSync = false)
    {
        _forceSync = forceSync;
        base.Serialize(processor, LOD, forceSync);
    }

    public override void AssembleData(Writer writer, byte LOD = 100)
    {
        if (_forceSync)
        {
            writer.Write(true);
            _scoreObjects.SerializeValues(writer);
            _forceSync = false;
            return;
        }

        writer.Write(false);

        int l = _serialationQueue.Count;
        writer.Write(l);

        for (int i = 0; i < l; i++)
        {
            writer.Write(_serialationQueue[i].Key);
            writer.Write(_serialationQueue[i].Value);
            _scoreObjects.SerializeValue(writer, _serialationQueue[i].Key, _serialationQueue[i].Value);
        }

        _serialationQueue.Clear();
    }

    public override void DisassembleData(Reader reader, byte LOD = 100)
    {
        try
        {
            bool forceSync = reader.ReadBool();
            if (forceSync)
            {
                _scoreObjects.DeserializeValues(reader);

                foreach (var scoreObj in _scoreObjects)
                {
                    for (int i = 0; i < scoreObj.Size; i++)
                    {
                        var row = _rows.FirstOrDefault(r => r.ID == (ushort)i);
                        if (row == null)
                            row = AddRow((ushort)i, "");
                        row.UpdateScore(scoreObj);
                    }
                }

                return;
            }

            int l = reader.ReadInt();
            for (int i = 0; i < l; i++)
            {
                int scoreID = reader.ReadInt();
                ushort userID = reader.ReadUshort();
                _scoreObjects.DeserializeValue(reader, scoreID, userID);
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Something went wrong with DisassembleData! Error: {e.Message}");
        }
    }

    [Serializable]
    public class ScoreSetup
    {
        public string Name;
        public ScoreType Type;
        [HideInInspector]
        public List<TMP_Text> Texts;
    }
}