using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;

class ProgramG3L2
{
    static void Main()
    {
        PersonaG3L2 persona = new PersonaG3L2(Difficulty.Easy, PersonaType.EasyBiased);
        QLearningAgentG3L2 agent = new QLearningAgentG3L2();
        agent.LoadQTable("qtable.json");

        List<float> rewardsPerEpisode = new List<float>();

        for (int episode = 0; episode < 1000; episode++)
        {
            // Discretize state
            int mistakesBucket = agent.MistakesBucket(persona.AvgMistakes);
            int triesBucket    = agent.TriesBucket(persona.AvgTries);
            int hintsBucket    = agent.HintsBucket(persona.AvgHints);

            var state = (persona.Difficulty, mistakesBucket, triesBucket, hintsBucket);

            // Choose action
            Difficulty action = agent.ChooseAction(state);
            persona.Difficulty = action;

            // Simulate game
            persona.SimulateGame();
            float reward = persona.GetReward();
            rewardsPerEpisode.Add(reward);

            // Next state
            mistakesBucket = agent.MistakesBucket(persona.AvgMistakes);
            triesBucket    = agent.TriesBucket(persona.AvgTries);
            hintsBucket    = agent.HintsBucket(persona.AvgHints);
            
            var nextState = (persona.Difficulty, mistakesBucket, triesBucket, hintsBucket);

            // Learn
            agent.UpdateQ(state, action, reward, nextState);

            // Decay epsilon
            agent.DecayEpsilon();
        }

        List<float> randomRewards = new();
        List<float> greedyRewards = new();
        List<float> qLearnRewards = new();

        PersonaG3L2 randomPersona = new PersonaG3L2(Difficulty.Easy, PersonaType.EasyBiased);
        PersonaG3L2 greedyPersona = new PersonaG3L2(Difficulty.Easy, PersonaType.EasyBiased);
        
        // Freeze exploration
        agent.epsilon = 0.0f;

        int evalEpisodes = 100;

        for (int episode = 0; episode < evalEpisodes; episode++)
        {
            // RANDOM
            randomPersona.Difficulty = agent.ChooseRandomAction();
            randomPersona.SimulateGame();
            randomRewards.Add(randomPersona.GetReward());

            // GREEDY
            greedyPersona.Difficulty = agent.ChooseGreedyAction();
            greedyPersona.SimulateGame();
            greedyRewards.Add(greedyPersona.GetReward());

            // Q-LEARNING (policy only)
            int mistakesBucket = agent.MistakesBucket(persona.AvgMistakes);
            int triesBucket    = agent.TriesBucket(persona.AvgTries);
            int hintsBucket    = agent.HintsBucket(persona.AvgHints);
            
            var state = (persona.Difficulty, mistakesBucket, triesBucket, hintsBucket);
            
            Difficulty action = agent.ChooseAction(state);

            persona.Difficulty = action;
            persona.SimulateGame();
            qLearnRewards.Add(persona.GetReward());
        }

        // Write CSV
        using (var writer = new StreamWriter("policy_rewards.csv"))
        {
            writer.WriteLine("Episode,Random,Greedy,QLearning");

            for (int i = 0; i < randomRewards.Count; i++)
            {
                writer.WriteLine(
                    $"{i}," +
                    $"{randomRewards[i].ToString(CultureInfo.InvariantCulture)}," +
                    $"{greedyRewards[i].ToString(CultureInfo.InvariantCulture)}," +
                    $"{qLearnRewards[i].ToString(CultureInfo.InvariantCulture)}"
                );
            }
        }

        agent.SaveQTable("qtable.json");
    }
}