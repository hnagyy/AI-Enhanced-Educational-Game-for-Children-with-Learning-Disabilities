using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System;
using System.IO;
// using UnityEngine.SceneManagement; // uncomment later when you actually want to load next level

public class APDGameManager : MonoBehaviour
{
    // ===========================
    // ADDED: Game-ended event hook for RL (NO RL logic here)
    // WHY: You said you don't want RL inside the GameManager; this lets an external RLRunner listen.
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
    public Button nextGameButton;      // assign in Inspector
    public Button nextLevelButton;     // assign in Inspector

    [Header("RL Gate (Next Level)")]
    public bool rlAllowsNextLevel = false;     // you will set later
    public string nextLevelSceneName = "Level2"; // optional for later
    public int levelNumber = 1; // set 1 in level 1 scene, 2 in level 2 scene, etc.

    [Header("Game Length")]
    public int firstGameQuestions = 20;   // Level 1 first game
    public int nextGamesQuestions = 10;   // Game 2, Game 3, ...
[Header("RL Decision UI")]
public Text decisionText;  // ADDED: shows "Repeat Level" or "Next Level"

    private bool gameEnded = false;

    private AudioQuestion current;
    private List<AudioQuestion> currentChoices = new();

    // --- No repeats per game ---
    private List<AudioQuestion> gameQuestionPool = new();
    private int poolIndex = 0;

    // --- Game counters ---
    private int currentGameNumber = 1;
    private int currentGameQuestions;
    private int completedRoundsInGame = 0; // counts ONLY completed rounds (correct answers)

    // ---- Session Summary Analytics (optional / keep) ----
    private float totalTimeLevel1 = 0f;
    private int gamesPlayedLevel1 = 0;   // NOTE: this counts attempts in your current logic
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
    // 10-round block queue JSON (previous + current)
    // ===========================
    private const int BLOCK_SIZE = 10;

    private int completedRoundsForBlocks = 0; // counts completed rounds since app start (resets if you reset)
    private int globalBlockIndex = 0;
    private string blocksQueuePath;

    [System.Serializable]
    private class BlockAvg
    {
        public int index;   // 1,2,3,...
        public int level;
        public float avgMistakes;
        public float avgAudioClicks; // normal + slow
        public float avgHints;       // slow only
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
        // Paths
        blocksQueuePath = Path.Combine(Application.persistentDataPath, "level_blocks_queue.json");

        // Load queue if exists (so index continues)
        LoadBlocksQueueFromFile();

        // Buttons

        if (playButton) playButton.onClick.AddListener(PlayNormal);
        if (slowButton) slowButton.onClick.AddListener(PlaySlow);

        if (nextButton) nextButton.onClick.AddListener(OnNextPressed);
        if (retryButton) retryButton.onClick.AddListener(OnRetryPressed);

        if (nextGameButton) nextGameButton.onClick.AddListener(StartNextGame);
        if (nextLevelButton) nextLevelButton.onClick.AddListener(GoToNextLevel);

        // Initial popup states
        if (correctPopup) correctPopup.SetActive(false);
        if (incorrectPopup) incorrectPopup.SetActive(false);
        if (endPopup) endPopup.SetActive(false);

        // Game 1 length
        currentGameQuestions = firstGameQuestions;
        completedRoundsInGame = 0;
        gameEnded = false;

        // Build a fresh non-repeating pool for this game
        BuildNewGamePool();

        Debug.Log("Save path: " + Application.persistentDataPath);
        Debug.Log("Queue JSON path: " + blocksQueuePath);

        PrepareNewRound();
    }

    // -------------------------
    // No-repeat pool per game
    // -------------------------
    void BuildNewGamePool()
    {
        gameQuestionPool.Clear();
        poolIndex = 0;

        if (questions == null || questions.Length == 0) return;

        // Copy all questions
        for (int i = 0; i < questions.Length; i++)
            gameQuestionPool.Add(questions[i]);

        // Shuffle (Fisher-Yates)
        for (int i = 0; i < gameQuestionPool.Count; i++)
        {
            int j = UnityEngine.Random.Range(i, gameQuestionPool.Count);
            (gameQuestionPool[i], gameQuestionPool[j]) = (gameQuestionPool[j], gameQuestionPool[i]);
        }
    }

