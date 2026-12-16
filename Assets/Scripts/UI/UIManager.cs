using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [Header("Buttons")]
    public Button button1;
    public Button button2;
    [Header("Panels")]
    public RectTransform panel1;
    public RectTransform panel2;
    public RectTransform panel3;

    public RectTransform blackBackground;
    
    private bool panel1Active = false;
    private bool panel2Active = false;
    private bool panel3Active = false;

    void Start()
    {
        
        button1.onClick.AddListener(OpenPanel1);
        button2.onClick.AddListener(OpenPanel2);
        DeactivateAllPanels();
    }
    public void OpenPanel1()
    {
        Deactive();
        panel1Active = true;
        UIAnimationManager.Instance.ShowWindow(panel1, 0.5f);
        blackBackground.gameObject.SetActive(true);
    }
    public void OpenPanel2()
    {
        Deactive();
        panel2Active = true;
        UIAnimationManager.Instance.ShowWindow(panel2, 0.5f);
        blackBackground.gameObject.SetActive(true);
    }
    
    public void OpenPanel3()
    {
        Deactive();
        panel3Active = true;
        UIAnimationManager.Instance.ShowWindow(panel3, 0.5f);
        blackBackground.gameObject.SetActive(true);
    }
    public void DeactivateAllPanels()
    {
        if (panel1Active)
        {
            UIAnimationManager.Instance.HideWindow(panel1, 0.5f);
            blackBackground.gameObject.SetActive(false);
            panel1Active = false;
        }
        else if (panel2Active)
        {
            UIAnimationManager.Instance.HideWindow(panel2, 0.5f);
            blackBackground.gameObject.SetActive(false);
            panel2Active = false;
        } else if (panel3Active)
        {
            UIAnimationManager.Instance.HideWindow(panel3, 0.5f);
            blackBackground.gameObject.SetActive(false);
            panel3Active = false;
        }
    }

    private void Deactive()
    {
        if (panel1Active) UIAnimationManager.Instance.HideWindow(panel1, 0.5f);
        if (panel2Active) UIAnimationManager.Instance.HideWindow(panel2, 0.5f);
        if (panel3Active) UIAnimationManager.Instance.HideWindow(panel3, 0.5f);
        panel1Active = false;
        panel2Active = false;
        panel3Active = false;
        if (blackBackground != null) blackBackground.gameObject.SetActive(false);
    }
    public void ExitGame()
    {
        Debug.Log("Game is quitting...");
        Application.Quit();
    }

    public void StartGame()
    {
        SceneManager.LoadScene("Amir-Test");
    }
}