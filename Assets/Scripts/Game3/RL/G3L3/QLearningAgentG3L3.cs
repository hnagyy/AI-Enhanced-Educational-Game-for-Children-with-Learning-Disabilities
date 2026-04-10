using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;

public class QLearningAgentG3L3
{
    private Dictionary<(DifficultyG3L3, int, int, int, DifficultyG3L3), float> Q =
        new Dictionary<(DifficultyG3L3, int, int, int, DifficultyG3L3), float>();

    private System.Random rng = new System.Random();

    private float alpha = 0.1f;
    private float gamma = 0f;

    public float epsilon = 1.0f;
    private float epsilonDecay = 0.99f;
    private float minEpsilon = 0.05f;

    private DifficultyG3L3[] actions =
    {
        DifficultyG3L3.Easy,
        DifficultyG3L3.Medium,
        DifficultyG3L3.Hard
    };

    [Serializable]
    private class QTableWrapper
    {
        public List<QEntryG3L3> entries = new List<QEntryG3L3>();
    }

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

    public DifficultyG3L3 ChooseAction((DifficultyG3L3, int, int, int) state)
    {
        if (rng.NextDouble() < epsilon)
            return actions[rng.Next(actions.Length)];

        return actions.OrderByDescending(a => GetQ(state, a)).First();
    }

    public DifficultyG3L3 ChooseRandomAction()
    {
        return actions[rng.Next(actions.Length)];
    }

    public DifficultyG3L3 ChooseGreedyAction()
    {
        return actions.OrderByDescending(a => GetQ((DifficultyG3L3.Hard, 0, 0, 0), a)).First();
    }

    public void UpdateQ(
        (DifficultyG3L3, int, int, int) state,
        DifficultyG3L3 action,
        float reward,
        (DifficultyG3L3, int, int, int) nextState)
    {
        float currentQ = GetQ(state, action);
        float maxNextQ = actions.Max(a => GetQ(nextState, a));

        float newQ = currentQ + alpha * (reward + gamma * maxNextQ - currentQ);
        Q[(state.Item1, state.Item2, state.Item3, state.Item4, action)] = newQ;
    }

    private float GetQ((DifficultyG3L3, int, int, int) state, DifficultyG3L3 action)
    {
        return Q.TryGetValue((state.Item1, state.Item2, state.Item3, state.Item4, action), out float val)
            ? val
            : 0f;
    }

    public void DecayEpsilon()
    {
        epsilon = Mathf.Max(minEpsilon, epsilon * epsilonDecay);
    }

    public void PrintQTable()
    {
        foreach (var kv in Q.OrderBy(k => k.Key.Item1)
                            .ThenBy(k => k.Key.Item2)
                            .ThenBy(k => k.Key.Item3)
                            .ThenBy(k => k.Key.Item4)
                            .ThenBy(k => k.Key.Item5))
        {
            var key = kv.Key;
            Debug.Log(
                "State (" + key.Item1 + ", " + key.Item2 + ", " + key.Item3 + ", " + key.Item4 + ")" +
                " Action: " + key.Item5 +
                " Q = " + kv.Value
            );
        }
    }

    public void SaveQTable(string path)
    {
        QTableWrapper wrapper = new QTableWrapper();

        foreach (var kv in Q)
        {
            var (difficulty, mistakes, tries, hints, action) = kv.Key;

            wrapper.entries.Add(new QEntryG3L3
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

    public void LoadQTable(string path)
    {
        if (!File.Exists(path))
        {
            Debug.LogWarning("Q-table file not found: " + path);
            return;
        }

        string json = File.ReadAllText(path);

        if (string.IsNullOrWhiteSpace(json))
        {
            Debug.LogWarning("Q-table file is empty: " + path);
            return;
        }

        QTableWrapper wrapper = JsonUtility.FromJson<QTableWrapper>(json);

        if (wrapper == null || wrapper.entries == null)
        {
            Debug.LogWarning("Failed to parse Q-table JSON.");
            return;
        }

        Q.Clear();

        foreach (var entry in wrapper.entries)
        {
            Q[(entry.Difficulty,
               entry.MistakesBucket,
               entry.TriesBucket,
               entry.HintsBucket,
               entry.Action)] = entry.Value;
        }
    }
}