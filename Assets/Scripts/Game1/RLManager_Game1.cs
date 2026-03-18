using System.IO;
using UnityEngine;

public class RLManager_Game1 : MonoBehaviour
{
    public static RLManager_Game1 Instance;

    public QLearningAgent_game1 agent;

    public Difficulty_game1 CurrentDifficulty = Difficulty_game1.Easy;

    private Difficulty_game1 previousDifficulty;

    private string jsonPath;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);

        agent = new QLearningAgent_game1();
        agent.LoadQTable("G1_qtable_good.json");
        Debug.Log("Loaded Pretrained Easy Biased Weights");

        jsonPath = Path.Combine(Application.persistentDataPath, "player_metrics_game1.json");

        previousDifficulty = CurrentDifficulty;
    }

    public void UpdateMetricsJSON(int mistakes, float elapsedTime, int inputs)
    {
        RLStateData data = new RLStateData();

        data.mistakes = mistakes;
        data.elapsedTime = elapsedTime;
        data.inputs = inputs;
        data.currentDifficulty = CurrentDifficulty.ToString();

        string json = JsonUtility.ToJson(data, true);

        File.WriteAllText(jsonPath, json);
    }

    public Difficulty_game1 ProcessEpisode(int mistakes, float timeTaken)
    {
        // Save old difficulty
        previousDifficulty = CurrentDifficulty;

        int mistakeBucket = agent.MistakesBucket(mistakes);
        int timeBucket = agent.TimeBucket(timeTaken);

        var state = (CurrentDifficulty, mistakeBucket, timeBucket);

        Difficulty_game1 nextDifficulty = agent.ChooseAction(state);

        CurrentDifficulty = nextDifficulty;
        Debug.Log("RL Decision: " + previousDifficulty + " -> " + CurrentDifficulty);

        return nextDifficulty;
    }

    public bool HasDifficultyChanged()
    {
        return previousDifficulty != CurrentDifficulty;
    }
}

[System.Serializable]
public class RLStateData
{
    public int mistakes;
    public float elapsedTime;
    public int inputs;
    public string currentDifficulty;
}