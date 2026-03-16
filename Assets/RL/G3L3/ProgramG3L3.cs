using System;
using System.IO;
using UnityEngine;

[Serializable]
public class RLDecisionResultG3L3
{
    public DifficultyG3L3 ChosenAction;
    public bool ShouldProceedToNextLevel;
    public float AvgMistakes;
    public float AvgTries;
    public float AvgHints;
}

public static class ProgramG3L3
{
    [Serializable]
    private class BlockAvgG3L3
    {
        public int index;
        public int level;
        public float avgMistakes;
        public float avgTries;
        public float avgHints;
    }

    [Serializable]
    private class BlocksQueueWrapperG3L3
    {
        public BlockAvgG3L3 previous;
        public BlockAvgG3L3 current;
    }

    public static RLDecisionResultG3L3 EvaluateFromAveragesJson(
        string averagesJsonPath,
        string qTablePath,
        DifficultyG3L3 currentDifficulty)
    {
        RLDecisionResultG3L3 result = new RLDecisionResultG3L3
        {
            ChosenAction = currentDifficulty,
            ShouldProceedToNextLevel = false,
            AvgMistakes = 0f,
            AvgTries = 0f,
            AvgHints = 0f
        };

        if (!File.Exists(averagesJsonPath))
        {
            Debug.LogWarning("RL bridge: averages JSON not found at " + averagesJsonPath);
            return result;
        }

        try
        {
            string json = File.ReadAllText(averagesJsonPath);

            if (string.IsNullOrWhiteSpace(json))
            {
                Debug.LogWarning("RL bridge: averages JSON is empty.");
                return result;
            }

            BlocksQueueWrapperG3L3 wrapper = JsonUtility.FromJson<BlocksQueueWrapperG3L3>(json);
            BlockAvgG3L3 block = null;

            if (wrapper != null)
            {
                if (wrapper.current != null)
                    block = wrapper.current;
                else if (wrapper.previous != null)
                    block = wrapper.previous;
            }

            if (block == null)
            {
                Debug.LogWarning("RL bridge: no valid block found in averages JSON.");
                return result;
            }

            result.AvgMistakes = block.avgMistakes;
            result.AvgTries = block.avgTries;
            result.AvgHints = block.avgHints;

            QLearningAgentG3L3 agent = new QLearningAgentG3L3();
            agent.LoadQTable(qTablePath);
            agent.epsilon = 0.0f;

            int mistakesBucket = agent.MistakesBucket(result.AvgMistakes);
            int triesBucket = agent.TriesBucket(result.AvgTries);
            int hintsBucket = agent.HintsBucket(result.AvgHints);

            var state = (currentDifficulty, mistakesBucket, triesBucket, hintsBucket);
            DifficultyG3L3 action = agent.ChooseAction(state);

            result.ChosenAction = action;
            result.ShouldProceedToNextLevel = (action == DifficultyG3L3.Hard);

            return result;
        }
        catch (Exception e)
        {
            Debug.LogWarning("RL bridge failed: " + e.Message);
            return result;
        }
    }
}