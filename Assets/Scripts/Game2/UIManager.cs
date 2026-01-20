using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public Transform leftGroup;
    public Transform rightGroup;
    public GameObject objectPrefab;

    public void DisplayVisualComparisonProblem(VisualComparisonProblem problem, System.Action<bool> onAnswerSelected)
    {
        //clears previous groups
        ClearGroup(leftGroup);
        ClearGroup(rightGroup);

        //creates an object for each of the objects allocated to left and right group
        for (int i = 0; i < problem.leftCount; i++)
            Instantiate(objectPrefab, leftGroup);

        for (int i = 0; i < problem.rightCount; i++)
            Instantiate(objectPrefab, rightGroup);

                    // Add click listeners
        leftGroup.GetComponent<Button>().onClick.RemoveAllListeners();
        rightGroup.GetComponent<Button>().onClick.RemoveAllListeners();

        leftGroup.GetComponent<Button>().onClick.AddListener(() =>
            onAnswerSelected(problem.IsLeftBigger()));

        rightGroup.GetComponent<Button>().onClick.AddListener(() =>
            onAnswerSelected(!problem.IsLeftBigger()));
    }
    
    //destroys each of the images to clear the screen for new question

    void ClearGroup(Transform group)
    {
        foreach (Transform child in group)
            Destroy(child.gameObject);
    }
}
