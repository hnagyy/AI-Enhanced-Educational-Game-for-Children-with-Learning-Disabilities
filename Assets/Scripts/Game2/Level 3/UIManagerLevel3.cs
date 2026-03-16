using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class UIManagerLevel3 : MonoBehaviour
{
    //for generating visual comparison problem
    public Transform leftGroup, rightGroup;
    public GameObject applePrefab;
    public TextMeshProUGUI q1Text;

    //for generating math operation problem

    public Transform leftGroupQ2, rightGroup2;
    public GameObject purpleGemPrefab;

    public Button q2Option1, q2Option2, q2Option3;
    public TextMeshProUGUI q2Option1Text, q2Option2Text, q2Option3Text, q2Text, q2SignText;

    //for generating money problem
    public Transform q3Group1, q3Group2, q3Group3;
    public Button q3Option1, q3Option2, q3Option3;
    public TextMeshProUGUI q3Option1Text, q3Option2Text, q3Option3Text, q3Text, q3SignText, q3SignText2;
    public GameObject dimePrefab, nickelPrefab, quarterPrefab,looniePrefab, dollar5Prefab, dollar10Prefab, dollar20Prefab, dollar100Prefab;

    //dictionary for mapping the prefab to the moneytype 
    private Dictionary<string, GameObject> prefabMapping;
    
    void Awake(){
    prefabMapping= new Dictionary<string, GameObject>()
    {
        {"nickel", nickelPrefab},
        {"dime", dimePrefab},
        {"quarter", quarterPrefab},
        {"loonie", looniePrefab},
        {"5 dollar bill", dollar5Prefab},
        {"10 dollar bill", dollar10Prefab},
        {"20 dollar bill", dollar20Prefab},
        {"100 dollar bill", dollar100Prefab}
    };
    }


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

        //RL feedback
    public GameObject levelDownPopup;
    public Button levelDownButton, dontLevelDownButton;

    //for displaying progress bar
    public Image[] barIcons = new Image[5];
    public Sprite filledAxe;
    public Sprite transparentAxe; //sprites for when bar is full/not full


    public void DisplayVisualComparisonProblem(VisualComparisonProblem problem, System.Action<bool> onAnswerSelected)
    {
        ActivateQ1Elements();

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
    
    public void DisplayMathOperationProblem(MathOperationProblem problem, System.Action<bool> onAnswerSelected)
    {
        ActivateQ2Elements(problem);
        //clear previous groups in case it hasnt been cleared yet
        ClearGroup(leftGroupQ2);
        ClearGroup(rightGroup2);

        for(int i=0; i < problem.leftCount; i++)
            Instantiate(purpleGemPrefab, leftGroupQ2);

        for(int i=0; i<problem.rightCount; i++)
            Instantiate(purpleGemPrefab, rightGroup2);


        //set the values for the 3 button options

        int x= Random.Range(1, 4);
        int wrongAnswer1= 1;
        int wrongAnswer2=1;
        //ensures none of the options are the same
        while(problem.answer==wrongAnswer1 || problem.answer==wrongAnswer2 || wrongAnswer1 == wrongAnswer2)
        {
            wrongAnswer1=Random.Range(1, 10);
            wrongAnswer2=Random.Range(1,10);
        }
        if (x == 1)
        {
            q2Option1Text.text=problem.answer.ToString();
            q2Option2Text.text=wrongAnswer1.ToString();
            q2Option3Text.text=wrongAnswer2.ToString();
        }
        else if (x == 2)
        {
            q2Option2Text.text=problem.answer.ToString();
            q2Option1Text.text=wrongAnswer1.ToString();
            q2Option3Text.text=wrongAnswer2.ToString(); 
        }
        else if (x == 3)
        {
            q2Option3Text.text=problem.answer.ToString();
            q2Option2Text.text=wrongAnswer1.ToString();
            q2Option1Text.text=wrongAnswer2.ToString();
        }

        q2Option1.GetComponent<Button>().onClick.RemoveAllListeners();
        q2Option2.GetComponent<Button>().onClick.RemoveAllListeners();
        q2Option3.GetComponent<Button>().onClick.RemoveAllListeners();

        q2Option1.GetComponent<Button>().onClick.AddListener(() =>
            onAnswerSelected(problem.IsCorrect(int.Parse(q2Option1Text.text))));
        
        q2Option2.GetComponent<Button>().onClick.AddListener(() =>
            onAnswerSelected(problem.IsCorrect(int.Parse(q2Option2Text.text))));

        q2Option3.GetComponent<Button>().onClick.AddListener(() =>
            onAnswerSelected(problem.IsCorrect(int.Parse(q2Option3Text.text))));
        


        
    }

    public void DisplayMoneyProblem(MoneyProblem problem, System.Action<bool> onAnswerSelected)
    {
        ActivateQ3Elements();

        ClearGroup(q3Group1);
        ClearGroup(q3Group2);
        ClearGroup(q3Group3);

        //fill in groups for each chosen money type
        for(int i=0; i < problem.chosenMonies[0].count; i++)
            Instantiate(prefabMapping[problem.chosenMonies[0].type], q3Group1);

        for(int i=0; i < problem.chosenMonies[1].count; i++)
            Instantiate(prefabMapping[problem.chosenMonies[1].type], q3Group2);

        for(int i=0; i < problem.chosenMonies[2].count; i++)
            Instantiate(prefabMapping[problem.chosenMonies[2].type], q3Group3);


       
        double wrongAnswer1=1;
        double wrongAnswer2=1;
        do{
        wrongAnswer1 = System.Math.Round(problem.result + Random.Range(-40f, 40f), 2);
        wrongAnswer2 = System.Math.Round(problem.result + Random.Range(-40f, 40f), 2);
        }while((System.Math.Abs(wrongAnswer1-problem.result)<0.01f) || (System.Math.Abs(wrongAnswer2-problem.result)<0.01f) || (System.Math.Abs(wrongAnswer1-wrongAnswer2)<0.01f));

        //set values for 3 button options
        int correctLocation= Random.Range(1, 4);

        if (correctLocation == 1){
            q3Option1Text.text=problem.result.ToString();
            q3Option2Text.text=wrongAnswer1.ToString();
            q3Option3Text.text=wrongAnswer2.ToString();
        }
        else if( correctLocation == 2)
        {
            q3Option2Text.text=problem.result.ToString();
            q3Option1Text.text=wrongAnswer1.ToString();
            q3Option3Text.text=wrongAnswer2.ToString();
        }
        else
        {
            q3Option3Text.text=problem.result.ToString();
            q3Option2Text.text=wrongAnswer1.ToString();
            q3Option1Text.text=wrongAnswer2.ToString();
        }

        q3Option1.GetComponent<Button>().onClick.RemoveAllListeners();
        q3Option2.GetComponent<Button>().onClick.RemoveAllListeners();
        q3Option3.GetComponent<Button>().onClick.RemoveAllListeners();

        q3Option1.GetComponent<Button>().onClick.AddListener(() =>
            onAnswerSelected(problem.isCorrect(double.Parse(q3Option1Text.text))));
        
        q3Option2.GetComponent<Button>().onClick.AddListener(() =>
            onAnswerSelected(problem.isCorrect(double.Parse(q3Option2Text.text))));

        q3Option3.GetComponent<Button>().onClick.AddListener(() =>
            onAnswerSelected(problem.isCorrect(double.Parse(q3Option3Text.text))));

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

        milestoneExitButton.onClick.RemoveAllListeners();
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

    public void UpdateProgressBar(int barCount)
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

    public void ClearQuestionElements()
    {
        //deactivatign q1 elements
        ClearGroup(leftGroup);
        ClearGroup(rightGroup);
        leftGroup.gameObject.SetActive(false);
        rightGroup.gameObject.SetActive(false);
        q1Text.gameObject.SetActive(false);

        //deactivatign q2 elements
        ClearGroup(leftGroupQ2);
        ClearGroup(rightGroup2);
        leftGroupQ2.gameObject.SetActive(false);
        rightGroup2.gameObject.SetActive(false);
        q2Option1.gameObject.SetActive(false);
        q2Option2.gameObject.SetActive(false);
        q2Option3.gameObject.SetActive(false);
        q2Text.gameObject.SetActive(false);
        q2SignText.gameObject.SetActive(false);

        //deactivating q3 elements
        ClearGroup(q3Group1);
        ClearGroup(q3Group2);
        ClearGroup(q3Group3);
        q3Group1.gameObject.SetActive(false);  
        q3Group2.gameObject.SetActive(false);  
        q3Group3.gameObject.SetActive(false);  
        q3Option1.gameObject.SetActive(false);
        q3Option2.gameObject.SetActive(false);
        q3Option3.gameObject.SetActive(false);
        q3Text.gameObject.SetActive(false);
        q3SignText.gameObject.SetActive(false);
        q3SignText2.gameObject.SetActive(false);
      
    }

    public void ActivateQ1Elements()
    {
        leftGroup.gameObject.SetActive(true);
        rightGroup.gameObject.SetActive(true);
        q1Text.gameObject.SetActive(true);   
    }

    public void ActivateQ2Elements(MathOperationProblem problem)
    {

        //set our sign and text values
        if(problem.isAddition){
            q2SignText.text="+";
            q2Text.text= $"if the miner has {problem.leftCount} gems and adds {problem.rightCount}, how many gems does he have?";
        }
        else{
            q2SignText.text="-";
            q2Text.text=$"if the miner has {problem.leftCount} gems and subtracts {problem.rightCount}, how many gems does he have?";
        }
        leftGroupQ2.gameObject.SetActive(true);
        rightGroup2.gameObject.SetActive(true);
        q2Option1.gameObject.SetActive(true);
        q2Option2.gameObject.SetActive(true);
        q2Option3.gameObject.SetActive(true);
        q2Text.gameObject.SetActive(true); 
        q2SignText.gameObject.SetActive(true);
    }

    public void ActivateQ3Elements()
    {
      q3Group1.gameObject.SetActive(true);  
      q3Group2.gameObject.SetActive(true);  
      q3Group3.gameObject.SetActive(true);  

      q3Option1.gameObject.SetActive(true);
      q3Option2.gameObject.SetActive(true);
      q3Option3.gameObject.SetActive(true);
      q3Text.gameObject.SetActive(true);
      q3SignText.gameObject.SetActive(true);
      q3SignText2.gameObject.SetActive(true);





    }

    public void RecommendLevelDown()
    {
        levelDownPopup.SetActive(true);
       // levelDownButton.onClick.AddListener(LoadLevel2);
        dontLevelDownButton.onClick.RemoveAllListeners();
        dontLevelDownButton.onClick.AddListener(DeactivateLevelDownPopup); 

    }

    public void DeactivateLevelDownPopup()
    {
        levelDownPopup.SetActive(false);
    }


}
