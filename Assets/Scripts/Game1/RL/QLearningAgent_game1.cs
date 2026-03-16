using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;

[Serializable]
public class QEntryListWrapper_game1
{
    public List<QEntry_game1> entries = new List<QEntry_game1>();
}

public class QLearningAgent_game1
{
    private Dictionary<(Difficulty_game1, int, int, Difficulty_game1), float> Q =
        new Dictionary<(Difficulty_game1, int, int, Difficulty_game1), float>();

    private System.Random rng = new System.Random();

    private float alpha = 0.1f;
    private float gamma = 0f;
    public float epsilon = 1.0f;
    private float epsilonDecay = 0.99f;
    private float minEpsilon = 0.05f;

    private Difficulty_game1[] actions =
    {
        Difficulty_game1.Easy,
        Difficulty_game1.Medium,
        Difficulty_game1.Hard
    };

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

    public Difficulty_game1 ChooseAction((Difficulty_game1, int, int) state)
    {
        if (rng.NextDouble() < epsilon)
            return actions[rng.Next(actions.Length)];

        return actions.OrderByDescending(a => GetQ(state, a)).First();
    }

    public Difficulty_game1 ChooseRandomAction()
    {
        return actions[rng.Next(actions.Length)];
    }

    public Difficulty_game1 ChooseGreedyAction()
    {
        return actions[2];
    }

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

    public void DecayEpsilon()
    {
        epsilon = Math.Max(minEpsilon, epsilon * epsilonDecay);
    }

    public void SaveQTable(string path)
    {
        QEntryListWrapper_game1 wrapper = new QEntryListWrapper_game1();

        foreach (var kv in Q)
        {
            var (difficulty, mistakes, times, action) = kv.Key;

            wrapper.entries.Add(new QEntry_game1
            {
                Difficulty = difficulty,
                MistakesBucket = mistakes,
                TimeBucket = times,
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
            return;

        string json = File.ReadAllText(path);
        QEntryListWrapper_game1 wrapper = JsonUtility.FromJson<QEntryListWrapper_game1>(json);

        if (wrapper == null || wrapper.entries == null)
            return;

        Q.Clear();

        foreach (var entry in wrapper.entries)
        {
            Q[(entry.Difficulty, entry.MistakesBucket, entry.TimeBucket, entry.Action)] = entry.Value;
        }
    }
}