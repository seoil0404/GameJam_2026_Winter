using System.Collections;
using UnityEngine;

public enum ElevatorType
{
    Start,
    End
}

public class Elevator : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private ElevatorType elevatorType;
    [SerializeField] private SceneType nextScene;

    private void Start()
    {
        Open();
    }

    public void Open()
    {
        animator.SetTrigger("Open");
    }

    public void Close()
    {
        animator.SetTrigger("Close");
    }

    public void OnObserved()
    {
        if(elevatorType == ElevatorType.End)
        {
            Close();
            StartCoroutine(MoveScene());
        }
    }

    private IEnumerator MoveScene()
    {
        yield return new WaitForSeconds(2f);
        SceneController.LoadScene(nextScene);
    }
}
