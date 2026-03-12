using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class APD2 : MonoBehaviour
{
    [Header("Question Pool")]
    public AudioQuestion[] questions;

    [Header("Audio")]
    public AudioSource audioSource;
    [Range(0.5f, 1.0f)] public float slowPitch = 0.75f;

    [Header("Input")]
    public InputField answerInput;
    public Button submitButton;

    [Header("Audio Buttons")]
    public Button playButton;
    public Button slowButton;

    [Header("Correct Popup")]
    public GameObject correctPopup;
    public Button nextButtonCorrect;

    [Header("Incorrect Popup")]
    public GameObject incorrectPopup;
    public Text correctWordText;
    public Button nextButtonIncorrect;

    [Header("Almost There Popup")]
    public GameObject almostTherePopup;
    public Text almostThereWordText;
    public Button almostThereNextButton;

    [Header("Decision Popup (RL Controlled)")]
    public GameObject decisionPopup;
    public Text decisionText;

    [Header("Optional UI")]
    public Text statsText;

    [Header("Decision Settings")]
    public int firstGameQuestions = 20;
    public int nextGamesQuestions = 10;

    // runtime stats
    private int wins = 0;
    private int losses = 0;
    private int normalAudioClicks = 0;
    private int slowAudioClicks = 0;

    private AudioQuestion current;

    private int questionsCompletedThisGame = 0;
    private int currentGameQuestionLimit = 20;
    private int gameNumber = 1;

    private HashSet<int> usedQuestionIndices = new HashSet<int>();
    private bool waitingForDecision = false;

    void Start()
    {
        playButton.onClick.AddListener(PlayNormal);
        slowButton.onClick.AddListener(PlaySlow);
        submitButton.onClick.AddListener(OnSubmit);

        nextButtonCorrect.onClick.AddListener(NextRound);
        nextButtonIncorrect.onClick.AddListener(NextRound);
        almostThereNextButton.onClick.AddListener(NextRound);

        correctPopup.SetActive(false);
        incorrectPopup.SetActive(false);
        almostTherePopup.SetActive(false);
        decisionPopup.SetActive(false);

        StartNewGame(true); // first game
    }

    void StartNewGame(bool isFirstGame)
    {
        questionsCompletedThisGame = 0;
        usedQuestionIndices.Clear();
        waitingForDecision = false;
        decisionPopup.SetActive(false);

        currentGameQuestionLimit = isFirstGame ? firstGameQuestions : nextGamesQuestions;

        // safety in case question pool is smaller than requested count
        if (questions != null && questions.Length < currentGameQuestionLimit)
        {
            Debug.LogWarning("Question pool has fewer questions than this game requires. " +
                             "Questions may repeat because the pool is too small.");
        }

        PrepareNewRound();
    }

    void PrepareNewRound()
    {
        if (waitingForDecision) return;
        if (questions == null || questions.Length == 0) return;

        answerInput.text = "";
        answerInput.ActivateInputField();

        int idx = PickUnusedQuestionIndex();
        current = questions[idx];

        correctPopup.SetActive(false);
        incorrectPopup.SetActive(false);
        almostTherePopup.SetActive(false);

        UpdateStatsUI();
    }

    int PickUnusedQuestionIndex()
    {
        // if all questions in the pool were used already, stop clearing automatically
        // because user said no repeat in same game
        if (usedQuestionIndices.Count >= questions.Length)
        {
            Debug.LogWarning("All available questions in the pool were already used in this game.");
            return 0;
        }

        int idx;
        do
        {
            idx = Random.Range(0, questions.Length);
        } while (usedQuestionIndices.Contains(idx));

        usedQuestionIndices.Add(idx);
        return idx;
    }

    // ---------------- GAME LOGIC ----------------
    void OnSubmit()
    {
        if (waitingForDecision || current == null) return;

        string correctRaw = current.id;
        string correct = Normalize(correctRaw);
        string typed = Normalize(answerInput.text);

        int distExact = Levenshtein(typed, correct);

        string typedP = PhonicsNormalize(typed);
        string correctP = PhonicsNormalize(correct);
        int distPhonics = Levenshtein(typedP, correctP);

        questionsCompletedThisGame++;

        // hide all popups
        if (correctPopup) correctPopup.SetActive(false);
        if (incorrectPopup) incorrectPopup.SetActive(false);
        if (almostTherePopup) almostTherePopup.SetActive(false);

        if (distExact == 0)
        {
            // perfect spelling only
            wins++;
            if (correctPopup) correctPopup.SetActive(true);
        }
        else if (distExact == 1 || distPhonics == 0)
        {
            // 1-letter off OR phonics-equivalent -> Almost There
            losses++;

            if (almostThereWordText)
                almostThereWordText.text = "Almost there!\nCorrect word:\n" + correctRaw;

            if (almostTherePopup) almostTherePopup.SetActive(true);
        }
        else
        {
            // truly incorrect
            losses++;

            if (correctWordText)
                correctWordText.text = "Correct word:\n" + correctRaw;

            if (incorrectPopup) incorrectPopup.SetActive(true);
        }

        UpdateStatsUI();

        if (questionsCompletedThisGame >= currentGameQuestionLimit)
            ShowDecisionPopup();
    }

    void NextRound()
    {
        if (waitingForDecision) return;

        if (questionsCompletedThisGame >= currentGameQuestionLimit)
        {
            ShowDecisionPopup();
            return;
        }

        PrepareNewRound();
    }

    void ShowDecisionPopup()
    {
        waitingForDecision = true;
        audioSource.Stop();

        correctPopup.SetActive(false);
        incorrectPopup.SetActive(false);
        almostTherePopup.SetActive(false);

        decisionText.text =
            "Game " + gameNumber + " complete (" + currentGameQuestionLimit + " questions).\n" +
            "The system is deciding whether to:\n" +
            "• Move to the next level\n" +
            "• Or repeat this level";

        decisionPopup.SetActive(true);
    }

    // RL will call this later
    public void ApplyRLDecision(bool advance)
    {
        decisionPopup.SetActive(false);
        waitingForDecision = false;

        if (advance)
        {
            Debug.Log("Advance to next level");
            gameNumber++;
            StartNewGame(false); // every next game = 10 questions
        }
        else
        {
            Debug.Log("Repeat same level");
            gameNumber++;
            StartNewGame(false); // repeated/new next game also = 10 questions
        }
    }

    // ---------------- AUDIO ----------------
    void PlayNormal()
    {
        if (waitingForDecision || current == null) return;
        normalAudioClicks++;
        Play(current.audioClip, 1f);
    }

    void PlaySlow()
    {
        if (waitingForDecision || current == null) return;
        slowAudioClicks++;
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

    // ---------------- UI ----------------
    void UpdateStatsUI()
    {
        if (statsText == null) return;

        statsText.text =
            "Game: " + gameNumber + "\n" +
            "Wins: " + wins + "\n" +
            "Losses: " + losses + "\n" +
            "Question: " + questionsCompletedThisGame + " / " + currentGameQuestionLimit;
    }

    // ---------------- SPELLING ----------------
    string Normalize(string s)
    {
        s = s.Trim().ToLowerInvariant();
        List<char> chars = new List<char>();
        foreach (char c in s)
            if (char.IsLetterOrDigit(c))
                chars.Add(c);
        return new string(chars.ToArray());
    }

    int Levenshtein(string a, string b)
    {
        int[,] d = new int[a.Length + 1, b.Length + 1];
        for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (int j = 0; j <= b.Length; j++) d[0, j] = j;

        for (int i = 1; i <= a.Length; i++)
            for (int j = 1; j <= b.Length; j++)
                d[i, j] = Mathf.Min(
                    Mathf.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                    d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1)
                );

        return d[a.Length, b.Length];
    }

    string PhonicsNormalize(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";

        // multi-letter first
        s = s.Replace("ph", "f");
        s = s.Replace("ck", "k");

        // ee/ea (long e)
        s = s.Replace("ee", "i");
        s = s.Replace("ea", "i");

        // soft g -> j (only before e,i,y)
        s = s.Replace("gi", "ji");
        s = s.Replace("ge", "je");
        s = s.Replace("gy", "jy");

        // c -> k only before a,o,u
        s = s.Replace("ca", "ka");
        s = s.Replace("co", "ko");
        s = s.Replace("cu", "ku");

        // y -> i only at end
        if (s.EndsWith("y"))
            s = s.Substring(0, s.Length - 1) + "i";

        return s;
    }
}