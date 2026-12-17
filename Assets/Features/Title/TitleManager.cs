using System.Collections;
using Features.GameManagement;
using UnityEngine;

public class TitleManager : MonoBehaviour
{
    [SerializeField] private Animator cameraAnimator;
    [SerializeField] private SceneType _startScene;
    [SerializeField] private SerifPlayerPref _prefInitializer;
    
    private bool isStarted = false;

    void Update()
    {
        if(Input.GetMouseButtonDown(0) && !isStarted)
        {
            isStarted = true;
            cameraAnimator.SetTrigger("Start");
            _prefInitializer.Init();
            
            StartCoroutine(GameStart());
        }
    }

    private IEnumerator GameStart()
    {
        yield return new WaitForSeconds(4f);
        SceneController.LoadScene(_startScene);
    }
}
