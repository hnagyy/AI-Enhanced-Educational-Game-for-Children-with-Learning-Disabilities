using System;
using System.Collections.Generic;
using System.Linq;

// ===========================
// ADDED
// WHY: QLearningAgent now can read the SAME JSON your APDGameManager writes
//      (level_blocks_queue.json) and return a recommended next LEVEL.
//      This keeps RL logic OUTSIDE GameManager; GameManager only triggers RL.
// ===========================
using System.IO;
using UnityEngine; // ADDED: for JsonUtility + Debug (Unity project compile)

[Serializable]
public class QEntryListWrapper_game3
{
    public List<QEntryG3L2> entries = new List<QEntryG3L2>();
}

public enum Difficulty
{
    Easy,
    Medium,
    Hard
}
public class QLearningAgent
{
    private Dictionary<(Difficulty, int, int, int, Difficulty), float> Q =
        new Dictionary<(Difficulty, int, int, int, Difficulty), float>();
    
    private (Difficulty, int, int, int)? lastState = null;
    private Difficulty? lastAction = null;


    private System.Random rng = new System.Random();

    // Hyperparameters
    private float alpha = 0.1f;
    private float gamma = 0f;       // prioritize immediate rewards
    public  float epsilon = 0.30f;   // start fully random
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

    // ==========================================================
    // ADDED: JSON -> RL recommendation (reads level_blocks_queue.json)
    // WHY: RLRunner needs ONE function call: pass jsonPath + currentLevel,
    //      get back recommendedLevel + a reason string for the UI.
    // ==========================================================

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

    public int RecommendNextLevelFromJson(string blocksQueuePath, int currentLevel, out string reason)
    {
        reason = "";

        // If file missing or empty -> repeat same level
        if (string.IsNullOrWhiteSpace(blocksQueuePath) || !File.Exists(blocksQueuePath))
        {
            reason = "Queue JSON not found -> repeat level";
            return currentLevel;
        }

        BlocksQueueWrapper wrapper;
        try
        {
            string json = File.ReadAllText(blocksQueuePath);
            wrapper = JsonUtility.FromJson<BlocksQueueWrapper>(json);
        }
        catch (Exception e)
        {
            reason = $"Failed reading/parsing JSON ({e.GetType().Name}) -> repeat level";
            return currentLevel;
        }

        // Use the most recent block (current). If missing, fall back to previous.
        BlockAvg block = wrapper != null && wrapper.current != null ? wrapper.current :
                         wrapper != null ? wrapper.previous : null;

        if (block == null)
        {
            reason = "No block data in JSON -> repeat level";
            return currentLevel;
        }

        // Build RL state from averages written by APDGameManager
        // NOTE: TriesBucket expects "tries" but you don't store tries.
        // ADDED: we approximate tries from avgAudioClicks (more clicks often = more attempts)
        // WHY: Keeps your existing 3-bucket state shape without changing your JSON schema.
        float approxTries = block.avgAudioClicks; // heuristic mapping

        int mistakesBucket = MistakesBucket(block.avgMistakes);
        int triesBucket    = TriesBucket(approxTries);
        int hintsBucket    = HintsBucket(block.avgHints);

        Difficulty currentDiff = LevelToDifficulty(currentLevel);

        var state = (currentDiff, mistakesBucket, triesBucket, hintsBucket);

        // We do NOT want randomness in live gameplay recommendations.
        // ADDED: force greedy choice during recommendation.
        // WHY: Otherwise epsilon exploration could randomly unlock next level.
        float savedEpsilon = epsilon;
        epsilon = 0.0f;

        Difficulty action;
        action = ChooseAction(state);

        epsilon = savedEpsilon;

        int recommendedLevel = DifficultyToLevel(action);

        // You said: user can either repeat SAME level or go NEXT level (not jump multiple).
        // ADDED: clamp so it can only be current or +1.
        // WHY: prevents skipping levels if RL returns Hard from Easy.
        if (recommendedLevel > currentLevel) recommendedLevel = currentLevel + 1;
        if (recommendedLevel < currentLevel) recommendedLevel = currentLevel; // no level-down in this design

        reason =
            $"block#{block.index} L{block.level} | " +
            $"avgMist={block.avgMistakes:0.00}, avgHints={block.avgHints:0.00}, avgAudio={block.avgAudioClicks:0.00} | " +
            $"state=({currentDiff},{mistakesBucket},{triesBucket},{hintsBucket}) -> action={action}";

        // Compute reward from CURRENT block
        float perf = 0f;

        if (block.avgMistakes < 2f) perf += 2f;
        else if (block.avgMistakes < 6f) perf += 1f;

        // Tries (using approxTries)
        if (approxTries < 3f) perf += 2f;
        else if (approxTries < 6f) perf += 1f;

        // Hints
        if (block.avgHints < 1f) perf += 2f;
        else if (block.avgHints < 4f) perf += 1f;

        perf = perf/6;

        float reward = 0f;

        switch (currentDiff)
        {
            case Difficulty.Easy:
                reward = 0.5f - perf;
                break;

            case Difficulty.Medium:
                if (perf > 0.25f && perf < 0.75f)
                    reward = 0.25f - MathF.Abs(0.5f - perf);
                else if (perf <= 0.25f)
                    reward = perf - 0.25f;
                else
                    reward = 0.75f - perf;
                break;

            case Difficulty.Hard:
                reward = perf - 0.5f;
                break;
        }


        // If we have previous state/action → update Q
        if (lastState.HasValue && lastAction.HasValue)
        {
            UpdateQ(lastState.Value, lastAction.Value, reward, state);

            Debug.Log($"Q Update: {lastState.Value} -> {lastAction.Value} | reward={reward} | next={state}");
        }

        // Store current for NEXT update
        lastState = state;
        lastAction = action;


        return recommendedLevel;
    }

