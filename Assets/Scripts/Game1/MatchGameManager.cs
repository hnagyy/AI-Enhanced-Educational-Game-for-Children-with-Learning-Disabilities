using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.SceneManagement;

public class MatchGameManager : MonoBehaviour
{
    private int mistakes = 0;
    private int inputCount = 0;
    private int coins = 0;
    public GameObject coinPopupPrefab; // drag prefab here
    public Transform coinUIPosition;   // where coins are displayed
    public TMP_Text coinText;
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

        coins = PlayerPrefs.GetInt("Coins", 0);
        currentStreak = PlayerPrefs.GetInt("CurrentStreak", 0);

        RefreshUI(); // 🔥 THIS FIXES YOUR ISSUE

        if (flyingStar != null)
        {
            flyingStar.gameObject.SetActive(false);
            flyingStar.anchoredPosition = starStartPosition;
        }
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshUI(); // 🔥 ensures stars + owl update every scene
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

        // ✅ Animate ONLY ONCE at correct index
        if (currentStreak < starTargets.Count)
        {
            yield return AnimateStarToSlot(currentStreak);
            currentStreak++;

            PlayerPrefs.SetInt("CurrentStreak", currentStreak);
            PlayerPrefs.Save();
        }

        // ✅ Handle 5-star reset CLEANLY
        if (currentStreak >= starTargets.Count)
        {
            AddCoin(1);
            currentStreak = 0;

            PlayerPrefs.SetInt("CurrentStreak", currentStreak);
            PlayerPrefs.Save();

            // 🔥 Reset visuals immediately
            InitializeStars();
        }

        SetResultImage(currentStreak);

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
        if (inputCount >= 10)
        {
            EvaluateRL();
        }
    }

    void EvaluateRL()
    {
        float timeTaken = Time.time - startTime;

        if (RLManager_Game1.Instance != null)
        {
            var manager = RLManager_Game1.Instance;
            var agent = manager.agent;

            // 1. BUILD PREVIOUS STATE
            Difficulty_game1 prevDifficulty = manager.CurrentDifficulty;
            int mistakeBucket = agent.MistakesBucket(mistakes);
            int timeBucket = agent.TimeBucket(timeTaken);
            var prevState = (prevDifficulty, mistakeBucket, timeBucket);

            // 2. CHOOSE ACTION (NEXT DIFFICULTY)
            Difficulty_game1 action = agent.ChooseAction(prevState);
            manager.CurrentDifficulty = action;
            Debug.Log("Time Taken:" + timeTaken);
            Debug.Log("RL Decision: " + prevDifficulty + " -> " + action);

            // 3. COMPUTE REWARD
            //Perf
            float perf = 0f;

            // Accuracy contribution
            if (mistakes/inputCount < 2f)
                perf += 2f;
            else if (mistakes/inputCount < 5f)
                perf += 1f;

            // Time contribution
            if (timeTaken/inputCount <= 30f)
                perf += 2f;
            else if (timeTaken/inputCount <= 60f)
                perf += 1f;

            perf = perf/4;

            float reward = 0f;

            switch (prevDifficulty)
            {
                case Difficulty_game1.Easy:
                    // Too easy if perf is high
                    reward = 0.5f - perf;
                    break;

                case Difficulty_game1.Medium:
                    if (perf > 0.25f && perf < 0.75f)
                    {
                        // Peak at perf = 0.5
                        reward = 0.25f - Mathf.Abs(0.5f - perf);
                    }
                    else if (perf <= 0.25f)
                    {
                        reward = perf - 0.25f;
                    }
                    else
                    {
                        reward = 0.75f - perf;
                    }
                    break;

                case Difficulty_game1.Hard:
                    // Only good if player performs well
                    reward = perf - 0.5f;
                    break;
            }

            // 4. BUILD NEXT STATE
            var nextState = (
                action,
                agent.MistakesBucket(mistakes/inputCount),
                agent.TimeBucket(timeTaken/inputCount)
            );

            // 5. UPDATE Q
            agent.UpdateQ(prevState, action, reward, nextState);

            // 6. DECAY EPSILON 
            agent.DecayEpsilon();

            // 7. UI FEEDBACK
            if (action > prevDifficulty)
            {
                if (levelUpPopup != null)
                    levelUpPopup.SetActive(true);
            }
            else if (action < prevDifficulty)
            {
                if (levelDownPopup != null)
                    levelDownPopup.SetActive(true);
            }
        }

        // Reset episode stats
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

    void AddCoin(int amount)
    {
        coins += amount;

        PlayerPrefs.SetInt("Coins", coins);
        PlayerPrefs.Save();

        UpdateCoinUI();

        // 🔥 Trigger animation
        StartCoroutine(ShowCoinPopup(amount));
    }

    void UpdateCoinUI()
    {
        if (coinText != null)
        {
            coinText.text = coins.ToString();
        }
    }
    IEnumerator ShowCoinPopup(int amount)
    {
        GameObject popup = Instantiate(coinPopupPrefab, coinUIPosition, false);
        popup.SetActive(true);
        
        popup.transform.localScale = new Vector3(1.5f, 1.5f, 1f);

        TMP_Text text = popup.GetComponentInChildren<TMP_Text>(); 
        text.text = "+" + amount;

        RectTransform rect = popup.GetComponent<RectTransform>();
        CanvasGroup canvasGroup = popup.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = popup.AddComponent<CanvasGroup>();

        Vector3 startPos = rect.anchoredPosition;
        Vector3 endPos = startPos + new Vector3(0, 80f, 0);

        float duration = 1f;
        float t = 0;

        while (t < 1f)
        {
            t += Time.deltaTime / duration;

            rect.anchoredPosition = Vector3.Lerp(startPos, endPos, t);
            canvasGroup.alpha = 1 - t; // fade out

            yield return null;
        }

        Destroy(popup);
    }

    void InitializeStars()
    {
        for (int i = 0; i < starTargets.Count; i++)
        {
            if (starTargets[i] != null)
            {
                // Show filled stars up to currentStreak
                starTargets[i].gameObject.SetActive(i < currentStreak);
            }
        }
    }
    void RefreshUI()
    {
        UpdateCoinUI();
        SetResultImage(currentStreak);

        InitializeStars(); // 🔥 THIS IS THE KEY FIX
    }
}