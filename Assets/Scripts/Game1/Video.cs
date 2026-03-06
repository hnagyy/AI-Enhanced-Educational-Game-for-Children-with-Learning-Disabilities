using UnityEngine;
using UnityEngine.Video;

public class VideoOverlayPlay : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private GameObject overlay; // parent object that contains the dark Image + Play button

    [Header("Options")]
    [SerializeField] private bool showOverlayAgainWhenFinished = true;

    private void Awake()
    {
        if (!videoPlayer)
        {
            Debug.LogError("VideoOverlayPlay: VideoPlayer not assigned.");
            return;
        }

        // Make sure video doesn't start by itself
        videoPlayer.playOnAwake = false;

        // Start with overlay visible
        if (overlay) overlay.SetActive(true);
    }

    private void OnEnable()
    {
        if (videoPlayer)
            videoPlayer.loopPointReached += OnVideoFinished;
    }

    private void OnDisable()
    {
        if (videoPlayer)
            videoPlayer.loopPointReached -= OnVideoFinished;
    }

    public void OnPlayClicked()
    {
        // Hide overlay first (so it disappears immediately)
        if (overlay) overlay.SetActive(false);

        // Restart video from the beginning (good for replays)
        if (videoPlayer)
        {
            videoPlayer.time = 0;
            videoPlayer.Play();
        }
    }

    private void OnVideoFinished(VideoPlayer vp)
    {
        if (!showOverlayAgainWhenFinished) return;

        // Show overlay again so user can replay
        if (overlay) overlay.SetActive(true);

        // Optional: stop so it stays on the last frame or resets (pick what you like)
        // vp.Stop(); // uncomment if you want it to fully stop
    }
}