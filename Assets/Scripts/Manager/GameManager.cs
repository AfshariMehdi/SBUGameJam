using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public GameObject[] levels = new GameObject[10];

    [HideInInspector]
    public int First_Level = 0;
    [HideInInspector] 
    public int Second_Level = 0;
    [HideInInspector]
    public int Third_Level = 0;

    private int currentLevelIndex = 0;
    private int[] selectedLevels = new int[3];

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    void Start()
    {
        InitializeLevels();
    }
    void InitializeLevels()
    {
        foreach (GameObject level in levels)
        {
            if (level != null)
            {
                UIAnimationManager.Instance.HideWindow(level.GetComponent<RectTransform>() , 0.1f);
            }
        }
    }
    public void SetSelectedLevels(int first, int second, int third)
    {
        First_Level = Mathf.Clamp(first, 0, 9);
        Second_Level = Mathf.Clamp(second, 0, 9);
        Third_Level = Mathf.Clamp(third, 0, 9);
        selectedLevels[0] = First_Level;
        selectedLevels[1] = Second_Level;
        selectedLevels[2] = Third_Level;

        currentLevelIndex = 0;
        StartLevel(currentLevelIndex);
    }
    void StartLevel(int indexInSelected)
    {
        InitializeLevels();
        int actualLevelIndex = selectedLevels[indexInSelected];
        if (actualLevelIndex >= 0 && actualLevelIndex < levels.Length && levels[actualLevelIndex] != null)
        {
            UIAnimationManager.Instance.ShowWindow(levels[actualLevelIndex].GetComponent<RectTransform>(), 0.1f);
        }
    }
    public void CompleteCurrentLevel()
    {
        int currentActualLevel = selectedLevels[currentLevelIndex];
        if (currentActualLevel >= 0 && currentActualLevel < levels.Length && levels[currentActualLevel] != null)
        {
            UIAnimationManager.Instance.HideWindow(levels[currentLevelIndex].GetComponent<RectTransform>(), 0.1f);
        }
        currentLevelIndex++;
        if (currentLevelIndex < 3)
        {
            StartLevel(currentLevelIndex);
        }
        else
        {
            LoadNextScene();
        }
    }
    void LoadNextScene()
    {
        SceneManager.LoadScene("NextSceneName");
    }

}