using System.Collections;
using UnityEngine;

public class TitleManager : MonoBehaviour
{
    [SerializeField] private Animator cameraAnimator;

    private bool isStarted = false;

    void Update()
    {
        if(Input.GetMouseButtonDown(0) && !isStarted)
        {
            isStarted = true;
            cameraAnimator.SetTrigger("Start");
            StartCoroutine(GameStart());
        }
    }

    private IEnumerator GameStart()
    {
        yield return new WaitForSeconds(4f);
        SceneController.LoadScene(SceneType.Stage_FakeMirror);
    }
}
