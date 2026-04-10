using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.IO;
using System;

public class APD3 : MonoBehaviour
{
    [Header("Questions")]
    public AUDIOQUESTION[] questions;

    [Header("Level Info")]
    public int levelNumber = 3;

    [Header("Audio")]
    public AudioSource audioSource;
    public Button playAudioButton;
    public Button slowAudioButton;
    [Range(0.5f, 1.0f)] public float slowPitch = 0.75f;

    [Header("Answer Buttons")]
    public Button[] answerButtons = new Button[3];
    public Image[] answerImages = new Image[3];

    [Header("Popups")]
    public GameObject correctPopup;
    public GameObject incorrectPopup;
    public Button nextButtonCorrect;
    public Button nextButtonIncorrect;

    [Header("Optional UI")]
    public Text statsText;
    public Text rlDecisionText;

    [Header("Game Settings")]
    public int firstGameQuestions = 20;
    public int nextGameQuestions = 10;

    [Header("JSON File Names")]
    public string rawJsonFileName = "APD3_AllRounds.json";
    public string averagesJsonFileName = "APD3_BlockAverages.json";

    [Header("RL Integration")]
    public string qTableFileName = "qtable_g3l3.json";

    public bool proceedToNextLevel = false;
    public Difficulty rlChosenAction = Difficulty.Hard;

    private AUDIOQUESTION currentQuestion;
    private List<AUDIOChoice> shuffledChoices = new List<AUDIOChoice>();

    private List<int> gameQuestionPool = new List<int>();
    private int poolIndex = 0;

    private int gameNumber = 1;
    private int questionLimit;
    private int questionsCompleted = 0;

    private int wins = 0;
    private int losses = 0;

    private int currentQuestionIndex = -1;
    private int overallQuestionCounter = 0;

    private float attemptStartTime;

    private int roundTries = 0;
    private int roundHints = 0;
    private int roundMistakes = 0;

    private string rawJsonPath;
    private string averagesJsonPath;
    private string qTablePath;

    private const int BLOCK_SIZE = 10;
    private int globalBlockIndex = 0;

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
        public int tries;
        public int hints;

