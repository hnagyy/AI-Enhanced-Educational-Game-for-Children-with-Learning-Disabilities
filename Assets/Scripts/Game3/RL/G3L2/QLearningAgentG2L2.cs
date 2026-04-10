using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class QTableWrapperG3L2
{
    public List<QEntryG3L2> entries = new List<QEntryG3L2>();
}

public class QLearningAgentG3L2
{
    private Dictionary<(Difficulty, int, int, int, Difficulty), float> Q =
        new Dictionary<(Difficulty, int, int, int, Difficulty), float>();

    private System.Random rng = new System.Random();

    // Hyperparameters
    private float alpha = 0.1f;
    private float gamma = 0f;
    public float epsilon = 1.0f;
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

    public int HintsBucket(float numOfHints)
    {
        if (numOfHints < 1f) return 2;
        else if (numOfHints < 4f) return 1;
        else return 0;
    }

    // ===== EPSILON-GREEDY ACTION SELECTION =====
    public Difficulty ChooseAction((Difficulty, int, int, int) state)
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
        Debug.Log("---- Q TABLE (ORDERED) ----");

        var ordered = Q
            .OrderBy(kvp => kvp.Key.Item1)
            .ThenBy(kvp => kvp.Key.Item2)
            .ThenBy(kvp => kvp.Key.Item3)
            .ThenBy(kvp => kvp.Key.Item4)
            .ThenBy(kvp => kvp.Key.Item5);

        foreach (var kvp in ordered)
        {
            var (difficulty, mistakes, tries, hints, action) = kvp.Key;
            Debug.Log(
                $"State ({difficulty},{mistakes},{tries},{hints}) | Action {action} => Q={kvp.Value:F3}"
            );
        }

        Debug.Log("---------------------------");
    }

    // ===== SAVE Q TABLE =====
    public void SaveQTable(string path)
    {
        QTableWrapperG3L2 wrapper = new QTableWrapperG3L2();

        foreach (var kv in Q)
        {
            var (difficulty, mistakes, tries, hints, action) = kv.Key;

            wrapper.entries.Add(new QEntryG3L2
            {
                Difficulty = difficulty,
                MistakesBucket = mistakes,
                TriesBucket = tries,
                HintsBucket = hints,
                Action = action,
                Value = kv.Value
            });
        }

        string json = JsonUtility.ToJson(wrapper, true);
        File.WriteAllText(path, json);
    }

    // ===== LOAD Q TABLE =====
    public void LoadQTable(string path)
{
    if (!File.Exists(path))
        return;

    string json = File.ReadAllText(path);

    if (string.IsNullOrWhiteSpace(json))
        return;

    Q.Clear();

    // Case 1: wrapped format { "entries": [...] }
    QTableWrapperG3L2 wrapper = JsonUtility.FromJson<QTableWrapperG3L2>(json);

    if (wrapper != null && wrapper.entries != null && wrapper.entries.Count > 0)
    {
        foreach (var entry in wrapper.entries)
        {
            Q[(entry.Difficulty,
               entry.MistakesBucket,
               entry.TriesBucket,
               entry.HintsBucket,
               entry.Action)] = entry.Value;
        }

        Debug.Log("Loaded wrapped Q-table entries: " + wrapper.entries.Count);
        return;
    }

    // Case 2: raw array format [ {...}, {...} ]
    try
    {
        string wrappedJson = "{ \"entries\": " + json + " }";
        wrapper = JsonUtility.FromJson<QTableWrapperG3L2>(wrappedJson);

        if (wrapper != null && wrapper.entries != null && wrapper.entries.Count > 0)
        {
            foreach (var entry in wrapper.entries)
            {
                Q[(entry.Difficulty,
                   entry.MistakesBucket,
                   entry.TriesBucket,
                   entry.HintsBucket,
                   entry.Action)] = entry.Value;
            }

            Debug.Log("Loaded raw-array Q-table entries: " + wrapper.entries.Count);
            return;
        }
    }
    catch (Exception e)
    {
        Debug.LogWarning("Failed to parse Q-table: " + e.Message);
    }

    Debug.LogWarning("Q-table loaded 0 entries from: " + path);
}
}
