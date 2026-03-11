using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class ImageChoiceManager : MonoBehaviour
{
    Difficulty_game1 currentDifficulty;
    public TextMeshProUGUI wordText;
    public Button[] imageButtons;
    public List<WordImageData> questions;

    public MatchGameManager gameManager;

    int correctIndex;

    void Start()
    {
        currentDifficulty = RLManager_Game1.Instance.CurrentDifficulty;
        LoadQuestion();
    }

    void LoadQuestion()
    {
        var data = questions[Random.Range(0, questions.Count)];
        wordText.text = data.word;

        correctIndex = Random.Range(0, imageButtons.Length);

        for (int i = 0; i < imageButtons.Length; i++)
        {
            if (i == correctIndex)
                imageButtons[i].image.sprite = data.correctImage;
            else
            {
                int wrong = i < correctIndex ? i : i - 1;
                imageButtons[i].image.sprite = data.wrongImages[wrong];
            }
        }
    }

    public void OnImageClicked(int index)
    {
        if (index == correctIndex)
            StartCoroutine(CorrectFlow());
        else
            StartCoroutine(WrongFlow());
    }

    IEnumerator CorrectFlow()
    {
        wordText.text = "CORRECT!";

        // ⭐ STAR + OWL STILL HAPPEN HERE
        gameManager.HandleCorrect(() => { });

        yield return new WaitForSeconds(1f);

        LoadQuestion();
    }

    IEnumerator WrongFlow()
    {
        wordText.text = "Try Again...";

        // ⭐ STAR + OWL STILL HAPPEN HERE
        gameManager.HandleWrong(() => { });

        yield return new WaitForSeconds(1f);

        LoadQuestion();
    }
}