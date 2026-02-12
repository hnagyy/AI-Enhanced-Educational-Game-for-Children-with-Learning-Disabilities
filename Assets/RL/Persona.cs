using System;
using System.Collections.Generic;
using System.Linq;

public enum Difficulty
{
    Easy,
    Medium,
    Hard
}

public enum PersonaType
{
    Good,
    Bad,
    EasyBiased
}

public struct EpisodeMetrics
{
    public float NumOfMistakes;
    public float NumOfTries;
    public float NumOfHints;

    public EpisodeMetrics(float numOfMistakes, float numOfTries, float numOfHints)
    {
        NumOfMistakes = numOfMistakes;
        NumOfTries = numOfTries;
        NumOfHints = numOfHints;
    }
}

public class Persona
{
    private const int HistorySize = 3;
    private Queue<EpisodeMetrics> history = new Queue<EpisodeMetrics>(HistorySize);
    private Random rng = new Random();

    public Difficulty Difficulty { get; set; }
    public PersonaType Type { get; private set; }

    public Persona(Difficulty difficulty, PersonaType type)
    {
        Difficulty = difficulty;
        Type = type;
    }

    // ===== SIMULATE ONE GAME BASED ON PERSONA TYPE =====
    public void SimulateGame()
    {
        float numOfMistakes;
        float numOfTries;
        float numOfHints;

        switch (Type)
        {
            case PersonaType.Good:
                numOfMistakes = RandomRange(0f, 2f);
                numOfTries = RandomRange(0f, 4f);
                numOfHints = RandomRange(0f, 0f);
                break;

            case PersonaType.Bad:
                numOfMistakes = RandomRange(2f, 12f);
                numOfTries = RandomRange(3f, 12f);
                numOfHints = RandomRange(2f, 8f);
                break;

            case PersonaType.EasyBiased:
                if (Difficulty == Difficulty.Easy)
                {
                    numOfMistakes = RandomRange(0f, 2f);
                    numOfTries = RandomRange(0f, 4f);
                    numOfHints = RandomRange(0f, 0f);
                }
                else if (Difficulty == Difficulty.Hard)
                {
                    numOfMistakes = RandomRange(2f, 12f);
                    numOfTries = RandomRange(3f, 12f);
                    numOfHints = RandomRange(2f, 8f);
                }
                else // Medium
                {
                    numOfMistakes = RandomRange(1f, 7f);
                    numOfTries = RandomRange(2f, 8f);
                    numOfHints = RandomRange(1f, 4f);
                }
                break;

            default:
                numOfMistakes = 0f;
                numOfTries = 0f;
                numOfHints = 0f;
                break;
        }

        RecordEpisode(numOfMistakes, numOfTries, numOfHints);
    }

    // ===== STORE LAST 3 GAMES =====
    private void RecordEpisode(float numOfMistakes, float numOfTries, float numOfHints)
    {
        if (history.Count >= HistorySize)
            history.Dequeue();

        history.Enqueue(new EpisodeMetrics(numOfMistakes, numOfTries, numOfHints));
    }

    // ===== AGGREGATED METRICS =====
    public float AvgMistakes => history.Count == 0 ? 0f : history.Average(e => e.NumOfMistakes);
    public float AvgTries => history.Count == 0 ? 0f : history.Average(e => e.NumOfTries);
    public float AvgHints => history.Count == 0 ? 0f : history.Average(e => e.NumOfHints);

    // ===== PERFORMANCE METRIC (0–1) =====
    public float Performance
    {
        get
        {
            float perf = 0f;

            // Mistakes contribution
            if (AvgMistakes < 2f) perf += 2f;
            else if (AvgMistakes < 6f) perf += 1f;

            // Tries contribution
            if (AvgTries < 3f) perf += 2f;
            else if (AvgTries < 6f) perf += 1f;

            // Hints contribution
            if (AvgHints < 1f) perf += 2f;
            else if (AvgHints < 4f) perf += 1f;

            return perf / 6f; // normalize to [0,1]
        }
    }

    // ===== REWARD FUNCTION =====
    public float GetReward()
    {
        float perf = Performance;
        float reward = 0f;

        switch (Difficulty)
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

        return reward;
    }

    // ===== DEBUG PRINT =====
    public void PrintStatus()
    {
        Console.WriteLine("---- Persona Status ----");
        Console.WriteLine($"Type: {Type}");
        Console.WriteLine($"Difficulty: {Difficulty}");
        Console.WriteLine($"AvgMistakes: {AvgMistakes:F2}, AvgTries: {AvgTries:F2}, AvgHints: {AvgHints:F2}");
        Console.WriteLine($"Performance: {Performance:F2}");
        Console.WriteLine($"Reward: {GetReward():F2}");
        Console.WriteLine("------------------------");
    }

    // ===== HELPER =====
    private float RandomRange(float min, float max)
    {
        return min + (float)rng.NextDouble() * (max - min);
    }
}