    AudioQuestion GetNextQuestionNoRepeat()
    {
        if (gameQuestionPool.Count == 0) return null;

        // If game asks for more questions than available, we will reshuffle and continue.
        // (This avoids crashes; but ideally have enough questions >= currentGameQuestions)
        if (poolIndex >= gameQuestionPool.Count)
        {
            BuildNewGamePool();
        }

        return gameQuestionPool[poolIndex++];
    }

    // -------------------------
    // Round flow
    // -------------------------
    void OnNextPressed()
    {
        if (correctPopup) correctPopup.SetActive(false);
        if (incorrectPopup) incorrectPopup.SetActive(false);
        PrepareNewRound();
    }

    void PrepareNewRound()
    {
        if (gameEnded) return;

        // Stop when we finish this game's questions (completed rounds only)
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

        // Build choices (current + random others)
        currentChoices.Clear();
        currentChoices.Add(current);

        while (currentChoices.Count < choicesCount && currentChoices.Count < questions.Length)
        {
            var candidate = questions[UnityEngine.Random.Range(0, questions.Length)];
            if (!currentChoices.Contains(candidate))
                currentChoices.Add(candidate);
        }

        // Shuffle choices
        for (int i = 0; i < currentChoices.Count; i++)
        {
            int j = UnityEngine.Random.Range(i, currentChoices.Count);
            (currentChoices[i], currentChoices[j]) = (currentChoices[j], currentChoices[i]);
        }

        RenderCurrentRound();
    }

    public void OnChoiceClicked(AudioQuestion chosen)
    {
        bool correct = (chosen == current);

        float attemptDuration = Time.time - attemptStartTime;
        roundTotalTime += attemptDuration;

        // keeps your old "per attempt" totals
        totalTimeLevel1 += attemptDuration;
        gamesPlayedLevel1++;

        if (correct)
        {
            winsLevel1++;
            completedRoundsInGame++; // ✅ this is what ends the game

            roundRecords.Add(new RoundRecord
            {
                roundNumber = roundNumber,
                timeSeconds = roundTotalTime,
                mistakes = roundMistakes,
                normalAudioClicks = roundNormalClicks,
                slowAudioClicks = roundSlowClicks,
                winThisRound = (roundMistakes == 0)
            });

            // ✅ Queue JSON update every 10 completed rounds
            completedRoundsForBlocks++;
            if (completedRoundsForBlocks % BLOCK_SIZE == 0)
            {
                globalBlockIndex++;
                BlockAvg block = ComputeLast10BlockAvg(globalBlockIndex, levelNumber);
                PushNewBlock(block);
            }

            UpdateStatsUI();

            if (incorrectPopup) incorrectPopup.SetActive(false);

            // If game ends now -> show end popup (not correct popup)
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

            // next attempt in same round
            attemptStartTime = Time.time;
        }
    }

    // -------------------------
    // Audio clicks tracking
    // -------------------------
    void PlayNormal()
    {
        audioButtonPresses++;
        roundNormalClicks++;
        Play(current ? current.audioClip : null, 1f);
    }

