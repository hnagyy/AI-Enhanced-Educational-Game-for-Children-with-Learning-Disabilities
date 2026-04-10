using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.IO;
using System;

public class APD2 : MonoBehaviour
{
    [Header("Question Pool")]
    public AudioQuestion[] questions;

    [Header("Level Info")]
    public int levelNumber = 2;

    [Header("Audio")]
    public AudioSource audioSource;
    [Range(0.5f, 1.0f)] public float slowPitch = 0.75f;

    [Header("Input")]
    public InputField answerInput;
    public Button submitButton;

    [Header("Audio Buttons")]
    public Button playButton;
    public Button slowButton;

    [Header("Correct Popup")]
    public GameObject correctPopup;
    public Button nextButtonCorrect;

    [Header("Incorrect Popup")]
    public GameObject incorrectPopup;
    public Text correctWordText;
    public Button nextButtonIncorrect;

    [Header("Almost There Popup")]
    public GameObject almostTherePopup;
    public Text almostThereWordText;
    public Button almostThereNextButton;

    [Header("Decision Popup (RL Controlled)")]
    public GameObject decisionPopup;
    public Text decisionText;
    public Button decisionNextButton;
    public Button decisionNextLevelButton;

    [Header("RL Integration")]
    public string qTableFileName = "qtable.json";
    public bool logDecisionDetails = true;
    public string nextLevelSceneName = "";

    [Header("Optional UI")]
    public Text statsText;

    [Header("Game Length")]
    public int firstGameQuestions = 20;
    public int nextGamesQuestions = 10;

    [Header("JSON File Names")]
    public string rawJsonFileName = "APD2_AllRounds.json";
    public string averagesJsonFileName = "APD2_BlockAverages.json";

    private int wins = 0;
    private int losses = 0;

    private AudioQuestion current;

    private int questionsCompletedThisGame = 0;
    private int currentGameQuestionLimit = 20;
    private int gameNumber = 1;

    private int overallQuestionCounter = 0;

    private HashSet<int> usedQuestionIndices = new HashSet<int>();
    private bool waitingForDecision = false;
    private bool pendingAdvanceDecision = false;

    private float attemptStartTime;
    private int roundNormalAudioClicks = 0;
    private int roundSlowAudioClicks = 0;

    private string rawJsonPath;
    private string averagesJsonPath;

    private const int MAX_STORED_ROUNDS = 20;
    private const int BLOCK_SIZE = 10;

    [System.Serializable]
    private class RoundRecord
    {
        public int level;
        public int gameNumber;
        public int overallQuestionNumber;
        public int roundNumber;
        public string questionID;

        public float timeSeconds;
        public int mistakes;
        public int normalAudioClicks;
        public int slowAudioClicks;
        public bool winThisRound;
    }

    [System.Serializable]
    private class RoundsWrapper
    {
        public List<RoundRecord> rounds = new List<RoundRecord>();
    }

    [System.Serializable]
    private class BlockAvg
    {
        public int index;
        public int level;
        public float avgMistakes;
        public float avgAudioClicks;
        public float avgHints;
    }

    [System.Serializable]
    private class BlocksQueueWrapper
    {
        public BlockAvg previous;
        public BlockAvg current;
    }

    private RoundsWrapper allRoundsData = new RoundsWrapper();
    private BlocksQueueWrapper blocksQueue = new BlocksQueueWrapper();

