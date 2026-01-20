using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class APDGameManager : MonoBehaviour
{
    [Header("Question Pool")]
    public AudioQuestion[] questions;
    public int choicesCount = 3;

    [Header("Audio")]
    public AudioSource audioSource;
    [Range(0.5f, 1.0f)] public float slowPitch = 0.75f;

    [Header("UI")]
    public AnswerButton[] answerButtons;
    public Button playButton;
    public Button slowButton;
    public Text feedbackText;

    [Header("Popup")]
    public GameObject correctPopup;   // ✅ NOW INSIDE CLASS
    public Button nextButton;          // ✅ NOW INSIDE CLASS

    private AudioQuestion current;
    private List<AudioQuestion> currentChoices = new();

    void Start()
    {
        playButton.onClick.AddListener(PlayNormal);
        slowButton.onClick.AddListener(PlaySlow);

        correctPopup.SetActive(false);
        nextButton.onClick.AddListener(OnNextPressed);

        PrepareNewRound();
    }

    void OnNextPressed()
    {
        correctPopup.SetActive(false);
        PrepareNewRound();
    }

    void PrepareNewRound()
    {
        if (feedbackText) feedbackText.text = "";

        current = questions[Random.Range(0, questions.Length)];

        currentChoices.Clear();
        currentChoices.Add(current);

        while (currentChoices.Count < choicesCount)
        {
            var candidate = questions[Random.Range(0, questions.Length)];
            if (!currentChoices.Contains(candidate))
                currentChoices.Add(candidate);
        }

        for (int i = 0; i < currentChoices.Count; i++)
        {
            int j = Random.Range(i, currentChoices.Count);
            (currentChoices[i], currentChoices[j]) = (currentChoices[j], currentChoices[i]);
        }

        for (int i = 0; i < answerButtons.Length; i++)
        {
            answerButtons[i].Setup(currentChoices[i], this);
        }
    }

    public void OnChoiceClicked(AudioQuestion chosen)
    {
        bool correct = (chosen == current);
    Debug.Log("Clicked: " + chosen.id + " | Correct: " + current.id + " | isCorrect=" + correct);

    if (correct)
    {
        Debug.Log("SHOW POPUP");
        correctPopup.SetActive(true);
    }
    }

    void PlayNormal()
    {
        Play(current.audioClip, 1f);
    }

    void PlaySlow()
    {
        Play(current.audioClip, slowPitch);
    }

    void Play(AudioClip clip, float pitch)
    {
        if (clip == null) return;

        audioSource.Stop();
        audioSource.pitch = pitch;
        audioSource.clip = clip;
        audioSource.Play();
    }
}
