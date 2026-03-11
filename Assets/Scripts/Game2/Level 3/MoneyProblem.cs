using UnityEngine;
using System.Collections.Generic;

public class MoneyProblem
{
    public string[] moneyTypes= {"nickel", "dime", "quarter", "loonie", "5 dollar bill", "10 dollar bill", 
    "20 dollar bill", "100 dollar bill"};
    //public Dictionary<string, int> chosenMonies = new Dictionary<string, int>();

    public List<(string type, int count)> chosenMonies;
    public double result=0;

    public MoneyProblem()
    {

        chosenMonies=new List<(string type, int count)>();
        //chooses 3 random money types
        while (chosenMonies.Count< 3)
        {
           int random= Random.Range(0, moneyTypes.Length);
           string choice= moneyTypes[random];

            if (!chosenMonies.Exists(m=> m.type ==choice))
            {
                int count= Random.Range(1, 10);
                chosenMonies.Add((choice, count));
                Debug.Log("entry " + choice + ":" + count +" added to chosenMonies");
            }
        }

        //adds the money value of each group of monies to the result
        foreach(var entry in chosenMonies)
        {
           double moneyValue=CalculateValue(entry.type, entry.count);
            if (moneyValue != -1)
            {
                result+= moneyValue;
            }

        }

        result= System.Math.Round(result, 2);


    }

    public double CalculateValue(string moneyType, int count)
    {
        switch (moneyType)
        {
            case "nickel":
                return 0.05*count;
            case "dime":
                return 0.1*count;

            case "quarter":
                return 0.25*count;
            
            case "loonie":
                return count;

            case "5 dollar bill":
                return 5*count;

            case "10 dollar bill":
                return 10*count;
            
            case "20 dollar bill":
                return 20*count;
             
            case "100 dollar bill":
                return 100*count;
                
            
            default:
                Debug.Log("Error, invalid money type inputted");
                return -1;
               

        }
    }

    public bool isCorrect(double guess)
    {
        if (System.Math.Abs((float)(guess - result)) < 0.01f)
            return true;
        else
            return false;
    }
}
