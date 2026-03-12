using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class AudioGameManager : MonoBehaviour
{
    [Header("UI")]
    public TextMeshProUGUI feedbackText;
    public Button[] answerButtons;
    public TextMeshProUGUI[] answerTexts;

    [Header("Questions")]
    public List<AudioChoiceData> questions;

    [Header("Core Game")]
    public MatchGameManager matchGameManager;

    private AudioChoiceData currentQuestion;
    private int correctButtonIndex;

    private bool inputLocked = false;

    void Start()
    {
        feedbackText.gameObject.SetActive(false);
        LoadQuestion();
    }

    void LoadQuestion()
    {
        if (questions.Count == 0)
        {
            Debug.LogError("AudioGameManager: No questions assigned.");
            return;
        }

        currentQuestion = questions[Random.Range(0, questions.Count)];

        feedbackText.gameObject.SetActive(false);
        inputLocked = false;

        EnableButtons(true);

        // Shuffle answer indices
        List<int> indices = new List<int> { 0, 1, 2 };

        for (int i = 0; i < indices.Count; i++)
        {
            int r = Random.Range(i, indices.Count);
            (indices[i], indices[r]) = (indices[r], indices[i]);
        }

        // Assign answers
        for (int i = 0; i < answerButtons.Length; i++)
        {
            int choiceIndex = indices[i];

            answerTexts[i].text = currentQuestion.choices[choiceIndex];

            int capturedIndex = i;

            answerButtons[i].onClick.RemoveAllListeners();
            answerButtons[i].onClick.AddListener(() => OnAnswerClicked(capturedIndex));

            if (choiceIndex == currentQuestion.correctAnswerIndex)
                correctButtonIndex = i;
        }

        AudioManager.Instance.Play(currentQuestion.audioClip);
    }

    void OnAnswerClicked(int buttonIndex)
    {
        if (inputLocked)
            return;

        inputLocked = true;

        EnableButtons(false);

        if (buttonIndex == correctButtonIndex)
        {
            StartCoroutine(HandleAudioCorrect());
        }
        else
        {
            StartCoroutine(HandleAudioWrong());
        }
    }

    IEnumerator HandleAudioCorrect()
    {
        feedbackText.text = "CORRECT!!";
        feedbackText.gameObject.SetActive(true);

        // Sends input to MatchGameManager (which updates RL)
        matchGameManager.HandleCorrect(() => { });

        yield return new WaitForSeconds(1f);

        feedbackText.gameObject.SetActive(false);

        LoadQuestion();
    }

    IEnumerator HandleAudioWrong()
    {
        feedbackText.text = "Try Again...";
        feedbackText.gameObject.SetActive(true);

        // Sends input to MatchGameManager (which updates RL)
        matchGameManager.HandleWrong(() => { });

        yield return new WaitForSeconds(1f);

        feedbackText.gameObject.SetActive(false);

        LoadQuestion();
    }

    void EnableButtons(bool enable)
    {
        foreach (Button b in answerButtons)
        {
            b.interactable = enable;
        }
    }

    public void ReplayAudio()
    {
        if (currentQuestion == null || currentQuestion.audioClip == null)
        {
            Debug.LogWarning("ReplayAudio: No audio clip.");
            return;
        }

        AudioManager.Instance.Play(currentQuestion.audioClip);
    }
}