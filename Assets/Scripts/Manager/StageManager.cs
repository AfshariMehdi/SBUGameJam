using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using RTLTMPro;

public class StageManager : MonoBehaviour
{
    public List<StageData> stages;

    private List<int> selectedStages = new List<int>();
    private int currentStageIndex = 0;
    public FadeController fadeController;
    void Start()
    {
        PrepareStages();
    }

    void PrepareStages()
    {
        selectedStages.Clear();
        selectedStages.Add(0);
        selectedStages.Add(1);
        selectedStages.Add(2);
        selectedStages.Add(3);
        selectedStages.Add(4);
        // seselectedStages.Add(Random.Range(0, 4));
        // selectedStages.Add(Random.Range(4, 7));
        // selectedStages.Add(Random.Range(7, 10));
        StartGame();
    }

    public void StartGame()
    {
        currentStageIndex = 0;
        StartCoroutine(PlayStage(selectedStages[currentStageIndex]));
    }

    IEnumerator PlayStage(int stageID)
    {
        if (stageID != 0)
        {
            yield return StartCoroutine(fadeController.FadeIn());
        }
       
        DisableAllStages();

        StageData stage = stages[stageID];
        stage.stageRoot.SetActive(true);
        stage.typewriterPanel.SetActive(true);

        RTLTypewriter tw = stage.typewriterPanel.GetComponentInChildren<RTLTypewriter>();
    
        if (tw != null)
        {
            string textToDisplay = tw.GetComponent<RTLTextMeshPro>().OriginalText;
            tw.SetText(textToDisplay);
            yield return new WaitUntil(() => tw.IsFinished);
        }
        yield return StartCoroutine(fadeController.FadeOut());
        stage.typewriterPanel.SetActive(false);
        
        Debug.Log("Playing video: " + stage.introVideo.clip.name);
        // فعال کردن ویدیو
        stage.introVideo.gameObject.SetActive(true);
        stage.introVideo.Play();

        

// صبر تا ویدیو واقعاً شروع بشه
        yield return new WaitUntil(() => stage.introVideo.isPlaying);
        yield return StartCoroutine(fadeController.FadeIn());

// صبر تا ویدیو تموم بشه
        yield return new WaitUntil(() => !stage.introVideo.isPlaying);

// خاموش کردن ویدیو
        yield return StartCoroutine(fadeController.FadeOut());
        stage.introVideo.gameObject.SetActive(false);

// روشن کردن Canvas اصلی
        stage.gameCanvas.SetActive(true);
        yield return StartCoroutine(fadeController.FadeIn());
    }

    public void NextStage()
    {

        currentStageIndex++;

        if (currentStageIndex >= selectedStages.Count)
        {
            Debug.Log("Game Finished");
            return;
        }

        StartCoroutine(PlayStage(selectedStages[currentStageIndex]));
    }
    void DisableAllStages()
    {
        foreach (var stage in stages)
        {
            stage.stageRoot.SetActive(false);
            stage.typewriterPanel.SetActive(false);
            stage.introVideo.gameObject.SetActive(false);
            stage.gameCanvas.SetActive(false);
        }
    }
}




