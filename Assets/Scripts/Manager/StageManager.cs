using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using RTLTMPro;
using UnityEngine.SceneManagement;

public class StageManager : MonoBehaviour
{
    public List<StageData> stages;

    private List<int> selectedStages = new List<int>();
    private int currentStageIndex = 0;
    public FadeController fadeController;
    public RectTransform MenuButton;

    [Header("Typewriter Audio")]
    public AudioSource typewriterAudioSource;
    public AudioClip[] typewriterClips;
    [Range(0f, 1f)] public float typewriterVolume = 0.8f;
    void Start()
    {
        PrepareStages();
    }

    void PrepareStages()
    {
        selectedStages.Clear();
        selectedStages.Add(6);
        int StageSelected = Random.Range(0, 4);
        if (StageSelected == 0)
        {
            selectedStages.Add(1);//firoz
            selectedStages.Add(2);//bizhan
            selectedStages.Add(3);//roya
        }
        else if (StageSelected == 1)
        {
            selectedStages.Add(1);//firoz
            selectedStages.Add(4);//Nima
            selectedStages.Add(5);//bibiMahtab
            
        }
        else if (StageSelected == 2)
        {
            selectedStages.Add(3);//roya
            selectedStages.Add(4);//Nima
            selectedStages.Add(5);//bibiMahtab
        }
        else if (StageSelected == 3)
        {
            selectedStages.Add(2);//bizhan
            selectedStages.Add(3);//roya
            selectedStages.Add(5);//bibiMahtab
        }
        selectedStages.Add(0);
        selectedStages.Add(7);

        StartGame();
    }

    public void StartGame()
    {
        currentStageIndex = 0;
        StartCoroutine(PlayStage(selectedStages[currentStageIndex]));
    }

    IEnumerator PlayStage(int stageID)
    {
        Debug.Log(stageID);
        if (stageID == 6 || stageID == 7 )
        {
            StageData stage = stages[stageID];
            stage.stageRoot.SetActive(true);
            Debug.Log("Playing video: " + stage.introVideo.clip.name);
            stage.introVideo.gameObject.SetActive(true);
            stage.introVideo.Play();

            yield return new WaitUntil(() => stage.introVideo.isPlaying);
            yield return new WaitUntil(() => !stage.introVideo.isPlaying);
            yield return StartCoroutine(fadeController.FadeOut());
            stage.introVideo.gameObject.SetActive(false);
            if (stageID == 6) NextStage();
            else if (stageID == 7)
            {
                UIAnimationManager.Instance.ShowWindow(MenuButton , 0.5f);
            }
        }
        else
        {
            DisableAllStages();

            StageData stage = stages[stageID];
            stage.stageRoot.SetActive(true);
            stage.typewriterPanel.SetActive(true);

            RTLTypewriter tw = stage.typewriterPanel.GetComponentInChildren<RTLTypewriter>();
    
            if (tw != null)
            {
                ConfigureTypewriterAudio(tw);
                string textToDisplay = tw.GetComponent<RTLTextMeshPro>().OriginalText;
                yield return StartCoroutine(tw.SetText(textToDisplay));
                yield return new WaitUntil(() => tw.IsFinished);
            }
            yield return StartCoroutine(fadeController.FadeOut());
            stage.typewriterPanel.SetActive(false);
        
            Debug.Log("Playing video: " + stage.introVideo.clip.name);
            stage.introVideo.gameObject.SetActive(true);
            stage.introVideo.Play();

            yield return new WaitUntil(() => stage.introVideo.isPlaying);
            yield return StartCoroutine(fadeController.FadeIn());

            yield return new WaitUntil(() => !stage.introVideo.isPlaying);

            yield return StartCoroutine(fadeController.FadeOut());
            stage.introVideo.gameObject.SetActive(false);

            stage.gameCanvas.SetActive(true);
            yield return StartCoroutine(fadeController.FadeIn());
        }
       
       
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
            if (stage.typewriterPanel != null)
            {
                stage.typewriterPanel.SetActive(false);
            }
            
            stage.introVideo.gameObject.SetActive(false);
            if (stage.gameCanvas != null)
            {
                stage.gameCanvas.SetActive(false);
            }
            
        }
    }

    private void ConfigureTypewriterAudio(RTLTypewriter tw)
    {
        if (tw == null) return;

        if ((tw.typingClips == null || tw.typingClips.Length == 0) &&
            typewriterClips != null && typewriterClips.Length > 0)
        {
            tw.typingClips = typewriterClips;
        }

        if (tw.typingClips != null && tw.typingClips.Length > 0)
        {
            tw.playTypingSound = true;
            tw.typingVolume = typewriterVolume;
            if (tw.typingAudioSource == null)
                tw.typingAudioSource = EnsureTypewriterAudioSource();
        }
    }

    private AudioSource EnsureTypewriterAudioSource()
    {
        if (typewriterAudioSource == null)
        {
            typewriterAudioSource = GetComponent<AudioSource>();
            if (typewriterAudioSource == null)
                typewriterAudioSource = gameObject.AddComponent<AudioSource>();
        }

        typewriterAudioSource.playOnAwake = false;
        typewriterAudioSource.spatialBlend = 0f;
        return typewriterAudioSource;
    }

    public void ReturnToMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
}




