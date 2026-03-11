using UnityEngine;

public class RLManager_game1 : MonoBehaviour
{
    public static RLManager_game1 Instance;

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
        int mistakesBucket = agent.MistakesBucket(mistakes);
        int timeBucket = agent.TimeBucket(timeTaken);

        var state = (CurrentDifficulty, mistakesBucket, timeBucket);

        persona.Difficulty = CurrentDifficulty;

        // store the real gameplay data
        //persona.RecordRealEpisode(mistakes, timeTaken);

        float reward = persona.GetReward();

        Difficulty_game1 action = agent.ChooseAction(state);

        var nextState = (action, mistakesBucket, timeBucket);

        agent.UpdateQ(state, action, reward, nextState);

        agent.DecayEpsilon();

        CurrentDifficulty = action;

        Debug.Log("RL_game1 -> Mistakes: " + mistakes +
                  " Time: " + timeTaken +
                  " Reward: " + reward +
                  " Next Difficulty: " + CurrentDifficulty);

        return CurrentDifficulty;
    }
}