    void Start()
    {
        rawJsonPath = Path.Combine(Application.persistentDataPath, rawJsonFileName);
        averagesJsonPath = Path.Combine(Application.persistentDataPath, averagesJsonFileName);

        LoadRawJson();
        LoadAveragesJson();

        if (playButton != null) playButton.onClick.AddListener(PlayNormal);
        if (slowButton != null) slowButton.onClick.AddListener(PlaySlow);
        if (submitButton != null) submitButton.onClick.AddListener(OnSubmit);

        if (nextButtonCorrect != null) nextButtonCorrect.onClick.AddListener(NextRound);
        if (nextButtonIncorrect != null) nextButtonIncorrect.onClick.AddListener(NextRound);
        if (almostThereNextButton != null) almostThereNextButton.onClick.AddListener(NextRound);

        if (decisionNextButton != null) decisionNextButton.onClick.AddListener(ConfirmRedoLevel);
        if (decisionNextLevelButton != null) decisionNextLevelButton.onClick.AddListener(ConfirmNextLevel);

        if (correctPopup != null) correctPopup.SetActive(false);
        if (incorrectPopup != null) incorrectPopup.SetActive(false);
        if (almostTherePopup != null) almostTherePopup.SetActive(false);
        if (decisionPopup != null) decisionPopup.SetActive(false);

        if (decisionNextButton != null) decisionNextButton.gameObject.SetActive(false);
        if (decisionNextLevelButton != null) decisionNextLevelButton.gameObject.SetActive(false);

        Debug.Log("Persistent Data Path: " + Application.persistentDataPath);
        Debug.Log("APD2 Raw JSON Path: " + rawJsonPath);
        Debug.Log("APD2 Averages JSON Path: " + averagesJsonPath);

        StartNewGame(true);
    }

    void StartNewGame(bool isFirstGame)
    {
        questionsCompletedThisGame = 0;
        usedQuestionIndices.Clear();
        waitingForDecision = false;
        pendingAdvanceDecision = false;

        if (decisionPopup != null) decisionPopup.SetActive(false);
        if (decisionNextButton != null) decisionNextButton.gameObject.SetActive(false);
        if (decisionNextLevelButton != null) decisionNextLevelButton.gameObject.SetActive(false);

        currentGameQuestionLimit = isFirstGame ? firstGameQuestions : nextGamesQuestions;

        if (questions != null && questions.Length < currentGameQuestionLimit)
        {
            Debug.LogWarning("Question pool has fewer questions than this game requires. Questions may repeat because the pool is too small.");
        }

        PrepareNewRound();
        UpdateStatsUI();
    }

    void PrepareNewRound()
    {
        if (waitingForDecision) return;
        if (questions == null || questions.Length == 0) return;

        if (answerInput != null)
        {
            answerInput.text = "";
            answerInput.ActivateInputField();
        }

        int idx = PickUnusedQuestionIndex();
        current = questions[idx];

        if (correctPopup != null) correctPopup.SetActive(false);
        if (incorrectPopup != null) incorrectPopup.SetActive(false);
        if (almostTherePopup != null) almostTherePopup.SetActive(false);

        roundNormalAudioClicks = 0;
        roundSlowAudioClicks = 0;
        attemptStartTime = Time.time;

        UpdateStatsUI();
    }

    int PickUnusedQuestionIndex()
    {
        if (questions == null || questions.Length == 0)
            return 0;

        if (usedQuestionIndices.Count >= questions.Length)
        {
            Debug.LogWarning("All available questions in the pool were already used in this game. Restarting question pool for this game.");
            usedQuestionIndices.Clear();
        }

        int idx;
        do
        {
            idx = UnityEngine.Random.Range(0, questions.Length);
        }
        while (usedQuestionIndices.Contains(idx));

        usedQuestionIndices.Add(idx);
        return idx;
    }

    void OnSubmit()
    {
        if (waitingForDecision || current == null) return;

        string correctRaw = current.id;
        string correct = Normalize(correctRaw);
        string typed = Normalize(answerInput != null ? answerInput.text : "");

        int distExact = Levenshtein(typed, correct);

        string typedP = PhonicsNormalize(typed);
        string correctP = PhonicsNormalize(correct);
        int distPhonics = Levenshtein(typedP, correctP);

        questionsCompletedThisGame++;
        overallQuestionCounter++;

        if (correctPopup != null) correctPopup.SetActive(false);
        if (incorrectPopup != null) incorrectPopup.SetActive(false);
        if (almostTherePopup != null) almostTherePopup.SetActive(false);

        float roundTime = Time.time - attemptStartTime;

        bool winThisRound = false;
        int mistakes = 0;

        if (distExact == 0)
        {
            wins++;
            winThisRound = true;
            mistakes = 0;

            if (correctPopup != null)
                correctPopup.SetActive(true);
        }
        else if (distExact == 1 || distPhonics == 0)
        {
            losses++;
            winThisRound = false;
            mistakes = 1;

            if (almostThereWordText != null)
                almostThereWordText.text = "Almost there!\nCorrect word:\n" + correctRaw;

            if (almostTherePopup != null)
                almostTherePopup.SetActive(true);
        }
        else
        {
            losses++;
            winThisRound = false;
            mistakes = 1;

            if (correctWordText != null)
                correctWordText.text = "Correct word:\n" + correctRaw;

            if (incorrectPopup != null)
                incorrectPopup.SetActive(true);
        }

        SaveRoundRecord(winThisRound, mistakes, roundTime, correctRaw);
        UpdateStatsUI();

        if (questionsCompletedThisGame >= currentGameQuestionLimit)
            ShowDecisionPopup();
    }

