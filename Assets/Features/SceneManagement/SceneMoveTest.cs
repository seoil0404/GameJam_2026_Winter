using System.Collections;
using UnityEngine;

public class SceneMoveTest : MonoBehaviour
{

    void Start()
    {
        StartCoroutine(MoveScene());
    }

    private IEnumerator MoveScene()
    {
        yield return new WaitForSeconds(2f);

        SceneController.LoadScene(SceneType.SampleScene);
    }

    void Update()
    {
        
    }
}
