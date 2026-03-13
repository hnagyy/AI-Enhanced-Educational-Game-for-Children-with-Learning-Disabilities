using System;
using UnityEngine;

public class RLManagerGame2
{
    private QLearningAgent_Game2 agent;
    private string qTablePath;

    public RLManagerGame2(string qTablePath)
    {
        agent = new QLearningAgent_Game2();
        this.qTablePath = qTablePath;

        // Load pretrained Q-table if it exists
        agent.LoadQTable(qTablePath);
    }

    // Convert a GameBlock to a state the agent understands
    public (Difficulty, int, int) GetStateFromBlock(GameManager.GameBlock block, Difficulty previousDifficulty = Difficulty.Medium)
    {
        int mistakes = block.gamesPlayed - block.correctAnswers;
        int mistakesBucket = agent.MistakesBucket(mistakes);
        int timeBucket = agent.TimeBucket(block.averageTime);

        return (previousDifficulty, mistakesBucket, timeBucket);
    }

    // Returns the recommended difficulty for the next block
    public Difficulty RecommendNextDifficulty(GameManager.GameBlock block, Difficulty previousDifficulty = Difficulty.Medium)
    {
        var state = GetStateFromBlock(block, previousDifficulty);
        return agent.ChooseAction(state);
    }

    // Optional: update Q-table after receiving reward
    public void UpdateAgent((Difficulty, int, int) state, Difficulty action, float reward, (Difficulty, int, int) nextState)
    {
        agent.UpdateQ(state, action, reward, nextState);
    }

    // Optional: save agent Q-table
    public void SaveQTable()
    {
        agent.SaveQTable(qTablePath);
    }
}