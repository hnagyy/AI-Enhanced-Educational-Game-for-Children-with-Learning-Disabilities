using System.IO;
using System.Globalization;
using System.Collections.Generic;

class Program_game1
{
    static void Main()
    {
        Persona_game1 persona = new Persona_game1(Difficulty_game1.Easy, PersonaType_game1.EasyBiased);
        QLearningAgent_game1 agent = new QLearningAgent_game1();

        List<float> rewardsPerEpisode = new List<float>();

        for (int episode = 0; episode < 1000; episode++)
        {
            int mistakesBucket = agent.MistakesBucket(persona.AvgMistakes);
            int timeBucket = agent.TimeBucket(persona.AvgTimeTaken);
            var state = (persona.Difficulty, mistakesBucket, timeBucket);

            Difficulty_game1 action = agent.ChooseAction(state);
            persona.Difficulty = action;

            persona.SimulateGame();
            float reward = persona.GetReward();
            rewardsPerEpisode.Add(reward);

            mistakesBucket = agent.MistakesBucket(persona.AvgMistakes);
            timeBucket = agent.TimeBucket(persona.AvgTimeTaken);
            var nextState = (persona.Difficulty, mistakesBucket, timeBucket);

            agent.UpdateQ(state, action, reward, nextState);
            agent.DecayEpsilon();
        }

        agent.SaveQTable("qtable_game1.json");
    }
}