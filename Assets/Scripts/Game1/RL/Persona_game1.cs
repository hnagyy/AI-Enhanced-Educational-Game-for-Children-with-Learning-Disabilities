using System;
using System.Collections.Generic;
using System.Linq;

public enum Difficulty_game1
{
    Easy,
    Medium,
    Hard
}

public enum PersonaType_game1
{
    Good,
    Bad,
    EasyBiased
}

public struct EpisodeMetrics_game1
{
    public float NumOfMistakes;
    public float TimeTaken;

    public EpisodeMetrics_game1(float numOfMistakes, float timeTaken)
    {
        NumOfMistakes = numOfMistakes;
        TimeTaken = timeTaken;
    }
}

public class Persona_game1
{
    private const int HistorySize = 3;
    private Queue<EpisodeMetrics_game1> history = new Queue<EpisodeMetrics_game1>(HistorySize);

    private Random rng = new Random();

    public Difficulty_game1  Difficulty { get; set; }
    public PersonaType_game1 Type { get; private set; }

    public Persona_game1(Difficulty_game1 difficulty, PersonaType_game1 type)
    {
        Difficulty = difficulty;
        Type       = type;
    }

    // ===== SIMULATE ONE GAME BASED ON PERSONA TYPE =====
    public void SimulateGame()
    {
        float numOfMistakes;
        float timeTaken;


        switch (Type)
        {
            case PersonaType_game1.Good:
                numOfMistakes = RandomRange(0f, 3f);
                timeTaken     = RandomRange(0f, 45f);
                break;


            case PersonaType_game1.Bad:
                numOfMistakes = RandomRange(2f, 10f);
                timeTaken     = RandomRange(0f, 180f);
                break;


            case PersonaType_game1.EasyBiased:
                if (Difficulty == Difficulty_game1.Easy)
                {
                    numOfMistakes = RandomRange(0f, 3f);
                    timeTaken     = RandomRange(0f, 45f);
                }
                else if (Difficulty == Difficulty_game1.Hard)
                {
                    numOfMistakes = RandomRange(2f, 10f);
                    timeTaken     = RandomRange(0f, 112.5f);
                }
              else
                {
                    numOfMistakes = RandomRange(1f, 6f);
                    timeTaken     = RandomRange(0f, 180f);
                }
                break;


            default:
                numOfMistakes = 4f;
                timeTaken     = 50f;
                break;
        }


       RecordEpisode(numOfMistakes, timeTaken);
    }

    // ===== STORE LAST 3 GAMES =====
    private void RecordEpisode(float numOfMistakes, float timeTaken)
    {
        if (history.Count >= HistorySize)
            history.Dequeue();

        history.Enqueue(new EpisodeMetrics_game1(numOfMistakes, timeTaken));
    }

    // ===== AGGREGATED METRICS =====
    public float AvgMistakes =>
        history.Count == 0 ? 0f : history.Average(e => e.NumOfMistakes);

    public float AvgTimeTaken =>
        history.Count == 0 ? 0f : history.Average(e => e.TimeTaken);

    // ===== PERFORMANCE METRIC (0–1) =====
    public float Performance
    {
        get
        {
            float perf = 0f;

            // Accuracy contribution
            if (AvgMistakes < 2f)
                perf += 2f;
            else if (AvgMistakes < 5f)
                perf += 1f;

            // Time contribution
            if (AvgTimeTaken <= 30f)
                perf += 2f;
            else if (AvgTimeTaken <= 60f)
                perf += 1f;

            return perf / 4f; // normalize to [0,1]
        }
    }

    // ===== REWARD FUNCTION =====
    public float GetReward()
    {
        float perf = Performance;
        float reward = 0f;

        switch (Difficulty)
        {
            case Difficulty_game1.Easy:
                // Too easy if perf is high
                reward = 0.5f - perf;
                break;

            case Difficulty_game1.Medium:
                if (perf > 0.25f && perf < 0.75f)
                {
                    // Peak at perf = 0.5
                    reward = 0.25f - MathF.Abs(0.5f - perf);
                }
                else if (perf <= 0.25f)
                {
                    reward = perf - 0.25f;
                }
                else
                {
                    reward = 0.75f - perf;
                }
                break;

            case Difficulty_game1.Hard:
                // Only good if player performs well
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
        Console.WriteLine($"Performance: {Performance:F2}");
        Console.WriteLine($"Reward: {GetReward():F2}");
        Console.WriteLine("------------------------");
    }

    private float RandomRange(float min, float max)
    {
        return min + (float)rng.NextDouble() * (max - min);
    }
}