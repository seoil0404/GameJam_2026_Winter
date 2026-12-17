using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneController : MonoBehaviour
{
#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod]
    private static void GenerateSceneController()
    {
        GameObject sceneController = new GameObject(typeof(SceneController).Name);
        sceneController.AddComponent<SceneController>();
    }
#endif

    private static SceneController instance { get; set; }

    public static SceneType CurrentScene => System.Enum.Parse<SceneType>(SceneManager.GetActiveScene().name);

    [SerializeField] private FadeView fadeViewPrefab;

    private void Awake()
    {
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }

        DontDestroyOnLoad(gameObject);
        instance = this;

    }

    private void Start()
    {

    }

    public static void LoadScene(SceneType sceneType)
    {
        instance.StartCoroutine(LoadSceneByFade(sceneType));
    }

    private static IEnumerator LoadSceneByFade(SceneType sceneType)
    {
        Instantiate(instance.fadeViewPrefab).FadeOut();


        yield return new WaitForSeconds(0.5f);

        SceneManager.LoadScene(sceneType.ToString());
    }

    private static void OnSceneLoaded(Scene arg0, LoadSceneMode arg1)
    {
        Instantiate(instance.fadeViewPrefab).FadeIn();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
}
