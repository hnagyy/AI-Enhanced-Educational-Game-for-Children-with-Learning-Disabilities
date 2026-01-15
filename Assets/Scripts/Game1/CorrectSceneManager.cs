using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

public class CorrectSceneManager : MonoBehaviour
{
    public RectTransform starTransform;
    public Vector2 targetPosition = new Vector2(418, 348); // where the star should end up
    public float moveDuration = 1f;
    public float waitBeforeReturn = 1.5f;
    public string returnSceneName = "MatchGameScene";

    void Start()
    {
        StartCoroutine(PlayStarAnimation());
    }

    IEnumerator PlayStarAnimation()
    {
        Vector2 startPos = starTransform.anchoredPosition;
        float timer = 0f;

        while (timer < moveDuration)
        {
            timer += Time.deltaTime;
            float t = timer / moveDuration;
            starTransform.anchoredPosition = Vector2.Lerp(startPos, targetPosition, t);
            yield return null;
        }

        // Wait briefly at final position
        yield return new WaitForSeconds(waitBeforeReturn);

        // Load the quiz scene again
        SceneManager.LoadScene(returnSceneName);
    }
}
