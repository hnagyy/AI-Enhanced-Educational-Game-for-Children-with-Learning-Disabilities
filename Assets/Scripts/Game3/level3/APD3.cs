using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class APD3 : MonoBehaviour
{
    [Header("Questions")]
    public AUDIOQUESTION[] questions;

    [Header("Audio")]
    public AudioSource audioSource;
    public Button playAudioButton;

    [Header("Answer Buttons")]
    public Button[] answerButtons = new Button[3];
    public Image[] answerImages = new Image[3];

    [Header("Popups")]
    public GameObject correctPopup;
    public GameObject incorrectPopup;
    public Button nextButtonCorrect;
    public Button nextButtonIncorrect;

    [Header("Game Settings")]
    public int firstGameQuestions = 20;
    public int nextGameQuestions = 10;

    private AUDIOQUESTION currentQuestion;
    private List<AUDIOChoice> shuffledChoices = new List<AUDIOChoice>();

    private HashSet<int> usedQuestions = new HashSet<int>();

    private int gameNumber = 1;
    private int questionLimit;
    private int questionsCompleted = 0;

    private int wins = 0;
    private int losses = 0;

    void Start()
    {
        playAudioButton.onClick.AddListener(PlayAudio);

        answerButtons[0].onClick.AddListener(() => SelectAnswer(0));
        answerButtons[1].onClick.AddListener(() => SelectAnswer(1));
        answerButtons[2].onClick.AddListener(() => SelectAnswer(2));

        nextButtonCorrect.onClick.AddListener(NextQuestion);
        nextButtonIncorrect.onClick.AddListener(NextQuestion);

        correctPopup.SetActive(false);
        incorrectPopup.SetActive(false);

        StartGame(true);
    }

    void StartGame(bool firstGame)
    {
        questionsCompleted = 0;
        usedQuestions.Clear();

        questionLimit = firstGame ? firstGameQuestions : nextGameQuestions;

        LoadQuestion();
    }

    void LoadQuestion()
    {
        correctPopup.SetActive(false);
        incorrectPopup.SetActive(false);

        int index = GetUnusedQuestion();
        currentQuestion = questions[index];

        shuffledChoices = new List<AUDIOChoice>(currentQuestion.choices);
        ShuffleChoices(shuffledChoices);

        for (int i = 0; i < 3; i++)
        {
            answerImages[i].sprite = shuffledChoices[i].picture;
        }
    }

    int GetUnusedQuestion()
    {
        int index;

        do
        {
            index = Random.Range(0, questions.Length);
        }
        while (usedQuestions.Contains(index));

        usedQuestions.Add(index);
        return index;
    }

    void ShuffleChoices(List<AUDIOChoice> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int randomIndex = Random.Range(i, list.Count);

            AUDIOChoice temp = list[i];
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }

    void PlayAudio()
    {
        if (currentQuestion == null) return;

        audioSource.Stop();
        audioSource.clip = currentQuestion.audioClip;
        audioSource.Play();
    }

    void SelectAnswer(int index)
    {
        questionsCompleted++;

        bool correct = shuffledChoices[index].isCorrect;

        if (correct)
        {
            wins++;
            correctPopup.SetActive(true);
        }
        else
        {
            losses++;
            incorrectPopup.SetActive(true);
        }
    }

    void NextQuestion()
    {
        if (questionsCompleted >= questionLimit)
        {
            gameNumber++;

            StartGame(false); // next games are 10 questions
            return;
        }

        LoadQuestion();
    }
}