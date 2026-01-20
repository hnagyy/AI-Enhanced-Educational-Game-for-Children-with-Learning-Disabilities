using UnityEngine;

[CreateAssetMenu(fileName = "AudioQuestion", menuName = "APD Game/Audio Question")]
public class AudioQuestion : ScriptableObject
{
    public string id;          // e.g. "toothbrush"
    public AudioClip audioClip;
    public Sprite picture;
}
