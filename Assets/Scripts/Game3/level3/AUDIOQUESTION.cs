using UnityEngine;

[System.Serializable]
public class AUDIOChoice
{
    public Sprite picture;
    public bool isCorrect;
}

[CreateAssetMenu(fileName = "NewAudioQuestion", menuName = "Game/Audio Question")]
public class AUDIOQUESTION : ScriptableObject
{
    [Header("Question Audio")]
    public AudioClip audioClip;

    [Header("Three Picture Choices")]
    public AUDIOChoice[] choices = new AUDIOChoice[3];

    [Header("Optional")]
    public string questionID;
}