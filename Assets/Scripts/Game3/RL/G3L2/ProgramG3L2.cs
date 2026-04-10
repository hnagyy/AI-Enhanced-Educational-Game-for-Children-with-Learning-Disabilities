using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;

class ProgramG3L2
{
    static void Main()
    {
        // ==============================
        // TEST SETTINGS
        // Start with BAD table first.
        // Then change only these 2 lines:
        // ==============================
        string qTablePath = "qtable_good.json";
        PersonaType personaType = PersonaType.Good;

        int testRounds = 10;
        Difficulty startDifficulty = Difficulty.Medium;

        if (!File.Exists(qTablePath))
        {
            Console.WriteLine("Q-table file not found: " + qTablePath);
            return;
        }

        PersonaG3L2 persona = new PersonaG3L2(startDifficulty, personaType);
        QLearningAgentG3L2 agent = new QLearningAgentG3L2();
        agent.LoadQTable(qTablePath);
        agent.epsilon = 0.0f; // policy only

        Console.WriteLine("========================================");
        Console.WriteLine("G3L2 Q-TABLE VALIDATION RUN");
        Console.WriteLine("Q-table: " + qTablePath);
        Console.WriteLine("Persona: " + personaType);
        Console.WriteLine("Start Difficulty: " + startDifficulty);
        Console.WriteLine("Rounds: " + testRounds);
        Console.WriteLine("========================================");
        Console.WriteLine();

        int stayCount = 0;
        int advanceCount = 0;

        for (int round = 1; round <= testRounds; round++)
        {
            int mistakesBucket = agent.MistakesBucket(persona.AvgMistakes);
            int triesBucket    = agent.TriesBucket(persona.AvgTries);
            int hintsBucket    = agent.HintsBucket(persona.AvgHints);

            var state = (persona.Difficulty, mistakesBucket, triesBucket, hintsBucket);
            Difficulty chosenAction = agent.ChooseAction(state);

            bool shouldAdvance = (int)chosenAction > (int)persona.Difficulty;

            Console.WriteLine(
                $"Round {round} | Diff={persona.Difficulty} | Buckets=({mistakesBucket},{triesBucket},{hintsBucket}) | Action={chosenAction} | {(shouldAdvance ? "Advance" : "Stay")}"
            );

            if (shouldAdvance) advanceCount++;
            else stayCount++;

            // apply action (same as game)
            persona.Difficulty = chosenAction;
            persona.SimulateGame();

            Console.WriteLine(
                $"   AvgM={persona.AvgMistakes:F2} AvgT={persona.AvgTries:F2} AvgH={persona.AvgHints:F2} Reward={persona.GetReward():F2}"
            );

            Console.WriteLine();
        }

        Console.WriteLine("========================================");
        Console.WriteLine("SUMMARY");
        Console.WriteLine("Stay: " + stayCount);
        Console.WriteLine("Advance: " + advanceCount);
        Console.WriteLine("========================================");
    }
}