    void NextRound()
    {
        if (waitingForDecision) return;

        if (questionsCompletedThisGame >= currentGameQuestionLimit)
        {
            ShowDecisionPopup();
            return;
        }

        PrepareNewRound();
    }

    void ShowDecisionPopup()
    {
        waitingForDecision = true;

        if (audioSource != null)
            audioSource.Stop();

        if (correctPopup != null) correctPopup.SetActive(false);
        if (incorrectPopup != null) incorrectPopup.SetActive(false);
        if (almostTherePopup != null) almostTherePopup.SetActive(false);

        if (decisionPopup != null)
            decisionPopup.SetActive(true);

        if (decisionNextButton != null)
            decisionNextButton.gameObject.SetActive(false);

        if (decisionNextLevelButton != null)
            decisionNextLevelButton.gameObject.SetActive(false);

        if (decisionText != null)
        {
            decisionText.text =
                "Game " + gameNumber + " complete (" + currentGameQuestionLimit + " questions).\n" +
                "The system is evaluating the child's performance...";
        }

        RunRLDecision();
    }

    void RunRLDecision()
    {
        RLManager_Game3 manager = RLManager_Game3.Instance;

        if (manager == null)
        {
            pendingAdvanceDecision = false;

            if (decisionText != null)
                decisionText.text = "RL manager not found. Staying on same level.";

            ShowDecisionButtons();
            return;
        }

        RLManager_Game3.RLDecisionResult result =
            manager.ProcessLatestBlockFromJson(averagesJsonPath, levelNumber);

        pendingAdvanceDecision = result.allowNextLevel;

        if (decisionText != null)
            decisionText.text = result.reason;

        if (logDecisionDetails)
        {
            Debug.Log("[APD2] RL manager result: " + result.reason);
        }

        ShowDecisionButtons();
    }

    void ShowDecisionButtons()
    {
        if (pendingAdvanceDecision)
        {
            if (decisionNextButton != null)
                decisionNextButton.gameObject.SetActive(false);

            if (decisionNextLevelButton != null)
                decisionNextLevelButton.gameObject.SetActive(true);
        }
        else
        {
            if (decisionNextLevelButton != null)
                decisionNextLevelButton.gameObject.SetActive(false);

            if (decisionNextButton != null)
                decisionNextButton.gameObject.SetActive(true);
        }
    }

    public void ConfirmRedoLevel()
    {
        if (!waitingForDecision) return;
        ApplyRLDecision(false);
    }

    public void ConfirmNextLevel()
    {
        if (!waitingForDecision) return;
        ApplyRLDecision(true);
    }

    public void ApplyRLDecision(bool advance)
    {
        if (decisionPopup != null)
            decisionPopup.SetActive(false);

        if (decisionNextButton != null)
            decisionNextButton.gameObject.SetActive(false);

        if (decisionNextLevelButton != null)
            decisionNextLevelButton.gameObject.SetActive(false);

        waitingForDecision = false;

        if (advance)
        {
            Debug.Log("RL decision: Advance to next level");

            if (!string.IsNullOrEmpty(nextLevelSceneName))
            {
                SceneManager.LoadScene(nextLevelSceneName);
                return;
            }

            gameNumber++;
            StartNewGame(false);
        }
        else
        {
            Debug.Log("RL decision: Repeat same level");
            gameNumber++;
            StartNewGame(false);
        }
    }

