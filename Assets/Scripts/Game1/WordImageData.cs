using UnityEngine;

[CreateAssetMenu(fileName = "NewWordImageData", menuName = "MatchGame/WordImageData")]
public class WordImageData : ScriptableObject
{
    public string word;
    public Sprite correctImage;
    public Sprite[] wrongImages = new Sprite[2];
}