        public bool winThisRound;
    }

    [System.Serializable]
    private class RoundsWrapper
    {
        public List<RoundRecord> rounds = new List<RoundRecord>();
    }

    private RoundsWrapper allRoundsData = new RoundsWrapper();

    [System.Serializable]
    private class BlockAvg
    {
        public int index;
        public int level;
        public float avgMistakes;
        public float avgTries;
        public float avgHints;
    }

    [System.Serializable]
    private class BlocksQueueWrapper
    {
        public BlockAvg previous;
        public BlockAvg current;
    }

    private BlocksQueueWrapper blocksQueue = new BlocksQueueWrapper();

    void Start()
    {
        rawJsonPath = Path.Combine(Application.persistentDataPath, rawJsonFileName);
        averagesJsonPath = Path.Combine(Application.persistentDataPath, averagesJsonFileName);
        qTablePath = Path.Combine(Application.persistentDataPath, qTableFileName);

        ResetJsonFiles();

        LoadRawJson();
        LoadAveragesJson();

        if (playAudioButton != null)
            playAudioButton.onClick.AddListener(PlayNormalAudio);

        if (slowAudioButton != null)
            slowAudioButton.onClick.AddListener(PlaySlowAudio);

        if (answerButtons.Length > 0 && answerButtons[0] != null)
            answerButtons[0].onClick.AddListener(() => SelectAnswer(0));

        if (answerButtons.Length > 1 && answerButtons[1] != null)
            answerButtons[1].onClick.AddListener(() => SelectAnswer(1));

        if (answerButtons.Length > 2 && answerButtons[2] != null)
            answerButtons[2].onClick.AddListener(() => SelectAnswer(2));

        if (nextButtonCorrect != null)
            nextButtonCorrect.onClick.AddListener(NextQuestion);

        if (nextButtonIncorrect != null)
            nextButtonIncorrect.onClick.AddListener(RetryCurrentQuestion);

        if (correctPopup != null)
            correctPopup.SetActive(false);

        if (incorrectPopup != null)
            incorrectPopup.SetActive(false);

        Debug.Log("Persistent Data Path: " + Application.persistentDataPath);

        StartGame(true);
    }

    void ResetJsonFiles()
    {
        try
        {
            if (File.Exists(rawJsonPath))
                File.Delete(rawJsonPath);

            if (File.Exists(averagesJsonPath))
                File.Delete(averagesJsonPath);

            Debug.Log("Old JSON files deleted. New session started.");
        }
        catch (Exception e)
        {
            Debug.LogWarning("Failed to delete JSON files: " + e.Message);
        }
    }

    void StartGame(bool firstGame)
    {
        questionsCompleted = 0;
        questionLimit = firstGame ? firstGameQuestions : nextGameQuestions;
        proceedToNextLevel = false;

        BuildNewGamePool();
        LoadQuestion();
        UpdateStatsUI();

        if (rlDecisionText != null)
            rlDecisionText.text = "";
    }

    void BuildNewGamePool()
    {
        gameQuestionPool.Clear();
        poolIndex = 0;

        for (int i = 0; i < questions.Length; i++)
            gameQuestionPool.Add(i);

        for (int i = 0; i < gameQuestionPool.Count; i++)
        {
            int j = UnityEngine.Random.Range(i, gameQuestionPool.Count);
            int temp = gameQuestionPool[i];
            gameQuestionPool[i] = gameQuestionPool[j];
            gameQuestionPool[j] = temp;
        }
    }

    int GetNextQuestionIndexNoRepeat()
    {
        if (questions == null || questions.Length == 0)
            return -1;

        if (poolIndex >= gameQuestionPool.Count)
            BuildNewGamePool();

        return gameQuestionPool[poolIndex++];
    }

    void LoadQuestion()
    {
        if (correctPopup != null)
            correctPopup.SetActive(false);

        if (incorrectPopup != null)
            incorrectPopup.SetActive(false);

        int index = GetNextQuestionIndexNoRepeat();
        if (index < 0)
            return;

        currentQuestionIndex = index;
        currentQuestion = questions[index];

        shuffledChoices = new List<AUDIOChoice>(currentQuestion.choices);
        ShuffleChoices(shuffledChoices);

        for (int i = 0; i < answerImages.Length && i < shuffledChoices.Count; i++)
        {
            if (answerImages[i] != null)
                answerImages[i].sprite = shuffledChoices[i].picture;
        }

        attemptStartTime = Time.time;
        roundTries = 0;
        roundHints = 0;
        roundMistakes = 0;
    }

    void ShuffleChoices(List<AUDIOChoice> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int randomIndex = UnityEngine.Random.Range(i, list.Count);
            AUDIOChoice temp = list[i];
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }

    void PlayNormalAudio()
    {
        if (currentQuestion == null) return;

        roundTries++;

        if (audioSource == null) return;

        audioSource.Stop();
        audioSource.pitch = 1f;
        audioSource.clip = currentQuestion.audioClip;
        audioSource.Play();
    }

    void PlaySlowAudio()
    {
        if (currentQuestion == null) return;

        roundTries++;
        roundHints++;

        if (audioSource == null) return;

        audioSource.Stop();
        audioSource.pitch = slowPitch;
        audioSource.clip = currentQuestion.audioClip;
        audioSource.Play();
    }

    void SelectAnswer(int index)
    {
        if (currentQuestion == null) return;
        if (index < 0 || index >= shuffledChoices.Count) return;

        float roundTime = Time.time - attemptStartTime;
        bool correct = shuffledChoices[index].isCorrect;

        roundTries++;

        if (correct)
        {
            questionsCompleted++;
            overallQuestionCounter++;
            wins++;

            SaveRoundRecord(true, roundTime);

            if (correctPopup != null)
                correctPopup.SetActive(true);

            UpdateStatsUI();
        }
        else
        {
            losses++;
            roundMistakes++;

            if (incorrectPopup != null)
                incorrectPopup.SetActive(true);

            UpdateStatsUI();
        }
    }

    void RetryCurrentQuestion()
    {
        if (incorrectPopup != null)
            incorrectPopup.SetActive(false);

        if (correctPopup != null)
            correctPopup.SetActive(false);

        attemptStartTime = Time.time;
    }

    void NextQuestion()
    {
        if (questionsCompleted >= questionLimit)
        {
            RunRLDecisionAfterGame();

            if (proceedToNextLevel)
            {
                Debug.Log("Child should proceed to next level");
                return;
            }
            else
            {
                gameNumber++;
                StartGame(false);
                return;
            }
        }

        LoadQuestion();
    }

    void RunRLDecisionAfterGame()
    {
        RLManager_Game3 manager = RLManager_Game3.Instance;

        if (manager == null)
        {
            proceedToNextLevel = false;
            rlChosenAction = Difficulty.Hard;

            if (rlDecisionText != null)
                rlDecisionText.text = "RL manager not found. Staying on same level.";

            Debug.Log("RL manager not found. Staying on same level.");
            return;
        }

        RLManager_Game3.RLDecisionResult result =
            manager.ProcessLatestBlockFromJson(averagesJsonPath, levelNumber);

        proceedToNextLevel = result.allowNextLevel;
        rlChosenAction = result.chosenAction;

        if (rlDecisionText != null)
            rlDecisionText.text = result.reason;

        Debug.Log("[APD3] RL manager result: " + result.reason);
    }

    void SaveRoundRecord(bool correct, float roundTime)
    {
        RoundRecord newRecord = new RoundRecord();

        newRecord.level = levelNumber;
        newRecord.gameNumber = gameNumber;
        newRecord.overallQuestionNumber = overallQuestionCounter;
        newRecord.roundNumber = questionsCompleted;
        newRecord.questionID = currentQuestion.questionID;

        newRecord.timeSeconds = roundTime;
        newRecord.mistakes = roundMistakes;
        newRecord.tries = roundTries;
        newRecord.hints = roundHints;
        newRecord.winThisRound = correct;

        allRoundsData.rounds.Add(newRecord);
        SaveRawJson();

        if (allRoundsData.rounds.Count % BLOCK_SIZE == 0)
        {
            globalBlockIndex++;
            BlockAvg newBlock = ComputeLast10BlockAvg(globalBlockIndex, levelNumber);
            PushNewBlock(newBlock);
        }
    }

    void UpdateStatsUI()
    {
        if (statsText != null)
            statsText.text = "Wins: " + wins + "\nLosses: " + losses;
    }

    void LoadRawJson()
    {
        allRoundsData = new RoundsWrapper();
        SaveRawJson();
    }

    void SaveRawJson()
    {
        string json = JsonUtility.ToJson(allRoundsData, true);
        File.WriteAllText(rawJsonPath, json);
    }

    void LoadAveragesJson()
    {
        blocksQueue = new BlocksQueueWrapper();
        SaveAveragesJson();
    }

    void SaveAveragesJson()
    {
        string json = JsonUtility.ToJson(blocksQueue, true);
        File.WriteAllText(averagesJsonPath, json);
    }

    BlockAvg ComputeLast10BlockAvg(int index, int level)
    {
        int count = Mathf.Min(BLOCK_SIZE, allRoundsData.rounds.Count);
        int start = allRoundsData.rounds.Count - count;

        float sumMistakes = 0f;
        float sumTries = 0f;
        float sumHints = 0f;

        for (int i = start; i < allRoundsData.rounds.Count; i++)
        {
            sumMistakes += allRoundsData.rounds[i].mistakes;
            sumTries += allRoundsData.rounds[i].tries;
            sumHints += allRoundsData.rounds[i].hints;
        }

        BlockAvg block = new BlockAvg();

        block.index = index;
        block.level = level;
        block.avgMistakes = count > 0 ? sumMistakes / count : 0f;
        block.avgTries = count > 0 ? sumTries / count : 0f;
        block.avgHints = count > 0 ? sumHints / count : 0f;

        return block;
    }

    void PushNewBlock(BlockAvg newBlock)
    {
        blocksQueue.previous = blocksQueue.current;
        blocksQueue.current = newBlock;

        SaveAveragesJson();
    }
}