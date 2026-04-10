using System;
using System.IO;
using UnityEngine;

public class RLManager_Game3 : MonoBehaviour
{
    public static RLManager_Game3 Instance;

    [Header("Q-Table")]
    public string qTableResourceName = "G3_qtable_bad";   // file in Resources WITHOUT .json
    public string qTableFileName = "G3_qtable_bad.json";  // copied to persistentDataPath

    [Header("State")]
    public Difficulty CurrentDifficulty = Difficulty.Easy;

    [Header("Debug")]
    public bool logDecisionDetails = true;

    private QLearningAgentG3L2 agent;
    private string persistentQTablePath;

    [Serializable]
    private class BlockAvg
    {
        public int index;
        public int level;
        public float avgMistakes;
        public float avgAudioClicks;
        public float avgHints;
    }

    [Serializable]
    private class BlocksQueueWrapper
    {
        public BlockAvg previous;
        public BlockAvg current;
    }

    [Serializable]
    public class RLDecisionResult
    {
        public Difficulty previousDifficulty;
        public Difficulty chosenAction;
        public bool allowNextLevel;
        public int recommendedLevel;
        public float avgMistakes;
        public float avgAudioClicks;
        public float avgHints;
        public int mistakesBucket;
        public int triesBucket;
        public int hintsBucket;
        public float reward;
        public string reason;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        agent = new QLearningAgentG3L2();

        persistentQTablePath = Path.Combine(Application.persistentDataPath, qTableFileName);
        EnsureQTableExistsInPersistentData();

        agent.LoadQTable(persistentQTablePath);

        if (logDecisionDetails)
            Debug.Log("[RLManager_Game3] Loaded Q-table from: " + persistentQTablePath);
    }

    private void EnsureQTableExistsInPersistentData()
    {
        try
        {
            if (File.Exists(persistentQTablePath))
                return;

            TextAsset qTableAsset = Resources.Load<TextAsset>(qTableResourceName);

            if (qTableAsset == null)
            {
                Debug.LogWarning("[RLManager_Game3] Could not find Resources/" + qTableResourceName);
                return;
            }

            File.WriteAllText(persistentQTablePath, qTableAsset.text);

            if (logDecisionDetails)
                Debug.Log("[RLManager_Game3] Copied Q-table to: " + persistentQTablePath);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[RLManager_Game3] Failed to copy Q-table: " + e.Message);
        }
    }

