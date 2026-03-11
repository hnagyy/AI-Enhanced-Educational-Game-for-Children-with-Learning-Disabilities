using System;
using System.Collections.Generic;

[Serializable]
public class QTableEntry
{
    public Difficulty stateDifficulty;
    public int mistakesBucket;
    public int timeBucket;
    public Difficulty action;
    public float qValue;
}

[Serializable]
public class QTableData
{
    public List<QTableEntry> entries = new List<QTableEntry>();
}