    void PlayNormal()
    {
        if (waitingForDecision || current == null) return;

        roundNormalAudioClicks++;
        Play(current.audioClip, 1f);
    }

    void PlaySlow()
    {
        if (waitingForDecision || current == null) return;

        roundSlowAudioClicks++;
        Play(current.audioClip, slowPitch);
    }

    void Play(AudioClip clip, float pitch)
    {
        if (clip == null || audioSource == null) return;

        audioSource.Stop();
        audioSource.pitch = pitch;
        audioSource.clip = clip;
        audioSource.Play();
    }

    void UpdateStatsUI()
    {
        if (statsText == null) return;

        statsText.text =
            "Game: " + gameNumber + "\n" +
            "Wins: " + wins + "\n" +
            "Losses: " + losses + "\n" +
            "Question: " + questionsCompletedThisGame + " / " + currentGameQuestionLimit;
    }

    void SaveRoundRecord(bool winThisRound, int mistakes, float roundTime, string questionID)
    {
        RoundRecord newRecord = new RoundRecord();

        newRecord.level = levelNumber;
        newRecord.gameNumber = gameNumber;
        newRecord.overallQuestionNumber = overallQuestionCounter;
        newRecord.roundNumber = questionsCompletedThisGame;
        newRecord.questionID = questionID;

        newRecord.timeSeconds = roundTime;
        newRecord.mistakes = mistakes;
        newRecord.normalAudioClicks = roundNormalAudioClicks;
        newRecord.slowAudioClicks = roundSlowAudioClicks;
        newRecord.winThisRound = winThisRound;

        allRoundsData.rounds.Add(newRecord);

        while (allRoundsData.rounds.Count > MAX_STORED_ROUNDS)
        {
            allRoundsData.rounds.RemoveAt(0);
        }

        SaveRawJson();
        RebuildAveragesFromLatest20();
    }

    void RebuildAveragesFromLatest20()
    {
        if (allRoundsData == null || allRoundsData.rounds == null)
        {
            blocksQueue = new BlocksQueueWrapper();
            SaveAveragesJson();
            return;
        }

        int count = allRoundsData.rounds.Count;

        if (count < BLOCK_SIZE)
        {
            blocksQueue.previous = null;
            blocksQueue.current = ComputeAverageBlock(0, count, 1);
            SaveAveragesJson();
            return;
        }

        if (count < MAX_STORED_ROUNDS)
        {
            blocksQueue.previous = null;
            blocksQueue.current = ComputeAverageBlock(count - BLOCK_SIZE, BLOCK_SIZE, 1);
            SaveAveragesJson();
            return;
        }

        blocksQueue.previous = ComputeAverageBlock(0, 10, 1);
        blocksQueue.current = ComputeAverageBlock(10, 10, 2);
        SaveAveragesJson();
    }

    BlockAvg ComputeAverageBlock(int startIndex, int count, int blockIndex)
    {
        BlockAvg block = new BlockAvg();
        block.index = blockIndex;
        block.level = levelNumber;

        if (allRoundsData == null || allRoundsData.rounds == null || allRoundsData.rounds.Count == 0 || count <= 0)
        {
            block.avgMistakes = 0f;
            block.avgAudioClicks = 0f;
            block.avgHints = 0f;
            return block;
        }

        float sumMistakes = 0f;
        float sumAudioClicks = 0f;
        float sumHints = 0f;

        int endIndex = Mathf.Min(startIndex + count, allRoundsData.rounds.Count);

        for (int i = startIndex; i < endIndex; i++)
        {
            RoundRecord r = allRoundsData.rounds[i];
            sumMistakes += r.mistakes;
            sumAudioClicks += r.normalAudioClicks + r.slowAudioClicks;
            sumHints += r.slowAudioClicks;
        }

        int actualCount = endIndex - startIndex;

        block.avgMistakes = actualCount > 0 ? sumMistakes / actualCount : 0f;
        block.avgAudioClicks = actualCount > 0 ? sumAudioClicks / actualCount : 0f;
        block.avgHints = actualCount > 0 ? sumHints / actualCount : 0f;

        return block;
    }

