using UnityEngine;

// ===========================
// NEW FILE: RLRunner.cs
// WHY: Keeps RL totally outside APDGameManager.
//      It LISTENS to APDGameManager.OnGameEnded, reads JSON via QLearningAgent,
//      then calls APDGameManager.ApplyRLResult(...).
// ===========================
public class RLRunner : MonoBehaviour
{
    [Header("Scene reference")]
    public APDGameManager gameManager; // assign in Inspector (drag your APDGameManager object)
    private QLearningAgent agent;
    string path = "G3_qtable_bad.json";

    private void Awake()
    {
        agent = new QLearningAgent();
        agent.LoadQTable(path);

        Debug.Log("RLRunner initialized. Loading Q-table from: " + path);
    }

    private void OnEnable()
    {
        // ADDED: subscribe to the event
        // WHY: this is how we "trigger RL" without putting RL in the GameManager.
        APDGameManager.OnGameEnded += HandleGameEnded;
    }

    private void OnDisable()
    {
        APDGameManager.OnGameEnded -= HandleGameEnded;
    }

    private void HandleGameEnded(string jsonPath, int currentLevel)
    {
        if (gameManager == null)
        {
            Debug.LogError("RLRunner: gameManager reference not set in Inspector.");
            return;
        }

        // Call RL to read JSON + recommend next level
        string reason;
        int recommendedLevel = agent.RecommendNextLevelFromJson(jsonPath, currentLevel, out reason);

        bool allowNextLevel = (recommendedLevel > currentLevel);

        // Send the result back to the UI
        gameManager.ApplyRLResult(recommendedLevel, allowNextLevel, reason);
    }
}
