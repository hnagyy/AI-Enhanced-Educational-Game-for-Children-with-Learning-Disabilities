using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System;
using System.IO;
using UnityEngine.SceneManagement; 

public class APDGameManager : MonoBehaviour
{
    // ===========================
    // Game-ended event hook for RL
    // ===========================
    public static event Action<string, int> OnGameEnded; // (jsonPath, currentLevel)

    [Header("Question Pool")]
    public AudioQuestion[] questions;
    public int choicesCount = 3;

    [Header("Audio")]
    public AudioSource audioSource;
    [Range(0.5f, 1.0f)] public float slowPitch = 0.75f;

    [Header("UI")]
    public AnswerButton[] answerButtons;
    public Button playButton;
    public Button slowButton;
    public Text feedbackText;

    [Header("Popups")]
    public GameObject correctPopup;
    public Button nextButton;

    public GameObject incorrectPopup;
    public Text statsText;
    public Button retryButton;

    [Header("End Popup")]
    public GameObject endPopup;
    public Text endText;
    public Button nextGameButton;
    public Button nextLevelButton;

    [Header("RL Gate (Next Level)")]
    public bool rlAllowsNextLevel = false;
    public string nextLevelSceneName = "Level2";
    public int levelNumber = 1;

    [Header("Game Length")]
    public int firstGameQuestions = 20;
    public int nextGamesQuestions = 10;

    [Header("RL Decision UI")]
    public Text decisionText;

    private bool gameEnded = false;

    private AudioQuestion current;
    private List<AudioQuestion> currentChoices = new List<AudioQuestion>();

    // --- No repeats per game ---
    private List<AudioQuestion> gameQuestionPool = new List<AudioQuestion>();
    private int poolIndex = 0;

    // --- Game counters ---
    private int currentGameNumber = 1;
    private int currentGameQuestions;
    private int completedRoundsInGame = 0;

    // ---- Session Summary Analytics ----
    private float totalTimeLevel1 = 0f;
    private int gamesPlayedLevel1 = 0;
    private int winsLevel1 = 0;
    private int lossesLevel1 = 0;
    private int audioButtonPresses = 0;

    // ---- Per-Round Analytics ----
    [System.Serializable]
    private class RoundRecord
    {
        public int roundNumber;
        public float timeSeconds;

        public int mistakes;
        public int normalAudioClicks;
        public int slowAudioClicks;

        public bool winThisRound;
    }

    [System.Serializable]
    private class RoundsWrapper
    {
        public List<RoundRecord> rounds;
    }

    private List<RoundRecord> roundRecords = new List<RoundRecord>();
    private int roundNumber = 0;

    // per-round trackers
    private float attemptStartTime;
    private float roundTotalTime;

    private int roundMistakes;
    private int roundNormalClicks;
    private int roundSlowClicks;

    // ===========================
    // 10-round block queue JSON
    // ===========================
    private const int BLOCK_SIZE = 10;

    private int completedRoundsForBlocks = 0;
    private int globalBlockIndex = 0;
    private string blocksQueuePath;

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

    private BlocksQueueWrapper blocksQueue = new BlocksQueueWrapper();

    void Start()
    {
        blocksQueuePath = Path.Combine(Application.persistentDataPath, "level_blocks_queue.json");

        LoadBlocksQueueFromFile();

        if (playButton) playButton.onClick.AddListener(PlayNormal);
        if (slowButton) slowButton.onClick.AddListener(PlaySlow);

        if (nextButton) nextButton.onClick.AddListener(OnNextPressed);
        if (retryButton) retryButton.onClick.AddListener(OnRetryPressed);

        if (nextGameButton) nextGameButton.onClick.AddListener(StartNextGame);
        if (nextLevelButton) nextLevelButton.onClick.AddListener(GoToNextLevel);

        if (correctPopup) correctPopup.SetActive(false);
        if (incorrectPopup) incorrectPopup.SetActive(false);
        if (endPopup) endPopup.SetActive(false);

        if (nextGameButton) nextGameButton.gameObject.SetActive(false);
        if (nextLevelButton) nextLevelButton.gameObject.SetActive(false);

        currentGameQuestions = firstGameQuestions;
        completedRoundsInGame = 0;
        gameEnded = false;

        BuildNewGamePool();

        Debug.Log("Save path: " + Application.persistentDataPath);
        Debug.Log("Queue JSON path: " + blocksQueuePath);

        PrepareNewRound();
    }

    void BuildNewGamePool()
    {
        gameQuestionPool.Clear();
        poolIndex = 0;

        if (questions == null || questions.Length == 0) return;

        for (int i = 0; i < questions.Length; i++)
            gameQuestionPool.Add(questions[i]);

        for (int i = 0; i < gameQuestionPool.Count; i++)
        {
            int j = UnityEngine.Random.Range(i, gameQuestionPool.Count);
            AudioQuestion temp = gameQuestionPool[i];
            gameQuestionPool[i] = gameQuestionPool[j];
            gameQuestionPool[j] = temp;
        }
    }

