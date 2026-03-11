using UnityEngine;

public class RLManager_Game1 : MonoBehaviour
{
    public static RLManager_Game1 Instance;

    private QLearningAgent_game1 agent;
    private Persona_game1 persona;

    public Difficulty_game1 CurrentDifficulty = Difficulty_game1.Easy;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        agent = new QLearningAgent_game1();
        persona = new Persona_game1(Difficulty_game1.Easy, PersonaType_game1.Bad);
    }

    public Difficulty_game1 ProcessEpisode(float mistakes, float timeTaken)
    {
        int mistakesBucket = agent.MistakesBucket(persona.AvgMistakes);
        int timeBucket = agent.TimeBucket(persona.AvgTimeTaken);

        var state = (CurrentDifficulty, mistakesBucket, timeBucket);

        persona.Difficulty = CurrentDifficulty;

        // use the existing simulation method
        persona.SimulateGame();

        float reward = persona.GetReward();

        Difficulty_game1 action = agent.ChooseAction(state);

        mistakesBucket = agent.MistakesBucket(persona.AvgMistakes);
        timeBucket = agent.TimeBucket(persona.AvgTimeTaken);

        var nextState = (persona.Difficulty, mistakesBucket, timeBucket);

        agent.UpdateQ(state, action, reward, nextState);

        agent.DecayEpsilon();

        CurrentDifficulty = action;

        Debug.Log(
            "RL_Game1 -> Reward: " + reward +
            " | Next Difficulty: " + CurrentDifficulty
        );

        return CurrentDifficulty;
    }
}