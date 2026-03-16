using UnityEngine;
using UnityEngine.UI;
using System.Collections;


public class UIManager : MonoBehaviour
{
    //for generating visual comparison problem
    public Transform leftGroup;
    public Transform rightGroup;
    public GameObject applePrefab;


    //for updating character emote
    public Image characterImage; 
    public Sprite[] characterEmotes; //stores the different character emotes

    //for creating milestone popup window
    public Sprite milestoneEmote; //stores the celebration emote
    public GameObject milestonePanel;
    public Image milestonePanelImage;
    public Button milestoneExitButton;//button to close the popup

    //for giving visual feedback
    public Image feedbackImage;
    public Sprite correctSprite;
    public Sprite wrongSprite;

    public GameObject levelUpPopup;
    public Button levelUpButton;
    public Button staySameButton;

    //for displaying progress bar
    public Image[] barIcons = new Image[5];
    public Sprite filledAxe;
    public Sprite transparentAxe; //sprites for when bar is full/not full


    public void DisplayVisualComparisonProblem(VisualComparisonProblem problem, System.Action<bool> onAnswerSelected)
    {
        //clears previous groups
        ClearGroup(leftGroup);
        ClearGroup(rightGroup);

        //creates an object for each of the objects allocated to left and right group
        for (int i = 0; i < problem.leftCount; i++)
            Instantiate(applePrefab, leftGroup);

        for (int i = 0; i < problem.rightCount; i++)
            Instantiate(applePrefab, rightGroup);

                    // Add click listeners
        leftGroup.GetComponent<Button>().onClick.RemoveAllListeners();
        rightGroup.GetComponent<Button>().onClick.RemoveAllListeners();

        leftGroup.GetComponent<Button>().onClick.AddListener(() =>
            onAnswerSelected(problem.IsLeftBigger()));

        rightGroup.GetComponent<Button>().onClick.AddListener(() =>
            onAnswerSelected(!problem.IsLeftBigger()));
    }
    
    //destroys each of the images to clear the screen for new question

    void ClearGroup(Transform group)
    {
        foreach (Transform child in group)
            Destroy(child.gameObject);
    }

    public void UpdateCharacter(int barCount)
    {
        if(barCount>=0 && barCount < characterEmotes.Length)
        {
            characterImage.sprite= characterEmotes[barCount]; //sets the character image to the corresponding emote
        }
    }

    public void DisplayMilestone()
    {
        milestonePanel.SetActive(true);
        milestonePanelImage.sprite=milestoneEmote; //sets the pop up image to the milestone
        milestoneExitButton.onClick.AddListener(CloseMilestonePopup); //closes popup on on click
    }

    public void CloseMilestonePopup()
    {
        milestonePanel.SetActive(false);
    }

    public void DisplayFeedback(bool correct)
    {
        if (correct)
        {
            feedbackImage.sprite=correctSprite;
            StartCoroutine(ShowImageTemporarily(feedbackImage, 1f));
        }
        else if (!correct)
        {
            feedbackImage.sprite=wrongSprite;
            StartCoroutine(ShowImageTemporarily(feedbackImage, 1f));
        }
    }

    public void InitializeUI()
    {
        milestonePanel.SetActive(false);// set panel to false by default
        UpdateCharacter(0);//set character image to inital emote
        feedbackImage.gameObject.SetActive(false); //turn off feedback ui by default

        //initialize bar to be all empty axes
        for(int i=0; i < barIcons.Length; i++)
        {
            barIcons[i].sprite=transparentAxe;
        }
    }

    public void UpdateProgessBar(int barCount)
    {
        int lastFillIndex=barCount-1;// barcount tells you how many correct answers, subtract one since indexing starts at 0
        int firstEmptyIndex=barCount;//because indexing starts at 0, barcount becomes value of 1st empty axe index
        
        for(int i=0; i <= lastFillIndex; i++)
        {
            barIcons[i].sprite=filledAxe;
        }

        for(int i=firstEmptyIndex; i <= 4; i++)
        {
            barIcons[i].sprite=transparentAxe;
        }
    }

    public void RecommendLevelUp()
    {
        levelUpPopup.SetActive(true);
        //levelUpButton.onClick.AddListener(LoadLevel2); 
        staySameButton.onClick.AddListener(DeactivateLevelUpPopup); 
 
    }

    public void DeactivateLevelUpPopup()
    {
        levelUpPopup.SetActive(false);
    }



    //displays an image for set amount of time
    private IEnumerator ShowImageTemporarily(Image image, float duration)
    {
        image.gameObject.SetActive(true);
        yield return new WaitForSeconds(duration);
        image.gameObject.SetActive(false);
    }

    private IEnumerator Delay(float duration)
    {
        yield return new WaitForSeconds(duration);
    }
}
