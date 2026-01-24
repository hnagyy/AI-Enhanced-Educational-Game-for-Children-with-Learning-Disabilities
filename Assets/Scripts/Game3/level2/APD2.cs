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

    [Header("Almost There Popup (1-letter off)")]
    public GameObject almostTherePopup;
    public Text almostThereWordText;
    public Button almostThereNextButton;

    [Header("Decision Popup (RL Controlled)")]
    public GameObject decisionPopup;
    public Text decisionText;

    [Header("Optional UI")]
    public Text statsText;

    [Header("Spelling Check")]
    public bool allowSmallTypos = true;
    [Range(0, 3)] public int maxEditDistance = 1;

    [Header("Decision Settings")]
    public int questionsPerSet = 20;

    // runtime stats
    private int wins = 0;
    private int losses = 0;
    private int normalAudioClicks = 0;
    private int slowAudioClicks = 0;

    private AudioQuestion current;

    // tracking set progress
    private int questionsCompletedThisSet = 0;
    private HashSet<int> usedQuestionIndices = new HashSet<int>();
    private bool waitingForDecision = false;

    void Start()
    {
        if (playButton) playButton.onClick.AddListener(PlayNormal);
        if (slowButton) slowButton.onClick.AddListener(PlaySlow);
        if (submitButton) submitButton.onClick.AddListener(OnSubmit);

        if (nextButtonCorrect) nextButtonCorrect.onClick.AddListener(NextRound);
        if (nextButtonIncorrect) nextButtonIncorrect.onClick.AddListener(NextRound);
        if (almostThereNextButton) almostThereNextButton.onClick.AddListener(NextRound);

        if (correctPopup) correctPopup.SetActive(false);
        if (incorrectPopup) incorrectPopup.SetActive(false);
        if (almostTherePopup) almostTherePopup.SetActive(false);
        if (decisionPopup) decisionPopup.SetActive(false);

        StartNewSet();
    }

    // -------- SET CONTROL --------
    void StartNewSet()
    {
        questionsCompletedThisSet = 0;
        usedQuestionIndices.Clear();
        waitingForDecision = false;

        if (decisionPopup) decisionPopup.SetActive(false);
        PrepareNewRound();
    }

    void PrepareNewRound()
    {
        if (waitingForDecision) return;

        if (answerInput)
        {
            answerInput.text = "";
            answerInput.ActivateInputField();
        }

        if (questions == null || questions.Length == 0)
        {
            Debug.LogWarning("No questions assigned to Level 2.");
            return;
        }

        int idx = PickUnusedQuestionIndex();
        current = questions[idx];

        if (correctPopup) correctPopup.SetActive(false);
        if (incorrectPopup) incorrectPopup.SetActive(false);
        if (almostTherePopup) almostTherePopup.SetActive(false);

        UpdateStatsUI();
    }

    int PickUnusedQuestionIndex()
    {
        if (usedQuestionIndices.Count >= questions.Length)
        {
            // Not enough unique questions → allow reuse
            usedQuestionIndices.Clear();
        }

        int idx;
        do
        {
            idx = Random.Range(0, questions.Length);
        }
        while (usedQuestionIndices.Contains(idx));

        usedQuestionIndices.Add(idx);
        return idx;
    }

    // -------- GAMEPLAY --------
    void OnSubmit()
    {
        if (waitingForDecision || current == null) return;

        string correctRaw = current.id;
        string correct = Normalize(correctRaw);

        string typedRaw = answerInput ? answerInput.text : "";
        string typed = Normalize(typedRaw);

        int dist = Levenshtein(typed, correct);

        // If small typos are allowed, we use your existing tolerance rule for "correct"
        bool isCorrect = IsSpellingCorrect(typed, correct);

        questionsCompletedThisSet++;

        // Always hide all feedback popups first
        if (correctPopup) correctPopup.SetActive(false);
        if (incorrectPopup) incorrectPopup.SetActive(false);
        if (almostTherePopup) almostTherePopup.SetActive(false);

        if (isCorrect)
        {
            wins++;
            if (correctPopup) correctPopup.SetActive(true);
        }
        else
        {
            losses++;

            // Almost there ONLY if exactly 1 letter off
            if (dist == 1)
            {
                if (almostThereWordText)
                    almostThereWordText.text = "Almost there!\nCorrect word:\n" + correctRaw;

                if (almostTherePopup) almostTherePopup.SetActive(true);
            }
            else
            {
                if (correctWordText)
                    correctWordText.text = "Correct word:\n" + correctRaw;

                if (incorrectPopup) incorrectPopup.SetActive(true);
            }
        }

        UpdateStatsUI();

        if (questionsCompletedThisSet >= questionsPerSet)
            ShowDecisionPopup();
    }

    void NextRound()
    {
        if (waitingForDecision) return;

        if (questionsCompletedThisSet >= questionsPerSet)
        {
            ShowDecisionPopup();
            return;
        }

        PrepareNewRound();
    }

    // -------- DECISION POPUP --------
    void ShowDecisionPopup()
    {
        waitingForDecision = true;

        if (audioSource) audioSource.Stop();

        if (correctPopup) correctPopup.SetActive(false);
        if (incorrectPopup) incorrectPopup.SetActive(false);
        if (almostTherePopup) almostTherePopup.SetActive(false);

        if (decisionText)
        {
            decisionText.text =
                "Set complete (20 questions).\n" +
                "The system is deciding whether to:\n" +
                "• Move to the next level\n" +
                "• Or repeat this level";
        }

        if (decisionPopup) decisionPopup.SetActive(true);
    }

    // 🔹 CALL THIS FROM RL LATER
    public void ApplyRLDecision(bool advanceToNextLevel)
    {
        if (decisionPopup) decisionPopup.SetActive(false);
        waitingForDecision = false;

        if (advanceToNextLevel)
        {
            Debug.Log("RL decision: Advance to next level.");
            // SceneManager.LoadScene("Level3");
        }
        else
        {
            Debug.Log("RL decision: Repeat Level 2.");
            StartNewSet(); // regenerates questions
        }
    }

    // -------- AUDIO --------
    void PlayNormal()
    {
        if (waitingForDecision) return;
        normalAudioClicks++;
        Play(current ? current.audioClip : null, 1f);
    }

    void PlaySlow()
    {
        if (waitingForDecision) return;
        slowAudioClicks++;
        Play(current ? current.audioClip : null, slowPitch);
    }

    void Play(AudioClip clip, float pitch)
    {
        if (clip == null || audioSource == null) return;

        audioSource.Stop();
        audioSource.pitch = pitch;
        audioSource.clip = clip;
        audioSource.Play();
    }

    // -------- UI --------
    void UpdateStatsUI()
    {
        if (!statsText) return;

        statsText.text =
            "Wins: " + wins + "\n" +
            "Losses: " + losses + "\n" +
            "Normal Audio: " + normalAudioClicks + "\n" +
            "Slow Audio: " + slowAudioClicks + "\n" +
            "Question: " + questionsCompletedThisSet + " / " + questionsPerSet;
    }

    // -------- SPELLING --------
    string Normalize(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";

        s = s.Trim().ToLowerInvariant();
        while (s.Contains("  ")) s = s.Replace("  ", " ");

        List<char> chars = new();
        foreach (char c in s)
            if (char.IsLetterOrDigit(c) || c == ' ')
                chars.Add(c);

        return new string(chars.ToArray());
    }

    bool IsSpellingCorrect(string typed, string correct)
    {
        if (typed == correct) return true;
        if (!allowSmallTypos) return false;

        int allowed = maxEditDistance;
        if (correct.Length <= 3) allowed = Mathf.Min(allowed, 1);

        return Levenshtein(typed, correct) <= allowed;
    }

    int Levenshtein(string a, string b)
    {
        int n = a.Length;
        int m = b.Length;

        if (n == 0) return m;
        if (m == 0) return n;

        int[,] d = new int[n + 1, m + 1];

        for (int i = 0; i <= n; i++) d[i, 0] = i;
        for (int j = 0; j <= m; j++) d[0, j] = j;

        for (int i = 1; i <= n; i++)
        {
            for (int j = 1; j <= m; j++)
            {
                int cost = (a[i - 1] == b[j - 1]) ? 0 : 1;
                d[i, j] = Mathf.Min(
                    Mathf.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                    d[i - 1, j - 1] + cost
                );
            }
        }

        return d[n, m];
    }
}
