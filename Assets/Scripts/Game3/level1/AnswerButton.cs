using UnityEngine;
using UnityEngine.UI;

public class AnswerButton : MonoBehaviour
{
    public Image icon;  // drag the Image component here in Inspector

    private AudioQuestion myQuestion;
    private APDGameManager manager;

    public void Setup(AudioQuestion q, APDGameManager m)
    {
        myQuestion = q;
        manager = m;
        icon.sprite = q.picture;
    }

    public void OnClick()
    {
        manager.OnChoiceClicked(myQuestion);
    }
}
