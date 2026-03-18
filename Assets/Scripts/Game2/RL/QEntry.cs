using System;
using UnityEngine;

[Serializable]
public class QEntry
{
    public Difficulty Difficulty;
    public int MistakesBucket;
    public int TimeBucket;
    public Difficulty Action;
    public float Value;
}