    AudioQuestion GetNextQuestionNoRepeat()
    {
        if (gameQuestionPool.Count == 0) return null;

        if (poolIndex >= gameQuestionPool.Count)
        {
            BuildNewGamePool();
        }

        return gameQuestionPool[poolIndex++];
    }

    void OnNextPressed()
    {
        if (correctPopup) correctPopup.SetActive(false);
        if (incorrectPopup) incorrectPopup.SetActive(false);
        PrepareNewRound();
    }

    void PrepareNewRound()
    {
        if (gameEnded) return;

        if (completedRoundsInGame >= currentGameQuestions)
        {
            EndGame();
            return;
        }

        roundNumber++;
        attemptStartTime = Time.time;

        roundTotalTime = 0f;
        roundMistakes = 0;
        roundNormalClicks = 0;
        roundSlowClicks = 0;

        if (feedbackText) feedbackText.text = "";

        current = GetNextQuestionNoRepeat();
        if (current == null) return;

        currentChoices.Clear();
        currentChoices.Add(current);

        while (currentChoices.Count < choicesCount && currentChoices.Count < questions.Length)
        {
            AudioQuestion candidate = questions[UnityEngine.Random.Range(0, questions.Length)];
            if (!currentChoices.Contains(candidate))
                currentChoices.Add(candidate);
        }

        for (int i = 0; i < currentChoices.Count; i++)
        {
            int j = UnityEngine.Random.Range(i, currentChoices.Count);
            AudioQuestion temp = currentChoices[i];
            currentChoices[i] = currentChoices[j];
            currentChoices[j] = temp;
        }

        RenderCurrentRound();
    }

    public void OnChoiceClicked(AudioQuestion chosen)
    {
        bool correct = (chosen == current);

        float attemptDuration = Time.time - attemptStartTime;
        roundTotalTime += attemptDuration;

        totalTimeLevel1 += attemptDuration;
        gamesPlayedLevel1++;

        if (correct)
        {
            winsLevel1++;
            completedRoundsInGame++;

            roundRecords.Add(new RoundRecord
            {
                roundNumber = roundNumber,
                timeSeconds = roundTotalTime,
                mistakes = roundMistakes,
                normalAudioClicks = roundNormalClicks,
                slowAudioClicks = roundSlowClicks,
                winThisRound = (roundMistakes == 0)
            });

            completedRoundsForBlocks++;
            if (completedRoundsForBlocks % BLOCK_SIZE == 0)
            {
                globalBlockIndex++;
                BlockAvg block = ComputeLast10BlockAvg(globalBlockIndex, levelNumber);
                PushNewBlock(block);
            }

            UpdateStatsUI();

            if (incorrectPopup) incorrectPopup.SetActive(false);

            if (completedRoundsInGame >= currentGameQuestions)
            {
                EndGame();
                return;
            }

            if (correctPopup) correctPopup.SetActive(true);
        }
        else
        {
            lossesLevel1++;
            roundMistakes++;

            UpdateStatsUI();
            if (correctPopup) correctPopup.SetActive(false);
            if (incorrectPopup) incorrectPopup.SetActive(true);

            attemptStartTime = Time.time;
        }
    }

    void PlayNormal()
    {
        audioButtonPresses++;
        roundNormalClicks++;
        Play(current ? current.audioClip : null, 1f);
    }

    void PlaySlow()
    {
        audioButtonPresses++;
        roundSlowClicks++;
        Play(current ? current.audioClip : null, slowPitch);
    }

    void Play(AudioClip clip, float pitch)
    {
        if (clip == null || audioSource == null) return;

        audioSource.Stop();
        audioSource.pitch = pitch;
        audioSource.clip = clip;
        audioSource.Play();
    }

    void EndGame()
    {
        gameEnded = true;

        if (playButton) playButton.interactable = false;
        if (slowButton) slowButton.interactable = false;

        if (answerButtons != null)
        {
            foreach (var b in answerButtons)
            {
                if (b != null) b.gameObject.SetActive(false);
            }
        }

        if (correctPopup) correctPopup.SetActive(false);
        if (incorrectPopup) incorrectPopup.SetActive(false);

        if (endPopup) endPopup.SetActive(true);

        rlAllowsNextLevel = false;

        // hide both until RL sends result
        if (nextGameButton) nextGameButton.gameObject.SetActive(false);
        if (nextLevelButton) nextLevelButton.gameObject.SetActive(false);

        if (decisionText) decisionText.text = "";

        if (endText)
        {
            endText.text =
                "Game " + currentGameNumber + " finished!\n" +
                "Completed: " + completedRoundsInGame + "/" + currentGameQuestions + "\n" +
                "Wins: " + winsLevel1 + "\n" +
                "Losses: " + lossesLevel1 + "\n" +
                "Audio clicks: " + audioButtonPresses + "\n\n" +
                "Waiting for RL recommendation...";
        }

        OnGameEnded?.Invoke(blocksQueuePath, levelNumber);

        Debug.Log("Game " + currentGameNumber + " ended.");
    }

