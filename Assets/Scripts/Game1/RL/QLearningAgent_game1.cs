using System;
using System.Collections.Generic;
using System.Linq;

public class QLearningAgent_game1
{
    private Dictionary<(Difficulty_game1, int, int, Difficulty_game1), float> Q =
        new Dictionary<(Difficulty_game1, int, int, Difficulty_game1), float>();

    private Random rng = new Random();

    // Hyperparameters
    private float alpha        = 0.1f;
    private float gamma        = 0f;        // Discount factor is 0 coz we wanna priptize immediate rewards
    public  float epsilon      = 1.0f;      // start fully random
    private float epsilonDecay = 0.99f;     // decay per episode
    private float minEpsilon   = 0.05f;

    private Difficulty_game1[] actions =
    {
        Difficulty_game1.Easy,
        Difficulty_game1.Medium,
        Difficulty_game1.Hard
    };

    // ===== DISCRETIZE METRICS =====
    public int MistakesBucket(float numOfMistakes)
    {
        if (numOfMistakes < 2f) return 2;
        else if (numOfMistakes < 5f) return 1;
        else return 0;
    }

    public int TimeBucket(float time)
    {
        if (time < 30f) return 2;
        else if (time < 60f) return 1;
        else return 0;
    }

    // ===== EPSIOELN-GREEDY ACTION SELECTION =====
    public Difficulty_game1 ChooseAction((Difficulty_game1, int, int) state)
    {
        if (rng.NextDouble() < epsilon)
            return actions[rng.Next(actions.Length)];

        return actions
            .OrderByDescending(a => GetQ(state, a))
            .First();
    }

    // ===== RANDOM ACTION SELECTION =====
    public Difficulty_game1 ChooseRandomAction()
    {
        return actions[rng.Next(actions.Length)];
    }

    // ===== GREEDY ACTION SELECTION =====
    public Difficulty_game1 ChooseGreedyAction()
    {
        return actions[2];
    }

    // ===== Q UPDATE =====
    public void UpdateQ(
        (Difficulty_game1, int, int) state,
        Difficulty_game1 action,
        float reward,
        (Difficulty_game1, int, int) nextState)
    {
        float currentQ = GetQ(state, action);
        float maxNextQ = actions.Max(a => GetQ(nextState, a));

        float newQ = currentQ + alpha * (reward + gamma * maxNextQ - currentQ);
        Q[(state.Item1, state.Item2, state.Item3, action)] = newQ;
    }

    private float GetQ((Difficulty_game1, int, int) state, Difficulty_game1 action)
    {
        return Q.TryGetValue((state.Item1, state.Item2, state.Item3, action), out float val) ? val : 0f;
    }

    // ===== DECAY EPSILON =====
    public void DecayEpsilon()
    {
        epsilon = Math.Max(minEpsilon, epsilon * epsilonDecay);
    }

    public void PrintQTable()
    {
        Console.WriteLine("---- Q TABLE (ORDERED) ----");

        var ordered = Q
            .OrderBy(kvp => kvp.Key.Item1)   // Difficulty
            .ThenBy(kvp => kvp.Key.Item2)    // Mistakes bucket
            .ThenBy(kvp => kvp.Key.Item3)    // Time bucket
            .ThenBy(kvp => kvp.Key.Item4);   // Action

        foreach (var kvp in ordered)
        {
            var (difficulty, acc, time, action) = kvp.Key;
            Console.WriteLine(
                $"State ({difficulty},{acc},{time}) | Action {action} => Q={kvp.Value:F3}"
            );
        }

        Console.WriteLine("---------------------------");
    }

}