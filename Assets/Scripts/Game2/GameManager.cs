using UnityEngine;

public class GameManager : MonoBehaviour
{
    public UIManager uiManager;
    //public FeedbackManager feedbackManager;

    void Start()
    {
        GenerateNewProblem();
    }

    //creates a visual problem and displays it to the screen
    void GenerateNewProblem()
    {
        VisualComparisonProblem problem = new VisualComparisonProblem(1,5);
        uiManager.DisplayVisualComparisonProblem(problem, OnAnswerSelected);
    }

    //
    void OnAnswerSelected(bool correct)
    {
        //feedbackManager.ShowFeedback(correct);

        if (correct)
            Debug.Log("Correct!");
        else
            Debug.Log("Wrong!");

        Invoke(nameof(GenerateNewProblem), 0.5f);
    }
}

