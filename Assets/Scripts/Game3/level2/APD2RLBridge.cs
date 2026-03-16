using System;
using System.IO;
using UnityEngine;

[Serializable]
public class RLBlockAvg
{
    public int index;
    public int level;
    public float avgMistakes;
    public float avgAudioClicks;
    public float avgHints;
}

[Serializable]
public class RLBlocksQueueWrapper
{
    public RLBlockAvg previous;
    public RLBlockAvg current;
}

public class APD2RLBridge : MonoBehaviour
{
    [Header("Q-Table")]
    public string qTableFileName = "qtable.json";

    [Header("Debug")]
    public bool logDecisionDetails = true;

    public bool EvaluateDecision(string averagesJsonPath, int currentLevelNumber, out string resultMessage)
    {
        resultMessage = "";

        if (string.IsNullOrEmpty(averagesJsonPath))
        {
            resultMessage = "RL error: averages JSON path is empty. Staying on same level.";
            return false;
        }

        if (!File.Exists(averagesJsonPath))
        {
            resultMessage = "RL error: averages JSON file not found. Staying on same level.\n" + averagesJsonPath;
            return false;
        }

        RLBlocksQueueWrapper averagesData = LoadAverages(averagesJsonPath);
        if (averagesData == null)
        {
            resultMessage = "RL error: could not parse averages JSON. Staying on same level.";
            return false;
        }

        RLBlockAvg blockToUse = averagesData.current != null ? averagesData.current : averagesData.previous;
        if (blockToUse == null)
        {
            resultMessage = "RL warning: no block averages available yet. Staying on same level.";
            return false;
        }

        string qTablePath = Path.Combine(Application.persistentDataPath, qTableFileName);

        if (!File.Exists(qTablePath))
        {
            resultMessage =
                "RL warning: qtable.json not found.\n" +
                "Expected path:\n" + qTablePath + "\n" +
                "Staying on same level.";
            return false;
        }

        QLearningAgentG3L2 agent = new QLearningAgentG3L2();
        agent.LoadQTable(qTablePath);
        agent.epsilon = 0.0f;

        Difficulty currentDifficulty = LevelToDifficulty(currentLevelNumber);

        int mistakesBucket = agent.MistakesBucket(blockToUse.avgMistakes);
        int triesBucket = agent.TriesBucket(blockToUse.avgAudioClicks);
        int hintsBucket = agent.HintsBucket(blockToUse.avgHints);

        var state = (currentDifficulty, mistakesBucket, triesBucket, hintsBucket);
        Difficulty chosenAction = agent.ChooseAction(state);

        bool shouldAdvance = IsAdvanceDecision(currentDifficulty, chosenAction);

        resultMessage =
            "RL decision complete.\n" +
            "Current difficulty: " + currentDifficulty + "\n" +
            "State buckets -> " +
            "Mistakes: " + mistakesBucket + ", " +
            "Tries: " + triesBucket + ", " +
            "Hints: " + hintsBucket + "\n" +
            "Chosen action: " + chosenAction + "\n" +
            "Decision: " + (shouldAdvance ? "Proceed to next level" : "Stay on same level");

        if (logDecisionDetails)
        {
            Debug.Log("[APD2RLBridge] " + resultMessage);
            Debug.Log("[APD2RLBridge] Averages file: " + averagesJsonPath);
            Debug.Log("[APD2RLBridge] Q-table file: " + qTablePath);
        }

        return shouldAdvance;
    }

    private RLBlocksQueueWrapper LoadAverages(string path)
    {
        try
        {
            string json = File.ReadAllText(path);

            if (string.IsNullOrWhiteSpace(json))
                return null;

            return JsonUtility.FromJson<RLBlocksQueueWrapper>(json);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Failed to read RL averages JSON: " + e.Message);
            return null;
        }
    }

    private Difficulty LevelToDifficulty(int levelNumber)
    {
        if (levelNumber <= 1) return Difficulty.Easy;
        if (levelNumber == 2) return Difficulty.Medium;
        return Difficulty.Hard;
    }

    private bool IsAdvanceDecision(Difficulty currentDifficulty, Difficulty chosenAction)
    {
        return (int)chosenAction > (int)currentDifficulty;
    }
}