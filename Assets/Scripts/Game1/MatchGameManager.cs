using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using UnityEngine.SceneManagement;


public class MatchGameManager : MonoBehaviour
{
    public TextMeshProUGUI wordText;
    public Button[] imageButtons;
    public List<WordImageData> wordImageDataList;

    private int correctButtonIndex;

    void Start()
    {
        ShowNewQuestion();
    }

    void ShowNewQuestion()
    {
        var data = wordImageDataList[Random.Range(0, wordImageDataList.Count)];
        wordText.text = data.word;

        correctButtonIndex = Random.Range(0, 3);
        for (int i = 0; i < 3; i++)
        {
            if (i == correctButtonIndex)
                imageButtons[i].image.sprite = data.correctImage;
            else
            {
                int wrongIndex = i < correctButtonIndex ? i : i - 1;
                imageButtons[i].image.sprite = data.wrongImages[wrongIndex];
            }
        }
    }


public string correctSceneName = "CorrectAnswer";
public string wrongSceneName = "WrongAnswer";
    public void OnImageClicked(int index)
    {
         if (index == correctButtonIndex)
    {
        Debug.Log("Correct!");
        Debug.Log("Trying to load scene: " + correctSceneName);
        SceneManager.LoadScene(correctSceneName);
    }
    else
    {
        Debug.Log("Wrong!");
        SceneManager.LoadScene(wrongSceneName);
    }
    }
}
