using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class MatchGameManager : MonoBehaviour
{
    private int mistakes = 0;
    private int inputCount = 0;

    [Header("RL Popups")]
    public GameObject levelUpPopup;
    public GameObject levelDownPopup;

    private float startTime;

    [Header("Flying Star")]
    public RectTransform flyingStar;
    public Vector2 starStartPosition = new Vector2(-900, 250);
    public float starMoveDuration = 1f;

    [Header("Star Slots (5)")]
    public List<RectTransform> starTargets;

    [Header("Owl / Result Images")]
    public Image resultImage;
    public List<Sprite> resultSprites;

    private int currentStreak = 0;
    private bool isBusy = false;

    void Start()
    {
        startTime = Time.time;

        if (flyingStar != null)
        {
            flyingStar.gameObject.SetActive(false);
            flyingStar.anchoredPosition = starStartPosition;
        }

        currentStreak = 0;
        SetResultImage(0);
    }

    public void HandleCorrect(System.Action onFinished)
    {
        if (isBusy) return;
        StartCoroutine(CorrectFlow(onFinished));
    }

    public void HandleWrong(System.Action onFinished)
    {
        if (isBusy) return;
        StartCoroutine(WrongFlow(onFinished));
    }

    IEnumerator CorrectFlow(System.Action onFinished)
    {
        isBusy = true;

        yield return new WaitForSeconds(0.4f);

        if (currentStreak < starTargets.Count)
        {
            yield return AnimateStarToSlot(currentStreak);
            currentStreak++;
        }

        // If player reaches 5 stars → give diamond and reset stars
        if (currentStreak >= starTargets.Count)
        {
            currentStreak = 0;
        }

        SetResultImage(currentStreak);

        // Register RL input
        RegisterInput(false);

        yield return new WaitForSeconds(0.3f);

        isBusy = false;
        onFinished?.Invoke();
    }

    IEnumerator WrongFlow(System.Action onFinished)
    {
        isBusy = true;

        mistakes++;

        yield return new WaitForSeconds(0.8f);

        if (currentStreak > 0)
            currentStreak--;

        SetResultImage(currentStreak);

        // Register RL input
        RegisterInput(true);

        isBusy = false;
        onFinished?.Invoke();
    }

    void RegisterInput(bool wasMistake)
    {
        inputCount++;

        float elapsed = Time.time - startTime;

        // Update JSON every input
        if (RLManager_Game1.Instance != null)
        {
            RLManager_Game1.Instance.UpdateMetricsJSON(mistakes, elapsed, inputCount);
        }

        // Evaluate RL every 20 inputs
        if (inputCount >= 20)
        {
            EvaluateRL();
        }
    }

    void EvaluateRL()
    {
        float timeTaken = Time.time - startTime;

        if (RLManager_Game1.Instance != null)
        {
            Difficulty_game1 previous =
                RLManager_Game1.Instance.CurrentDifficulty;

            Difficulty_game1 nextDifficulty =
                RLManager_Game1.Instance.ProcessEpisode(mistakes, timeTaken);

            Debug.Log("RL decided difficulty: " + nextDifficulty);

            if (nextDifficulty > previous)
            {
                // LEVEL UP
                if (levelUpPopup != null)
                    levelUpPopup.SetActive(true);
            }
            else if (nextDifficulty < previous)
            {
                // LEVEL DOWN
                if (levelDownPopup != null)
                    levelDownPopup.SetActive(true);
            }
        }

        inputCount = 0;
        mistakes = 0;
        startTime = Time.time;
    }

    IEnumerator AnimateStarToSlot(int slotIndex)
    {
        if (flyingStar == null)
        {
            Debug.LogError("MatchGameManager: flyingStar is not assigned.");
            yield break;
        }

        if (slotIndex < 0 || slotIndex >= starTargets.Count || starTargets[slotIndex] == null)
        {
            Debug.LogError("MatchGameManager: starTargets missing or slotIndex out of range: " + slotIndex);
            yield break;
        }

        RectTransform starParent = flyingStar.parent as RectTransform;
        if (starParent == null)
        {
            Debug.LogError("MatchGameManager: flyingStar parent is not a RectTransform.");
            yield break;
        }

        Vector2 targetLocalPos;
        Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(null, starTargets[slotIndex].position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(starParent, screenPos, null, out targetLocalPos);

        flyingStar.gameObject.SetActive(true);
        flyingStar.anchoredPosition = starStartPosition;

        Vector2 startLocal = starStartPosition;
        Vector2 endLocal = targetLocalPos;

        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.0001f, starMoveDuration);
            flyingStar.anchoredPosition = Vector2.Lerp(startLocal, endLocal, t);
            yield return null;
        }

        flyingStar.anchoredPosition = endLocal;

        flyingStar.gameObject.SetActive(false);
    }

    void SetResultImage(int index)
    {
        if (resultImage == null) return;

        if (index >= 0 && index < resultSprites.Count)
        {
            resultImage.sprite = resultSprites[index];
            resultImage.gameObject.SetActive(true);
        }
        else
        {
            Debug.LogWarning("MatchGameManager: resultSprites index out of range: " + index);
        }
    }
}