    public void ApplyRLResult(int recommendedLevel, bool allowNextLevel, string reason)
    {
        rlAllowsNextLevel = allowNextLevel;

        if (allowNextLevel)
        {
            // RL says proceed -> show only Next Level
            if (nextGameButton != null)
                nextGameButton.gameObject.SetActive(false);

            if (nextLevelButton != null)
                nextLevelButton.gameObject.SetActive(true);

            if (decisionText != null)
                decisionText.text = "Next Level Unlocked!";
        }
        else
        {
            // RL says repeat -> show only Next Game
            if (nextGameButton != null)
                nextGameButton.gameObject.SetActive(true);

            if (nextLevelButton != null)
                nextLevelButton.gameObject.SetActive(false);

            if (decisionText != null)
                decisionText.text = "Repeat Level";
        }

        if (endText != null)
        {
            endText.text =
                "RL Decision: Level " + recommendedLevel +
                "\n" + reason;
        }
    }

    void StartNextGame()
    {
        if (endPopup) endPopup.SetActive(false);

        currentGameNumber++;
        currentGameQuestions = nextGamesQuestions;

        completedRoundsInGame = 0;
        roundNumber = 0;
        roundRecords.Clear();

        totalTimeLevel1 = 0f;
        gamesPlayedLevel1 = 0;
        winsLevel1 = 0;
        lossesLevel1 = 0;
        audioButtonPresses = 0;

        gameEnded = false;
        rlAllowsNextLevel = false;

        if (playButton) playButton.interactable = true;
        if (slowButton) slowButton.interactable = true;

        if (answerButtons != null)
        {
            foreach (var b in answerButtons)
            {
                if (b != null) b.gameObject.SetActive(true);
            }
        }

        if (correctPopup) correctPopup.SetActive(false);
        if (incorrectPopup) incorrectPopup.SetActive(false);

        if (nextGameButton) nextGameButton.gameObject.SetActive(false);
        if (nextLevelButton) nextLevelButton.gameObject.SetActive(false);

        if (decisionText) decisionText.text = "";

        BuildNewGamePool();
        PrepareNewRound();
    }

    void GoToNextLevel()
    {
        if (!rlAllowsNextLevel)
        {
            Debug.Log("Next Level locked: RL has not allowed it yet.");
            return;
        }

        SceneManager.LoadScene(nextLevelSceneName);
        Debug.Log("RL allowed next level, but scene load is not enabled yet.");
    }

    void UpdateStatsUI()
    {
        if (statsText != null)
            statsText.text = "Wins: " + winsLevel1 + "\nLosses: " + lossesLevel1;
    }

    void OnRetryPressed()
    {
        if (incorrectPopup) incorrectPopup.SetActive(false);
        if (correctPopup) correctPopup.SetActive(false);

        attemptStartTime = Time.time;
        RenderCurrentRound();
    }

    void RenderCurrentRound()
    {
        if (answerButtons == null) return;

        int n = Mathf.Min(answerButtons.Length, currentChoices.Count);
        for (int i = 0; i < n; i++)
        {
            if (answerButtons[i] != null)
                answerButtons[i].Setup(currentChoices[i], this);
        }
    }

    void LoadBlocksQueueFromFile()
    {
        if (!File.Exists(blocksQueuePath)) return;

        try
        {
            string json = File.ReadAllText(blocksQueuePath);
            if (string.IsNullOrWhiteSpace(json)) return;

            BlocksQueueWrapper loaded = JsonUtility.FromJson<BlocksQueueWrapper>(json);
            if (loaded != null)
            {
                blocksQueue = loaded;

                if (blocksQueue.current != null)
                    globalBlockIndex = blocksQueue.current.index;
                else if (blocksQueue.previous != null)
                    globalBlockIndex = blocksQueue.previous.index;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Failed to load level_blocks_queue.json: " + e.Message);
        }
    }

    void SaveBlocksQueueToFile()
    {
        try
        {
            string json = JsonUtility.ToJson(blocksQueue, true);
            File.WriteAllText(blocksQueuePath, json);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Failed to save level_blocks_queue.json: " + e.Message);
        }
    }

    BlockAvg ComputeLast10BlockAvg(int index, int level)
    {
        int count = Mathf.Min(BLOCK_SIZE, roundRecords.Count);
        int start = roundRecords.Count - count;

        float sumMistakes = 0f;
        float sumAudio = 0f;
        float sumHints = 0f;

        for (int i = start; i < roundRecords.Count; i++)
        {
            sumMistakes += roundRecords[i].mistakes;
            sumAudio += (roundRecords[i].normalAudioClicks + roundRecords[i].slowAudioClicks);
            sumHints += roundRecords[i].slowAudioClicks;
        }

        return new BlockAvg
        {
            index = index,
            level = level,
            avgMistakes = (count > 0) ? sumMistakes / count : 0f,
            avgAudioClicks = (count > 0) ? sumAudio / count : 0f,
            avgHints = (count > 0) ? sumHints / count : 0f
        };
    }

    void PushNewBlock(BlockAvg newBlock)
    {
        blocksQueue.previous = blocksQueue.current;
        blocksQueue.current = newBlock;
        SaveBlocksQueueToFile();

        Debug.Log("Pushed block index " + newBlock.index + " (level " + newBlock.level + ").");
    }
}