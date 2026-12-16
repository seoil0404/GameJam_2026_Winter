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
        StartCoroutine(StartDelay());
    }

    private IEnumerator StartDelay()
    {
        yield return new WaitForSeconds(2f);
        Open();
    }

    public void Open()
    {
        AudioManager.PlaySfxAt(SoundId.OpenElevator, transform.position);
        animator.SetTrigger("Open");
    }

    public void Close()
    {
        AudioManager.PlaySfxAt(SoundId.OpenElevator, transform.position);
        animator.SetTrigger("Close");
    }

    public void OnObserved()
    {
        if(elevatorType == ElevatorType.End)
        {
            StartCoroutine(ObservedDelay());
        }
    }

    private IEnumerator ObservedDelay()
    {
        yield return new WaitForSeconds(2f);

        Close();
        StartCoroutine(MoveScene());
    }

    private IEnumerator MoveScene()
    {
        yield return new WaitForSeconds(2f);
        SceneController.LoadScene(nextScene);
    }
}
