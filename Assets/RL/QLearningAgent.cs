using System;
using System.Collections.Generic;
using System.Linq;

public class QLearningAgent
{
    private Dictionary<(Difficulty, int, int, int, Difficulty), float> Q =
        new Dictionary<(Difficulty, int, int, int, Difficulty), float>();

    private Random rng = new Random();

    // Hyperparameters
    private float alpha = 0.1f;
    private float gamma = 0f;       // prioritize immediate rewards
    public  float epsilon = 1.0f;   // start fully random
    private float epsilonDecay = 0.99f;
    private float minEpsilon = 0.05f;

    private Difficulty[] actions = { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard };

    // ===== DISCRETIZE METRICS =====
    public int MistakesBucket(float numOfMistakes)
    {
        if (numOfMistakes < 2f) return 2;
        else if (numOfMistakes < 6f) return 1;
        else return 0;
    }

    public int TriesBucket(float numOfTries)
    {
        if (numOfTries < 3f) return 2;
        else if (numOfTries < 6f) return 1;
        else return 0;
    }

    public int HintsBucket(float numOfHints)   // ✅ fixed
    {
        if (numOfHints < 1f) return 2;
        else if (numOfHints < 4f) return 1;
        else return 0;
    }

    // ===== EPSILON-GREEDY ACTION SELECTION =====
    public Difficulty ChooseAction((Difficulty, int, int, int) state)  // ✅ 4-tuple
    {
        if (rng.NextDouble() < epsilon)
            return actions[rng.Next(actions.Length)];

        return actions.OrderByDescending(a => GetQ(state, a)).First();
    }

    // ===== RANDOM ACTION SELECTION =====
    public Difficulty ChooseRandomAction()
    {
        return actions[rng.Next(actions.Length)];
    }

    // ===== GREEDY ACTION SELECTION =====
    public Difficulty ChooseGreedyAction()
    {
        return actions[2];
    }

    // ===== Q UPDATE =====
    public void UpdateQ(
        (Difficulty, int, int, int) state,
        Difficulty action,
        float reward,
        (Difficulty, int, int, int) nextState)
    {
        float currentQ = GetQ(state, action);
        float maxNextQ = actions.Max(a => GetQ(nextState, a));

        float newQ = currentQ + alpha * (reward + gamma * maxNextQ - currentQ);
        Q[(state.Item1, state.Item2, state.Item3, state.Item4, action)] = newQ;
    }

    private float GetQ((Difficulty, int, int, int) state, Difficulty action)
    {
        return Q.TryGetValue((state.Item1, state.Item2, state.Item3, state.Item4, action), out float val) ? val : 0f;
    }

    // ===== DECAY EPSILON =====
    public void DecayEpsilon()
    {
        epsilon = Math.Max(minEpsilon, epsilon * epsilonDecay);
    }

    // ===== PRINT ORDERED Q TABLE =====
    public void PrintQTable()
    {
        Console.WriteLine("---- Q TABLE (ORDERED) ----");

        var ordered = Q
            .OrderBy(kvp => kvp.Key.Item1)   // Difficulty
            .ThenBy(kvp => kvp.Key.Item2)    // Mistakes bucket
            .ThenBy(kvp => kvp.Key.Item3)    // Tries bucket
            .ThenBy(kvp => kvp.Key.Item4)    // Hints bucket
            .ThenBy(kvp => kvp.Key.Item5);   // Action

        foreach (var kvp in ordered)
        {
            var (difficulty, mistakes, tries, hints, action) = kvp.Key;
            Console.WriteLine(
                $"State ({difficulty},{mistakes},{tries},{hints}) | Action {action} => Q={kvp.Value:F3}"
            );
        }

        Console.WriteLine("---------------------------");
    }
}
