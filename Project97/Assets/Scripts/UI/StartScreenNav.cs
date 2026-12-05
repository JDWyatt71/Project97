using Assets.Scripts.Components;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.UIElements;
using static System.Net.Mime.MediaTypeNames;

public class StartScreenNav : MonoBehaviour
{
    public GameObject mainMenu;
    
    public GameObject settingsButton;
    public GameObject settingsMenu;
    public TextMeshProUGUI ContinueText;
    private SaveSystem saveSystem = new SaveSystem();
    [SerializeField] private GameObject diffSelectMenu;
    [SerializeField] private GameObject sBackButton;
    [SerializeField] private GameObject easyButton;
    [SerializeField] private GameObject normalButton;
    [SerializeField] private GameObject hardButton;
    [SerializeField] private GameObject backButton;
    [SerializeField] private GameObject popUp;
    [SerializeField] private GameObject popUpBackground;
    [SerializeField] private GameObject yesButton;
    [SerializeField] private GameObject noButton;
    //[SerializeField] private TextMeshPro ContinueText;
    public void EnterGame(int difficulty)
    {
        UC.SetDifficulty((Difficulty)difficulty);
        SceneManager.LoadScene(1);
    }
    public void LoadGame()
    {
        if (saveSystem.SaveExists())
        {
            UC.SetLoadStatus(true);
            SceneManager.LoadScene(1);
        }
        else
        {
            ContinueText.alpha = 1.0f;
            StartCoroutine(ContinuePopUp());
        }
    }
    public void EraseSave()
    {
        saveSystem.Erase();
        EraseQuit();
    }
    
    public void ErasePopUp()
    {
        Debug.Log("hi");
        popUp.SetActive(true);
        popUpBackground.SetActive(true);
        yesButton.SetActive(true);
        noButton.SetActive(true);
    }
    public void EraseQuit()
    {
        popUp.SetActive(false);
        popUpBackground.SetActive(false);
        yesButton.SetActive(false);
        noButton.SetActive(false);
    }

    public void StartGame()
    {
        mainMenu.SetActive(false);
        diffSelectMenu.SetActive(true);
        backButton.SetActive(true);
        settingsMenu.SetActive(false);
        easyButton.SetActive(true);
        normalButton.SetActive(true);
        hardButton.SetActive(true);
    }

    public void Back()
    {
        mainMenu.SetActive(true);
        diffSelectMenu.SetActive(false);
        backButton.SetActive(false);
        settingsMenu.SetActive(false);
        easyButton.SetActive(false);
        normalButton.SetActive(false);
        hardButton.SetActive(false);
    }
    public IEnumerator ContinuePopUp()
    {
        yield return new WaitForSeconds(1);
        StartCoroutine(FadeText(ContinueText));
    }
    
    public IEnumerator FadeText(TextMeshProUGUI text)
    {
        while (text.alpha > 0)
        {
            text.alpha -= 0.1f;
            yield return new WaitForSeconds(0.1f);
        }
    }

    public void OpenSettings()
    {
        UnityEngine.UI.Slider brightnessSlider = settingsMenu.GetComponentInChildren<UnityEngine.UI.Slider>();
        brightnessSlider.value = PlayerPrefs.GetFloat("brightness", 0.3f);
        print(brightnessSlider.value);
        settingsMenu.SetActive(true);
    }

    public void CloseSetttings()
    {
        settingsMenu.SetActive(false);
    }

 

    public void ExitGame()
    {
        Debug.Log("Quitting");
        UnityEngine.Application.Quit();
    }

}
