using UnityEngine;

[System.Serializable]
public class AudioChoiceData
{
    public AudioClip audioClip;
    public string[] choices = new string[3];
    public int correctAnswerIndex; // index BEFORE shuffle
}
