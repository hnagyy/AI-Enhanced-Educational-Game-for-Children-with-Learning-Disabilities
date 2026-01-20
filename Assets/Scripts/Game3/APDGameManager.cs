using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System;
using System.IO;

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
    public GameObject correctPopup;
    public Button nextButton;

    [Header("Incorrect Popup")]
    public GameObject incorrectPopup;
    public Text statsText;
    public Button retryButton;

    private AudioQuestion current;
    private List<AudioQuestion> currentChoices = new();

    // ---- Session Summary Analytics ----
    private float totalTimeLevel1 = 0f;
    private int gamesPlayedLevel1 = 0;
    private int winsLevel1 = 0;
    private int lossesLevel1 = 0;
    private int audioButtonPresses = 0;

    // ---- Per-Round Analytics ----
    [System.Serializable]
    private class RoundRecord
    {
        public int roundNumber;
        public float timeSeconds;

        public int mistakes;           // NEW: wrong clicks this round
        public int normalAudioClicks;  // NEW: normal button presses this round
        public int slowAudioClicks;    // NEW: slow button presses this round

        public bool winThisRound;      // true if mistakes == 0
    }

    [System.Serializable]
    private class RoundsWrapper
    {
        public List<RoundRecord> rounds;
    }

    // not readonly so we can load from file
    private List<RoundRecord> roundRecords = new List<RoundRecord>();
    private int roundNumber = 0;

    // per-round trackers
    private float attemptStartTime;
    private float roundTotalTime;

    private int roundMistakes;        // NEW
    private int roundNormalClicks;    // NEW
    private int roundSlowClicks;      // NEW

    void Start()
    {
        LoadRoundsFromFile();

        if (playButton) playButton.onClick.AddListener(PlayNormal);
        if (slowButton) slowButton.onClick.AddListener(PlaySlow);

        if (correctPopup) correctPopup.SetActive(false);
        if (nextButton) nextButton.onClick.AddListener(OnNextPressed);

        if (incorrectPopup) incorrectPopup.SetActive(false);
        if (retryButton) retryButton.onClick.AddListener(OnRetryPressed);

        Debug.Log("Save path: " + Application.persistentDataPath);

        PrepareNewRound();
    }

    void OnNextPressed()
    {
        if (correctPopup) correctPopup.SetActive(false);
        if (incorrectPopup) incorrectPopup.SetActive(false);
        PrepareNewRound();
    }

    void PrepareNewRound()
    {
        // start a NEW round (continues from last saved roundNumber)
        roundNumber++;
        attemptStartTime = Time.time;

        roundTotalTime = 0f;

        // reset per-round counters
        roundMistakes = 0;
        roundNormalClicks = 0;
        roundSlowClicks = 0;

        if (feedbackText) feedbackText.text = "";

        if (questions == null || questions.Length == 0) return;

        current = questions[UnityEngine.Random.Range(0, questions.Length)];

        currentChoices.Clear();
        currentChoices.Add(current);

        while (currentChoices.Count < choicesCount && currentChoices.Count < questions.Length)
        {
            var candidate = questions[UnityEngine.Random.Range(0, questions.Length)];
            if (!currentChoices.Contains(candidate))
                currentChoices.Add(candidate);
        }

        for (int i = 0; i < currentChoices.Count; i++)
        {
            int j = UnityEngine.Random.Range(i, currentChoices.Count);
            (currentChoices[i], currentChoices[j]) = (currentChoices[j], currentChoices[i]);
        }

        RenderCurrentRound();
    }

    public void OnChoiceClicked(AudioQuestion chosen)
    {
        bool correct = (chosen == current);

        float attemptDuration = Time.time - attemptStartTime;

        // per-round totals
        roundTotalTime += attemptDuration;

        // session totals (still "per attempt" like you had)
        totalTimeLevel1 += attemptDuration;
        gamesPlayedLevel1++;

        if (correct)
        {
            winsLevel1++;

            roundRecords.Add(new RoundRecord
            {
                roundNumber = roundNumber,
                timeSeconds = roundTotalTime,

                mistakes = roundMistakes,
                normalAudioClicks = roundNormalClicks,
                slowAudioClicks = roundSlowClicks,

                winThisRound = (roundMistakes == 0)
            });

            UpdateStatsUI();
            if (incorrectPopup) incorrectPopup.SetActive(false);
            if (correctPopup) correctPopup.SetActive(true);
        }
        else
        {
            lossesLevel1++;

            // NEW: mistake count per round
            roundMistakes++;

            UpdateStatsUI();
            if (correctPopup) correctPopup.SetActive(false);
            if (incorrectPopup) incorrectPopup.SetActive(true);

            // start timing next attempt in the SAME round
            attemptStartTime = Time.time;
        }
    }

    void PlayNormal()
    {
        audioButtonPresses++;
        roundNormalClicks++; // NEW
        Play(current ? current.audioClip : null, 1f);
    }

    void PlaySlow()
    {
        audioButtonPresses++;
        roundSlowClicks++;   // NEW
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

    // ---- Session Summary JSON ----
    [System.Serializable]
    private class SessionSummary
    {
        public float avgTimePerGame;
        public int winsLevel1;
        public int lossesLevel1;
        public int audioButtonPresses;
    }

    public string BuildSummaryJson()
    {
        float avgTime = 0f;
        if (gamesPlayedLevel1 > 0)
            avgTime = totalTimeLevel1 / gamesPlayedLevel1;

        SessionSummary summary = new SessionSummary
        {
            avgTimePerGame = avgTime,
            winsLevel1 = winsLevel1,
            lossesLevel1 = lossesLevel1,
            audioButtonPresses = audioButtonPresses
        };

        return JsonUtility.ToJson(summary, true);
    }

    public void SaveSummaryToFile()
    {
        string json = BuildSummaryJson();
        string path = Path.Combine(Application.persistentDataPath, "session_summary.json");
        File.WriteAllText(path, json);
        Debug.Log("Saved summary to: " + path);
    }

    // ---- Per-Round JSON ----
    public string BuildRoundsJson()
    {
        var wrapper = new RoundsWrapper { rounds = roundRecords };
        return JsonUtility.ToJson(wrapper, true);
    }

    public void SaveRoundsToFile()
    {
        string json = BuildRoundsJson();
        string path = Path.Combine(Application.persistentDataPath, "rounds.json");
        File.WriteAllText(path, json);
        Debug.Log("Saved rounds to: " + path);
    }

    void LoadRoundsFromFile()
    {
        string path = Path.Combine(Application.persistentDataPath, "rounds.json");
        if (!File.Exists(path)) return;

        try
        {
            string json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json)) return;

            var wrapper = JsonUtility.FromJson<RoundsWrapper>(json);
            if (wrapper != null && wrapper.rounds != null)
            {
                roundRecords = wrapper.rounds;

                // Continue numbering from last saved round
                if (roundRecords.Count > 0)
                    roundNumber = roundRecords[roundRecords.Count - 1].roundNumber;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Failed to load rounds.json: " + e.Message);
        }
    }

    private void OnApplicationQuit()
    {
        SaveSummaryToFile();
        SaveRoundsToFile();
    }

    private void OnDisable()
    {
        SaveSummaryToFile();
        SaveRoundsToFile();
    }

    void UpdateStatsUI()
    {
        if (statsText != null)
            statsText.text = $"Wins: {winsLevel1}\nLosses: {lossesLevel1}";
    }

    void OnRetryPressed()
    {
        if (incorrectPopup) incorrectPopup.SetActive(false);
        if (correctPopup) correctPopup.SetActive(false);

        attemptStartTime = Time.time;
        RenderCurrentRound();
    }

    void RenderCurrentRound()
    {
        if (answerButtons == null) return;

        int n = Mathf.Min(answerButtons.Length, currentChoices.Count);
        for (int i = 0; i < n; i++)
        {
            if (answerButtons[i] != null)
                answerButtons[i].Setup(currentChoices[i], this);
        }
    }
    public void ResetAnalytics()
{
    // clear in-memory data
    roundRecords.Clear();
    roundNumber = 0;

    totalTimeLevel1 = 0f;
    gamesPlayedLevel1 = 0;
    winsLevel1 = 0;
    lossesLevel1 = 0;
    audioButtonPresses = 0;

    // delete files
    string roundsPath = Path.Combine(Application.persistentDataPath, "rounds.json");
    string summaryPath = Path.Combine(Application.persistentDataPath, "session_summary.json");

    if (File.Exists(roundsPath))
        File.Delete(roundsPath);

    if (File.Exists(summaryPath))
        File.Delete(summaryPath);

    Debug.Log("Analytics reset. JSON files deleted.");
}

}
