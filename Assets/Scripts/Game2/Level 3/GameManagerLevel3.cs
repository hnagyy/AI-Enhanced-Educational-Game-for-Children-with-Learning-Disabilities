using UnityEngine;
using System.IO;

public class GameManagerLevel3 : MonoBehaviour
{
    public UIManagerLevel3 uiManager;
    //public FeedbackManager feedbackManager;
    public int barCount=0; //tracks if the status of bar that goes up/down with correct/incorrect answer
    public int maxBarCount=5;

    //represents the question type thats chosen for level 2, could be 1 for the comparison Q from lvl1
    //or 2 for the math operation problem introduced in question 2
    public int questionChoice=0;

    public int numberOfGames=0;
    public int numberOfCorrect=0;
    public float startTime;
    public float timeTaken;

    // JSON storage
    private const int BLOCK_SIZE = 10;
    private float totalTimeBlock = 0f;
    private int gamesInBlock = 0;
    private int correctInBlock = 0;
    private int blockIndex = 0;

    private string jsonPath;


    [System.Serializable]
    public class BlockQueue
    {
        public GameBlock previous;
        public GameBlock current;
    }

    private BlockQueue blockQueue = new BlockQueue();

     private RLManagerGame2 rlManager;
    private Difficulty currentDifficulty = Difficulty.Hard; // default
    private Difficulty recommendedDifficulty;
    private string persistentQTablePath;


    void Start()
    {

        Debug.Log("UI Manager: " + uiManager);
        jsonPath = System.IO.Path.Combine(Application.persistentDataPath, "dyscalculia_game_blocks.json");
        // Where the user’s live Q-table will be stored
        //persistentQTablePath = Path.Combine(Application.persistentDataPath, "qtable.json");

        //Debug.Log("QTable path: " + persistentQTablePath);

        // Path to pretrained Q-table in Assets
        //string defaultQTablePath = Path.Combine(Application.dataPath, "JsonGame2/pretrained_qtable.json");

        // Copy pretrained Q-table on first run
        //if (!File.Exists(persistentQTablePath) && File.Exists(defaultQTablePath))
        //{
           // File.Copy(defaultQTablePath, persistentQTablePath);
           // Debug.Log("Copied pretrained Q-table to persistent path for first run.");
        //}

        //rlManager = new RLManagerGame2(persistentQTablePath);

        rlManager = new RLManagerGame2("Qtable_good_g05.json");


        uiManager.InitializeUI();
        GenerateNewProblem();
    }

    //creates a visual problem and displays it to the screen
    void GenerateNewProblem()
    {
        numberOfGames++;

        //remove all question elements(ie buttons text etc) before displaying new problem
        uiManager.ClearQuestionElements();
        
       //update character/progress after result of previous problem
        uiManager.UpdateCharacter(barCount);
        uiManager.UpdateProgressBar(barCount);

        questionChoice= Random.Range(1, 5); //picks either 1/2/3 or 4, 3/4 correspond to q3
        //boosting the odds for getting q3
        if (questionChoice==1){
            VisualComparisonProblem problem = new VisualComparisonProblem(1,9);
            startTime=Time.time;
            uiManager.DisplayVisualComparisonProblem(problem, OnAnswerSelected);
        }
        else if(questionChoice==2){
            MathOperationProblem problem= new MathOperationProblem();
            startTime=Time.time;
            uiManager.DisplayMathOperationProblem(problem, OnAnswerSelected);
        }
        else
        {
            MoneyProblem problem = new MoneyProblem();
            startTime=Time.time;
            uiManager.DisplayMoneyProblem(problem, OnAnswerSelected);
        }

    }

