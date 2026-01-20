using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

[System.Serializable]
public class AnswerLog
{
    public List<string> recentChoices = new List<string>();
}


public class MatchGameManager : MonoBehaviour
{
    [Header("UI")]
    public TextMeshProUGUI wordText;
    public Button[] imageButtons;
    public List<WordImageData> wordImageDataList;

    [Header("Stars")]
    public RectTransform flyingStar; // animated star
    public Vector2 starStartPosition = new Vector2(-900, 250);
    public float starMoveDuration = 1f;
    public List<RectTransform> starTargetPositions; // 5 star slots
    private int currentStreak = 0;

    [Header("Result Images")]
    public Image resultImage; // always visible
    public List<Sprite> resultSprites; // size = 6 (index 0 to 5)

    private int correctButtonIndex;

    void Start()
    {
        flyingStar.anchoredPosition = starStartPosition;
        flyingStar.gameObject.SetActive(false);

        SetResultImage(0);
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

    public void OnImageClicked(int index)
    {
        if (index == correctButtonIndex)
        {
            Debug.Log("Correct!");
            LogAnswer("Correct");

            if (currentStreak < 5)
            {
                currentStreak++;
                StartCoroutine(HandleCorrectAnswer(currentStreak - 1));
            }
            else
            {
                // Already at max stars: still show feedback, then next question
                StartCoroutine(HandleFinalCorrectAnswer());
            }
        }
        else
        {
            Debug.Log("Wrong!");
            LogAnswer("Wrong");
            if (currentStreak > 0)
            {
                currentStreak--;
                SetResultImage(currentStreak);
            }
            else
            {
                SetResultImage(0);
            }

            StartCoroutine(HandleWrongAnswer());
        }
    }


    IEnumerator HandleCorrectAnswer(int slotIndex)
    {
        wordText.text = "CORRECT!";
        yield return new WaitForSeconds(0.5f);

        yield return StartCoroutine(AnimateStarToSlot(slotIndex));

        yield return new WaitForSeconds(0.5f);
        ShowNewQuestion();
    }

    IEnumerator HandleWrongAnswer()
    {
        wordText.text = "Try Again...";
        yield return new WaitForSeconds(1f);
        ShowNewQuestion();
    }

    IEnumerator AnimateStarToSlot(int slotIndex)
    {
        flyingStar.anchoredPosition = starStartPosition;
        flyingStar.gameObject.SetActive(true);

        Vector2 endPos = starTargetPositions[slotIndex].anchoredPosition;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / starMoveDuration;
            flyingStar.anchoredPosition = Vector2.Lerp(starStartPosition, endPos, t);
            yield return null;
        }

        flyingStar.anchoredPosition = endPos;
        flyingStar.gameObject.SetActive(false);

        SetResultImage(currentStreak);
    }

    void SetResultImage(int index)
    {
        if (index >= 0 && index < resultSprites.Count)
        {
            resultImage.sprite = resultSprites[index];
            resultImage.gameObject.SetActive(true);
        }
        else
        {
            Debug.LogWarning("Result image index out of range: " + index);
        }
    }

    IEnumerator HandleFinalCorrectAnswer()
    {
        wordText.text = "CORRECT!";
        SetResultImage(5); // keep final result image

        yield return new WaitForSeconds(1f);
        ShowNewQuestion();
    }

    private AnswerLog answerLog = new AnswerLog();
private string saveFilePath;

void Awake()
{
    saveFilePath = Application.persistentDataPath + "/recentChoices.json";
}

void LogAnswer(string result)
{
    answerLog.recentChoices.Add(result);

    // Keep only last 3
    if (answerLog.recentChoices.Count > 3)
        answerLog.recentChoices.RemoveAt(0);

    // Save to JSON
    string json = JsonUtility.ToJson(answerLog, true);
    System.IO.File.WriteAllText(saveFilePath, json);

    Debug.Log("Saved recent choices: " + json);
}


}
