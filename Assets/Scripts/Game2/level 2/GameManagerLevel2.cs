using UnityEngine;

public class GameManagerLevel2 : MonoBehaviour
{
    public UIManagerLevel2 uiManager;
    //public FeedbackManager feedbackManager;
    public int barCount=0; //tracks if the status of bar that goes up/down with correct/incorrect answer
    public int maxBarCount=5;

    //represents the question type thats chosen for level 2, could be 1 for the comparison Q from lvl1
    //or 2 for the math operation problem introduced in question 2
    public int questionChoice=0;

    void Start()
    {
        uiManager.InitializeUI();
        GenerateNewProblem();
    }

    //creates a visual problem and displays it to the screen
    void GenerateNewProblem()
    {
        //remove all question elements(ie buttons text etc) before displaying new problem
        uiManager.ClearQuestionElements();
        
       //update character/progress after result of previous problem
        uiManager.UpdateCharacter(barCount);
        uiManager.UpdateProgessBar(barCount);

        questionChoice= Random.Range(1, 3); //picks either 1 or 2
        if (questionChoice==1){
            VisualComparisonProblem problem = new VisualComparisonProblem(1,9);
            uiManager.DisplayVisualComparisonProblem(problem, OnAnswerSelected);
        }
        else{
            MathOperationProblem problem= new MathOperationProblem();
            uiManager.DisplayMathOperationProblem(problem, OnAnswerSelected);
        }

    }

    //
    void OnAnswerSelected(bool correct)
    {
        //feedbackManager.ShowFeedback(correct);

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
                uiManager.UpdateProgessBar(barCount);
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
        Invoke(nameof(GenerateNewProblem), 1f);
    }
}