    // -------------------------
    // Helpers (Level <-> Difficulty)
    // -------------------------

    private Difficulty LevelToDifficulty(int level)
    {
        // ADDED: mapping assumption
        // WHY: Your game uses "levelNumber" in scenes (1,2,3). RL actions are Difficulty enum.
        if (level <= 1) return Difficulty.Easy;
        if (level == 2) return Difficulty.Medium;
        return Difficulty.Hard;
    }

    private int DifficultyToLevel(Difficulty d)
    {
        if (d == Difficulty.Easy) return 1;
        if (d == Difficulty.Medium) return 2;
        return 3;
    }

    private Difficulty FallbackPolicy(Difficulty current, float avgMistakes, float avgHints)
    {
        // ADDED: simple rule when Q isn't trained:
        // - if mistakes low and hints low -> harder
        // - else stay
        bool doingWell = (avgMistakes < 2f) && (avgHints < 1f);

        if (!doingWell) return current;

        if (current == Difficulty.Easy) return Difficulty.Medium;
        if (current == Difficulty.Medium) return Difficulty.Hard;
        return Difficulty.Hard;
    }

    public void LoadQTable(string path)
    {
        if (!File.Exists(Application.dataPath + "/Resources/" + path))
        {
            Debug.LogWarning("Q-table file not found: " + Application.dataPath + "/Resources/" + path);
            return;
        }

        string json = File.ReadAllText(Application.dataPath + "/Resources/" + path);
        QEntryListWrapper_game3 wrapper =
            JsonUtility.FromJson<QEntryListWrapper_game3>(json);
        if (wrapper == null || wrapper.entries == null)
        {
            Debug.LogError("Failed to parse Q-table JSON.");
            return;
        }
        Q.Clear();

        foreach (var entry in wrapper.entries)
        {
            Q[(entry.Difficulty, entry.MistakesBucket, entry.TriesBucket, entry.HintsBucket, entry.Action)] = entry.Value;
        }
        Debug.Log("Q-table size: " + Q.Count);
    }
}
