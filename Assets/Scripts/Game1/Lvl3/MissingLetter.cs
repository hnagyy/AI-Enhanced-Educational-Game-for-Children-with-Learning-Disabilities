using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class MissingLetter : MonoBehaviour
{
    [Header("Stars/Owl Manager")]
    public MatchGameManager matchGameManager;

    [Header("UI")]
    public TMP_Text wordText;                 // shows C _ T
    public TMP_Text feedbackText;             // shows Correct!/Try again!
    public Button[] optionButtons;            // size = 4
    public TMP_Text[] optionButtonTexts;      // size = 4 (text labels inside each button)

    [Header("Words")]
    public string[] words = { "CAT", "DOG", "FROG", "BIRD", "LION", "PANDA", "HOUSE", "FORK", "BOTTLE", "WATER", "PHONE", "ANT", "APPLE", "GIRL", "GIRAFFE", "KITE", "MOUSE"};

    [Header("Timings")]
    public float showFullWordSeconds = 0.6f;   // how long to show full word before next round
    public float wrongMessageSeconds = 0.5f;   // how long to show "Try again!" before restoring blank

    private string currentWord;
    private int missingIndex;
    private char correctLetter;
    private bool waitingForAnswer;

    void Start()
    {
        NextRound();
    }

    public void NextRound()
    {
        if (feedbackText != null) feedbackText.text = "";

        currentWord = words[Random.Range(0, words.Length)].ToUpper();
        missingIndex = Random.Range(0, currentWord.Length);
        correctLetter = currentWord[missingIndex];

        wordText.text = BuildBlankedWord(currentWord, missingIndex);

        // Build 4 options: 1 correct + 3 wrong
        List<char> options = new List<char> { correctLetter };

        while (options.Count < 4)
        {
            char candidate = (char)('A' + Random.Range(0, 26));

            // Avoid duplicates and avoid letters already in the word (optional)
            if (options.Contains(candidate)) continue;
            if (currentWord.Contains(candidate.ToString())) continue;

            options.Add(candidate);
        }

        // Shuffle options
        for (int i = 0; i < options.Count; i++)
        {
            int j = Random.Range(i, options.Count);
            (options[i], options[j]) = (options[j], options[i]);
        }

        // Assign to buttons
        for (int i = 0; i < 4; i++)
        {
            char letter = options[i];
            optionButtonTexts[i].text = letter.ToString();

            optionButtons[i].onClick.RemoveAllListeners();
            optionButtons[i].onClick.AddListener(() => OnOptionChosen(letter));

            optionButtons[i].interactable = true;
        }

        waitingForAnswer = true;
    }

    private void OnOptionChosen(char chosen)
    {
        if (!waitingForAnswer) return;
        waitingForAnswer = false;

        SetButtonsInteractable(false);

        if (chosen == correctLetter)
        {
            // Show full word FIRST (so the letter appears before star animation)
            wordText.text = AddSpaces(currentWord);

            if (feedbackText != null) feedbackText.text = "Correct!";

            matchGameManager.HandleCorrect(() =>
            {
                Invoke(nameof(NextRound), showFullWordSeconds);
            });
        }
        else
        {
            if (feedbackText != null) feedbackText.text = "Try again!";

            matchGameManager.HandleWrong(() =>
            {
                Invoke(nameof(RestoreBlankWordAndUnlock), wrongMessageSeconds);
            });
        }
    }

    private void RestoreBlankWordAndUnlock()
    {
        if (feedbackText != null) feedbackText.text = "";
        wordText.text = BuildBlankedWord(currentWord, missingIndex);

        waitingForAnswer = true;
        SetButtonsInteractable(true);
    }

    private void SetButtonsInteractable(bool value)
    {
        for (int i = 0; i < optionButtons.Length; i++)
            optionButtons[i].interactable = value;
    }

    private string BuildBlankedWord(string w, int blankIndex)
    {
        string s = "";
        for (int i = 0; i < w.Length; i++)
        {
            s += (i == blankIndex) ? "_" : w[i].ToString();
            if (i < w.Length - 1) s += " ";
        }
        return s;
    }

    private string AddSpaces(string w)
    {
        string s = "";
        for (int i = 0; i < w.Length; i++)
        {
            s += w[i];
            if (i < w.Length - 1) s += " ";
        }
        return s;
    }
}