    void LoadRawJson()
    {
        if (!File.Exists(rawJsonPath))
        {
            allRoundsData = new RoundsWrapper();
            SaveRawJson();
            return;
        }

        try
        {
            string json = File.ReadAllText(rawJsonPath);

            if (string.IsNullOrWhiteSpace(json))
            {
                allRoundsData = new RoundsWrapper();
                SaveRawJson();
                return;
            }

            allRoundsData = JsonUtility.FromJson<RoundsWrapper>(json);

            if (allRoundsData == null)
                allRoundsData = new RoundsWrapper();

            if (allRoundsData.rounds == null)
                allRoundsData.rounds = new List<RoundRecord>();

            while (allRoundsData.rounds.Count > MAX_STORED_ROUNDS)
            {
                allRoundsData.rounds.RemoveAt(0);
            }

            if (allRoundsData.rounds.Count > 0)
                overallQuestionCounter = allRoundsData.rounds[allRoundsData.rounds.Count - 1].overallQuestionNumber;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Failed to load APD2 raw JSON: " + e.Message);
            allRoundsData = new RoundsWrapper();
        }
    }

    void SaveRawJson()
    {
        try
        {
            string json = JsonUtility.ToJson(allRoundsData, true);
            File.WriteAllText(rawJsonPath, json);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Failed to save APD2 raw JSON: " + e.Message);
        }
    }

    void LoadAveragesJson()
    {
        if (!File.Exists(averagesJsonPath))
        {
            blocksQueue = new BlocksQueueWrapper();
            SaveAveragesJson();
            return;
        }

        try
        {
            string json = File.ReadAllText(averagesJsonPath);

            if (string.IsNullOrWhiteSpace(json))
            {
                blocksQueue = new BlocksQueueWrapper();
                SaveAveragesJson();
                return;
            }

            BlocksQueueWrapper loaded = JsonUtility.FromJson<BlocksQueueWrapper>(json);

            if (loaded != null)
                blocksQueue = loaded;
            else
                blocksQueue = new BlocksQueueWrapper();
        }
        catch (Exception e)
        {
            Debug.LogWarning("Failed to load APD2 averages JSON: " + e.Message);
            blocksQueue = new BlocksQueueWrapper();
        }
    }

    void SaveAveragesJson()
    {
        try
        {
            string json = JsonUtility.ToJson(blocksQueue, true);
            File.WriteAllText(averagesJsonPath, json);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Failed to save APD2 averages JSON: " + e.Message);
        }
    }

    string Normalize(string s)
    {
        s = s.Trim().ToLowerInvariant();
        List<char> chars = new List<char>();
        foreach (char c in s)
            if (char.IsLetterOrDigit(c))
                chars.Add(c);
        return new string(chars.ToArray());
    }

    int Levenshtein(string a, string b)
    {
        int[,] d = new int[a.Length + 1, b.Length + 1];

        for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (int j = 0; j <= b.Length; j++) d[0, j] = j;

        for (int i = 1; i <= a.Length; i++)
        {
            for (int j = 1; j <= b.Length; j++)
            {
                d[i, j] = Mathf.Min(
                    Mathf.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                    d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1)
                );
            }
        }

        return d[a.Length, b.Length];
    }

    string PhonicsNormalize(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";

        s = s.Replace("ph", "f");
        s = s.Replace("ck", "k");

        s = s.Replace("ee", "i");
        s = s.Replace("ea", "i");

        s = s.Replace("gi", "ji");
        s = s.Replace("ge", "je");
        s = s.Replace("gy", "jy");

        s = s.Replace("ca", "ka");
        s = s.Replace("co", "ko");
        s = s.Replace("cu", "ku");

        if (s.EndsWith("y"))
            s = s.Substring(0, s.Length - 1) + "i";

        return s;
    }
}