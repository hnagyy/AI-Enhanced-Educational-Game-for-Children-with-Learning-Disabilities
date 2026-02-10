using UnityEngine;

public class MathOperationProblem
{
    public int leftCount;
    public int rightCount;

    public bool isAddition;

    public int answer;

    public MathOperationProblem(int min=1, int max = 9)
    {
        leftCount=Random.Range(min, max+1);
        rightCount=Random.Range(min, max+1);

        int problemType=Random.Range(1, 3);

        if (problemType == 1)
        {
           isAddition=true;
           answer=leftCount+rightCount;
        }
        else
        {
            isAddition=false;
            //ensures we dont have a negative answer
            while (leftCount < rightCount)
            {
                rightCount=Random.Range(1, max+1);
            }
            answer=leftCount-rightCount;
        }
           
    }

    public bool IsAddition()
    {
        return isAddition;
    }

    public bool IsCorrect(int guess)
    {
        if (guess==answer)
            return true;
        else
            return false;
    }
}
