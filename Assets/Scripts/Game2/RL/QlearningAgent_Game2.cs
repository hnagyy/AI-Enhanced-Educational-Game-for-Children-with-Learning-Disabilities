using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;

public class QLearningAgent_Game2
{
    private Dictionary<(Difficulty, int, int, Difficulty), float> Q =
        new Dictionary<(Difficulty, int, int, Difficulty), float>();

    private System.Random rng = new System.Random();

    // Hyperparameters
    private float alpha        = 0.1f;
    private float gamma        = 0f;        // Discount factor is 0 coz we wanna prioritize immediate rewards
    public  float epsilon      = 0.30f;     // start fully random
    private float epsilonDecay = 0.99f;     // decay per episode
    private float minEpsilon   = 0.05f;

    private Difficulty[] actions =
    {
        Difficulty.Easy,
        Difficulty.Medium,
        Difficulty.Hard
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

    // ===== EPSILON-GREEDY ACTION SELECTION =====
    public Difficulty ChooseAction((Difficulty, int, int) state)
    {
        if (rng.NextDouble() < epsilon)
            return actions[rng.Next(actions.Length)];

        return actions
            .OrderByDescending(a => GetQ(state, a))
            .First();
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
        (Difficulty, int, int) state,
        Difficulty action,
        float reward,
        (Difficulty, int, int) nextState)
    {
        float currentQ = GetQ(state, action);
        float maxNextQ = actions.Max(a => GetQ(nextState, a));

        float newQ = currentQ + alpha * (reward + gamma * maxNextQ - currentQ);
        Q[(state.Item1, state.Item2, state.Item3, action)] = newQ;
    }

    private float GetQ((Difficulty, int, int) state, Difficulty action)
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

    // ===== SAVE Q-TABLE =====
    public void SaveQTable(string path)
    {
        var entries = new List<QEntry>();

        foreach (var kv in Q)
        {
            var (difficulty, mistakes, times, action) = kv.Key;

            entries.Add(new QEntry
            {
                Difficulty = difficulty,
                MistakesBucket = mistakes,
                TimeBucket = times,
                Action = action,
                Value = kv.Value
            });
        }

        // Wrap in a simple object for JsonUtility
        string json = JsonUtility.ToJson(new Wrapper { entries = entries }, true);
        File.WriteAllText(path, json);
    }

    public void LoadQTable(string path)
    {
        if (!File.Exists(Application.dataPath + "/Resources/" + path))
        {
            Debug.LogWarning("Q-table file not found: " + Application.dataPath + "/Resources/" + path);
            return;
        }

        string json = File.ReadAllText(Application.dataPath + "/Resources/" + path);
        Debug.Log(Application.dataPath + "/Resources/" + path);
        Wrapper wrapper =
            JsonUtility.FromJson<Wrapper>(json);
        if (wrapper == null || wrapper.entries == null)
        {
            Debug.LogError("Failed to parse Q-table JSON.");
            return;
        }
        Q.Clear();

        foreach (var entry in wrapper.entries)
        {
            Q[(entry.Difficulty, entry.MistakesBucket, entry.TimeBucket, entry.Action)] = entry.Value;
        }
        Debug.Log("Q-table size: " + Q.Count);
    }
    
    // Wrapper class for JsonUtility list serialization
    [Serializable]
    private class Wrapper
    {
        public List<QEntry> entries = new List<QEntry>();
    }
}