    //
    void OnAnswerSelected(bool correct)
    {
        //feedbackManager.ShowFeedback(correct);
        timeTaken=Time.time-startTime; //calculates time once an answer is selected
        totalTimeBlock += timeTaken;
        gamesInBlock++;

        if (correct)
        {
            correctInBlock++;
            numberOfCorrect++;

        }

        if (correct)
        {
            Debug.Log("Correct!");
            
            barCount++; 
            if (barCount>=maxBarCount)
            {
                Debug.Log("Milestone Reached!");
                uiManager.DisplayMilestone();//trigger milestone animation here
                barCount=0; //reset the barcount
                uiManager.UpdateCharacter(barCount);//resets back to inital emote
                uiManager.UpdateProgressBar(barCount);
            }
            else
            {
                uiManager.DisplayFeedback(correct);
                //uiManager.UpdateCharacter(barCount);
               // uiManager.UpdateProgessBar(barCount); 
            }
        }
        else
        {
            Debug.Log("Wrong!");
            uiManager.DisplayFeedback(correct);
            if (barCount > 0)
            {
               barCount--; 
               //uiManager.UpdateCharacter(barCount);
              // uiManager.UpdateProgessBar(barCount);
            }
        }

         if (gamesInBlock >= BLOCK_SIZE)
        {
            SaveBlock();
        }

        Invoke(nameof(GenerateNewProblem), 1f);
    }

     void SaveBlock()
    {
        blockIndex++;

        GameBlock newBlock = new GameBlock();
        newBlock.blockNumber = blockIndex;
        newBlock.gamesPlayed = gamesInBlock;
        newBlock.correctAnswers = correctInBlock;
        newBlock.averageTime = totalTimeBlock / gamesInBlock;

        // Shift queue
        blockQueue.previous = blockQueue.current;
        blockQueue.current = newBlock;

        // Save JSON
        string json = JsonUtility.ToJson(blockQueue, true);
        System.IO.File.WriteAllText(jsonPath, json);

        Debug.Log("Saved block queue JSON: " + json);

       // --- RL Integration ---
        recommendedDifficulty = rlManager.RecommendNextDifficulty(newBlock, currentDifficulty);
        
        // --- RL: Update Q-table using transition ---
        if (blockQueue.previous != null)
        {
            // Previous state
            var (prevMistakes, prevTime) = GetBuckets(blockQueue.previous);
            var prevState = (currentDifficulty, prevMistakes/BLOCK_SIZE, prevTime/BLOCK_SIZE);

            // Current (next) state
            var (currMistakes, currTime) = GetBuckets(newBlock);
            var nextState = (recommendedDifficulty, currMistakes/BLOCK_SIZE, currTime/BLOCK_SIZE);

            //Perf
            float perf = 0f;

            // Accuracy contribution
            if (prevMistakes/BLOCK_SIZE < 2f)
                perf += 2f;
            else if (prevMistakes/BLOCK_SIZE < 5f)
                perf += 1f;

            // Time contribution
            if (prevTime/BLOCK_SIZE <= 30f)
                perf += 2f;
            else if (prevTime/BLOCK_SIZE <= 60f)
                perf += 1f;

            perf = perf/4;

            float reward = 0f;

            switch (currentDifficulty)
            {
                case Difficulty.Easy:
                    // Too easy if perf is high
                    reward = 0.5f - perf;
                    break;

                case Difficulty.Medium:
                    if (perf > 0.25f && perf < 0.75f)
                    {
                        // Peak at perf = 0.5
                        reward = 0.25f - Mathf.Abs(0.5f - perf);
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

                case Difficulty.Hard:
                    // Only good if player performs well
                    reward = perf - 0.5f;
                    break;
            }

            // Q-learning update
            rlManager.UpdateAgent(prevState, recommendedDifficulty, reward, nextState);
        }

        Debug.Log("RL recommended next difficulty: " + currentDifficulty + "-->" + recommendedDifficulty);

        // Reset counters for next block
        gamesInBlock = 0;
        totalTimeBlock = 0f;
        correctInBlock = 0;

        
        if(recommendedDifficulty == Difficulty.Medium || recommendedDifficulty == Difficulty.Easy)
        {
            uiManager.RecommendLevelDown();
        }
    }


    (int mistakesBucket, int timeBucket) GetBuckets(GameBlock block)
    {
        int mistakes = block.gamesPlayed - block.correctAnswers;
        float timeTaken = block.averageTime;

        int mistakesBucket = 0;
        int timeBucket = 0;

        if (mistakes < 2)
            mistakesBucket = 2;
        else if (mistakes < 5)
            mistakesBucket = 1;
        if (timeTaken < 30f)
            timeBucket = 2;
        else if (timeTaken < 60f)
            timeBucket = 1;

        return (mistakesBucket, timeBucket);
    }


}