    public RLDecisionResult ProcessLatestBlockFromJson(string averagesJsonPath, int currentLevelNumber)
    {
        RLDecisionResult result = new RLDecisionResult
        {
            previousDifficulty = CurrentDifficulty,
            chosenAction = CurrentDifficulty,
            allowNextLevel = false,
            recommendedLevel = currentLevelNumber,
            avgMistakes = 0f,
            avgAudioClicks = 0f,
            avgHints = 0f,
            mistakesBucket = 0,
            triesBucket = 0,
            hintsBucket = 0,
            reward = 0f,
            reason = "RL defaulted to stay on same level."
        };

        if (string.IsNullOrEmpty(averagesJsonPath))
        {
            result.reason = "RL error: averages JSON path is empty. Staying on same level.";
            return result;
        }

        if (!File.Exists(averagesJsonPath))
        {
            result.reason = "RL error: averages JSON not found.\n" + averagesJsonPath;
            return result;
        }

        BlocksQueueWrapper queue = LoadQueue(averagesJsonPath);
        if (queue == null)
        {
            result.reason = "RL error: could not parse averages JSON. Staying on same level.";
            return result;
        }

        BlockAvg block = queue.current != null ? queue.current : queue.previous;
        if (block == null)
        {
            result.reason = "RL warning: no block averages available yet. Staying on same level.";
            return result;
        }

        result.avgMistakes = block.avgMistakes;
        result.avgAudioClicks = block.avgAudioClicks;
        result.avgHints = block.avgHints;

        Difficulty previousDifficulty = LevelToDifficulty(currentLevelNumber);
        CurrentDifficulty = previousDifficulty;
        result.previousDifficulty = previousDifficulty;

        int mistakesBucket = agent.MistakesBucket(block.avgMistakes);
        int triesBucket = agent.TriesBucket(block.avgAudioClicks);
        int hintsBucket = agent.HintsBucket(block.avgHints);

        result.mistakesBucket = mistakesBucket;
        result.triesBucket = triesBucket;
        result.hintsBucket = hintsBucket;

        var prevState = (previousDifficulty, mistakesBucket, triesBucket, hintsBucket);

        float savedEpsilon = agent.epsilon;
        agent.epsilon = 0.0f;

        Difficulty action = agent.ChooseAction(prevState);

        agent.epsilon = savedEpsilon;

        result.chosenAction = action;

        float performance = ComputePerformance(block.avgMistakes, block.avgAudioClicks, block.avgHints);
        float reward = ComputeReward(previousDifficulty, performance);
        result.reward = reward;

        var nextState = (action, mistakesBucket, triesBucket, hintsBucket);
        agent.UpdateQ(prevState, action, reward, nextState);
        agent.DecayEpsilon();

        try
        {
            agent.SaveQTable(persistentQTablePath);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[RLManager_Game3] Failed to save updated Q-table: " + e.Message);
        }

        CurrentDifficulty = action;

        int recommendedLevel = DifficultyToLevel(action);
        if (recommendedLevel > currentLevelNumber)
            recommendedLevel = currentLevelNumber + 1;
        if (recommendedLevel < currentLevelNumber)
            recommendedLevel = currentLevelNumber;

        result.recommendedLevel = recommendedLevel;
        result.allowNextLevel = (recommendedLevel > currentLevelNumber);

        result.reason =
            "Block " + block.index +
            " | AvgMistakes: " + block.avgMistakes.ToString("0.00") +
            " | AvgAudio: " + block.avgAudioClicks.ToString("0.00") +
            " | AvgHints: " + block.avgHints.ToString("0.00") +
            "\nState: (" + previousDifficulty + ", " + mistakesBucket + ", " + triesBucket + ", " + hintsBucket + ")" +
            "\nAction: " + action +
            "\nDecision: " + (result.allowNextLevel ? "Proceed to next level" : "Repeat level");

        if (logDecisionDetails)
        {
            Debug.Log("[RLManager_Game3] " + result.reason);
            Debug.Log("[RLManager_Game3] Reward: " + reward.ToString("0.000"));
            Debug.Log("[RLManager_Game3] Averages path: " + averagesJsonPath);
            Debug.Log("[RLManager_Game3] Q-table path: " + persistentQTablePath);
        }

        return result;
    }

    private BlocksQueueWrapper LoadQueue(string path)
    {
        try
        {
            string json = File.ReadAllText(path);

            if (string.IsNullOrWhiteSpace(json))
                return null;

            return JsonUtility.FromJson<BlocksQueueWrapper>(json);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[RLManager_Game3] Failed to read averages JSON: " + e.Message);
            return null;
        }
    }

    private float ComputePerformance(float avgMistakes, float avgAudioClicks, float avgHints)
    {
        float perf = 0f;

        if (avgMistakes < 2f) perf += 2f;
        else if (avgMistakes < 6f) perf += 1f;

        if (avgAudioClicks < 3f) perf += 2f;
        else if (avgAudioClicks < 6f) perf += 1f;

        if (avgHints < 1f) perf += 2f;
        else if (avgHints < 4f) perf += 1f;

        return perf / 6f;
    }

    private float ComputeReward(Difficulty previousDifficulty, float perf)
    {
        switch (previousDifficulty)
        {
            case Difficulty.Easy:
                return 0.5f - perf;

            case Difficulty.Medium:
                if (perf > 0.25f && perf < 0.75f)
                    return 0.25f - Mathf.Abs(0.5f - perf);
                else if (perf <= 0.25f)
                    return perf - 0.25f;
                else
                    return 0.75f - perf;

            case Difficulty.Hard:
                return perf - 0.5f;
        }

        return 0f;
    }

    private Difficulty LevelToDifficulty(int levelNumber)
    {
        if (levelNumber <= 1) return Difficulty.Easy;
        if (levelNumber == 2) return Difficulty.Medium;
        return Difficulty.Hard;
    }

    private int DifficultyToLevel(Difficulty difficulty)
    {
        switch (difficulty)
        {
            case Difficulty.Easy: return 1;
            case Difficulty.Medium: return 2;
            case Difficulty.Hard: return 3;
        }

        return 1;
    }
}