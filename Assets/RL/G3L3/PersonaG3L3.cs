using System;
using System.Collections.Generic;
using System.Linq;

public enum DifficultyG3L3
{
    Easy,
    Medium,
    Hard
}

public enum PersonaTypeG3L3
{
    Good,
    Bad,
    EasyBiased
}

public struct EpisodeMetricsG3L3
{
    public float NumOfMistakes;
    public float NumOfTries;
    public float NumOfHints;

    public EpisodeMetricsG3L3(float numOfMistakes, float numOfTries, float numOfHints)
    {
        NumOfMistakes = numOfMistakes;
        NumOfTries = numOfTries;
        NumOfHints = numOfHints;
    }
}

public class PersonaG3L3
{
    private const int HistorySize = 3;
    private Queue<EpisodeMetricsG3L3> history = new Queue<EpisodeMetricsG3L3>(HistorySize);
    private Random rng = new Random();

    public DifficultyG3L3 Difficulty { get; set; }
    public PersonaTypeG3L3 Type { get; private set; }

    public PersonaG3L3(DifficultyG3L3 difficulty, PersonaTypeG3L3 type)
    {
        Difficulty = difficulty;
        Type = type;
    }

    public void SimulateGame()
    {
        float numOfMistakes;
        float numOfTries;
        float numOfHints;

        switch (Type)
        {
            case PersonaTypeG3L3.Good:
                numOfMistakes = RandomRange(0f, 2f);
                numOfTries = RandomRange(0f, 4f);
                numOfHints = RandomRange(0f, 0f);
                break;

            case PersonaTypeG3L3.Bad:
                numOfMistakes = RandomRange(2f, 12f);
                numOfTries = RandomRange(3f, 12f);
                numOfHints = RandomRange(2f, 8f);
                break;

            case PersonaTypeG3L3.EasyBiased:
                if (Difficulty == DifficultyG3L3.Easy)
                {
                    numOfMistakes = RandomRange(0f, 2f);
                    numOfTries = RandomRange(0f, 4f);
                    numOfHints = RandomRange(0f, 0f);
                }
                else if (Difficulty == DifficultyG3L3.Hard)
                {
                    numOfMistakes = RandomRange(2f, 12f);
                    numOfTries = RandomRange(3f, 12f);
                    numOfHints = RandomRange(2f, 8f);
                }
                else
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

    private void RecordEpisode(float numOfMistakes, float numOfTries, float numOfHints)
    {
        if (history.Count >= HistorySize)
            history.Dequeue();

        history.Enqueue(new EpisodeMetricsG3L3(numOfMistakes, numOfTries, numOfHints));
    }

    public float AvgMistakes => history.Count == 0 ? 0f : history.Average(e => e.NumOfMistakes);
    public float AvgTries => history.Count == 0 ? 0f : history.Average(e => e.NumOfTries);
    public float AvgHints => history.Count == 0 ? 0f : history.Average(e => e.NumOfHints);

    public float Performance
    {
        get
        {
            float perf = 0f;

            if (AvgMistakes < 2f) perf += 2f;
            else if (AvgMistakes < 6f) perf += 1f;

            if (AvgTries < 3f) perf += 2f;
            else if (AvgTries < 6f) perf += 1f;

            if (AvgHints < 1f) perf += 2f;
            else if (AvgHints < 4f) perf += 1f;

            return perf / 6f;
        }
    }

    public float GetReward()
    {
        float perf = Performance;
        float reward = 0f;

        switch (Difficulty)
        {
            case DifficultyG3L3.Easy:
                reward = 0.5f - perf;
                break;

            case DifficultyG3L3.Medium:
                if (perf > 0.25f && perf < 0.75f)
                    reward = 0.25f - MathF.Abs(0.5f - perf);
                else if (perf <= 0.25f)
                    reward = perf - 0.25f;
                else
                    reward = 0.75f - perf;
                break;

            case DifficultyG3L3.Hard:
                reward = perf - 0.5f;
                break;
        }

        return reward;
    }

    private float RandomRange(float min, float max)
    {
        return min + (float)rng.NextDouble() * (max - min);
    }
}