using UnityEngine;

public class VisualComparisonProblem
{
    //stores the amount of objects in each group
    public int leftCount;
    public int rightCount;
    
    public VisualComparisonProblem(int min= 1, int max=5)
    {
        //put a random amount of objects in each group
        leftCount=Random.Range(min, max+1);
        rightCount=Random.Range(min, max+1);

        //ensure that left and right group are not equal
        while (leftCount == rightCount)
        {
            rightCount=Random.Range(min,max+1);
        }     
    }

    public bool IsLeftBigger()
    {
        if(leftCount>rightCount)
            return true;
        else
            return false;
    }
}