    void PlaySlow()
    {
        audioButtonPresses++;
        roundSlowClicks++; // hints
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

    // -------------------------
    // End / Next Game / Next Level
    // -------------------------
    void EndGame()
    {
        gameEnded = true;

        // Disable gameplay UI
        if (playButton) playButton.interactable = false;
        if (slowButton) slowButton.interactable = false;

        if (answerButtons != null)
            foreach (var b in answerButtons)
                if (b != null) b.gameObject.SetActive(false);

        if (correctPopup) correctPopup.SetActive(false);
        if (incorrectPopup) incorrectPopup.SetActive(false);

        // Show end popup
        if (endPopup) endPopup.SetActive(true);

        // ===========================
        // ADDED: lock Next Level until RL answers
        // WHY: RL may allow/deny next level, so we default to "locked" at end-game.
        // ===========================
        rlAllowsNextLevel = false; // ADDED: reset lock at game end
        if (nextLevelButton) nextLevelButton.interactable = false; // ADDED: locked until RL result
        if (nextGameButton) nextGameButton.interactable = true;    // keep replay/next-game available

        if (endText)
        {
            endText.text =
                $"Game {currentGameNumber} finished!\n" +
                $"Completed: {completedRoundsInGame}/{currentGameQuestions}\n" +
                $"Wins: {winsLevel1}\nLosses: {lossesLevel1}\n" +
                $"Audio clicks: {audioButtonPresses}\n\n" +
                "Waiting for RL recommendation..."; // ADDED: show status
        }

        // ===========================
        // ADDED: trigger RL (external listener reads JSON + returns recommendation)
        // WHY: This is the ONLY RL interaction from GameManager (no RL logic here).
        // ===========================
        OnGameEnded?.Invoke(blocksQueuePath, levelNumber);

        Debug.Log($"Game {currentGameNumber} ended.");
    }

    // ===========================
    // ADDED: called by RLRunner after it reads JSON and decides next level
    // WHY: This is how RL "sends back" the result to the UI.
    // ===========================
    public void ApplyRLResult(int recommendedLevel, bool allowNextLevel, string reason)
{
    // Always allow replay
    if (nextGameButton != null)
        nextGameButton.gameObject.SetActive(true);

    if (allowNextLevel)
    {
        // Show next level button
        if (nextLevelButton != null)
            nextLevelButton.gameObject.SetActive(true);

        if (decisionText != null)
            decisionText.text = "Next Level Unlocked!";
    }
    else
    {
        // Hide next level button
        if (nextLevelButton != null)
            nextLevelButton.gameObject.SetActive(false);

        if (decisionText != null)
            decisionText.text = "Repeat Level";
    }

    // Optional: show RL debug info
    if (endText != null)
    {
        endText.text =
            $"RL Decision: Level {recommendedLevel}\n" +
            $"Details: {reason}";
    }
}


    void StartNextGame()
    {
        // Hide end popup
        if (endPopup) endPopup.SetActive(false);

        // Move to next game (Game 2, Game 3, ...) => 10 questions
        currentGameNumber++;
        currentGameQuestions = nextGamesQuestions;

        // Reset per-game counters
        completedRoundsInGame = 0;
        roundNumber = 0;
        roundRecords.Clear();

        totalTimeLevel1 = 0f;
        gamesPlayedLevel1 = 0;
        winsLevel1 = 0;
        lossesLevel1 = 0;
        audioButtonPresses = 0;

        // Re-enable gameplay UI
        gameEnded = false;

        if (playButton) playButton.interactable = true;
        if (slowButton) slowButton.interactable = true;

        if (answerButtons != null)
            foreach (var b in answerButtons)
                if (b != null) b.gameObject.SetActive(true);

        if (correctPopup) correctPopup.SetActive(false);
        if (incorrectPopup) incorrectPopup.SetActive(false);

        // ✅ New non-repeating pool for this game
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

        // Later when you're ready:
        // SceneManager.LoadScene(nextLevelSceneName);
        Debug.Log("RL allowed next level, but scene load is not enabled yet.");
    }

    // -------------------------
    // UI helpers
    // -------------------------
    void UpdateStatsUI()
    {
        if (statsText != null)
            statsText.text = $"Wins: {winsLevel1}\nLosses: {lossesLevel1}";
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

    // ===========================
    // Queue JSON logic (previous/current blocks)
    // ===========================
    void LoadBlocksQueueFromFile()
    {
        if (!File.Exists(blocksQueuePath)) return;

        try
        {
            string json = File.ReadAllText(blocksQueuePath);
            if (string.IsNullOrWhiteSpace(json)) return;

            var loaded = JsonUtility.FromJson<BlocksQueueWrapper>(json);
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

        Debug.Log($"Pushed block index {newBlock.index} (level {newBlock.level}).");
    }
}
