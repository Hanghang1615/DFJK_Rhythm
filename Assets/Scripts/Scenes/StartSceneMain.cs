using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StartSceneMain : MonoBehaviour
{
    /*
    [Header("按钮")]
    public Button startGameButton;//开始游戏按钮
    public Button settingButton;//设置按钮
    public Button chartEditorButton;//制谱器按钮
    public Button exitGameButton;//退出游戏按钮
    */
    [Header("设置页面")]
    public GameObject settingView;
    [Header("延迟输入框")]
    public TMP_InputField input;
    [Header("流速滑动条")]
    public Slider speedSlider;
    public TMP_Text speedText;
    [Header("音乐滑动条")]
    public Slider BGMSlider;
    public TMP_Text bgmText;
    [Header("打击音滑动条")]
    public Slider TapSlider;
    public TMP_Text tapText;

    private void Start()
    {
        GameSetting.RefreshChartList();
        if(settingView != null) settingView.SetActive(false);
    }


    public void OnTriggerEnterButton(Button button)
    {
        RectTransform btnRect = button.GetComponent<RectTransform>();
        btnRect.localScale = new(1.2f, 1.2f);
    }

    public void OnTriggerExitButton(Button button)
    {
        RectTransform btnRect = button.GetComponent<RectTransform>();
        btnRect.localScale = new(1f, 1f);
    }

    public void SettingButtonOnClick(Toggle toggle)
    {
        toggle.isOn = GameSetting.isAutoPlay;
        TMP_Text placeholderText = input.placeholder.GetComponent<TMP_Text>();
        placeholderText.text = $"单位:秒,当前:{GameSetting.offset}";
        speedSlider.value = GameSetting.speedMult;
        speedText.text = $"{speedSlider.value:F1}x";
        BGMSlider.value = GameSetting.BgmVolume;
        bgmText.text = $"{BGMSlider.value:F1}x";
        TapSlider.value = GameSetting.TapVolume;
        tapText.text = $"{TapSlider.value:F1}x";
        settingView.SetActive(true);
    }

    public void CloseSettingButtonOnClick()
    {
        settingView.SetActive(false);
    }

    public void AutoPlayToggleOnChange(Toggle toggle)
    {
        GameSetting.isAutoPlay = toggle.isOn;
    }

    public void ConfirmChangeOffsetButtonOnClick()
    {
        if (float.TryParse(input.text, out float result))
        {
            GameSetting.offset = result;
            input.text = "";
            TMP_Text placeholderText = input.placeholder.GetComponent<TMP_Text>();
            placeholderText.text = $"单位:秒,当前:{GameSetting.offset}";
        }
    }

    public void OnSliderChanged()
    {
        float roundedValue = (float)Math.Round(speedSlider.value, 1);
        GameSetting.speedMult = roundedValue;
        speedText.text = $"{roundedValue}x";
    }

    public void OnBGMSliderChanged()
    {
        float roundedValue = (float)Math.Round(BGMSlider.value, 1);
        GameSetting.BgmVolume = roundedValue;
        bgmText.text = $"{roundedValue}x";
    }

    public void OnTapSliderChanged()
    {
        float roundedValue = (float)Math.Round(TapSlider.value, 1);
        GameSetting.TapVolume = roundedValue;
        tapText.text = $"{roundedValue}x";
    }

    public void ExitButtonOnClick()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void StartGameButtonOnClick()
    {
        GameSetting.isPlayerMode = true;
        SceneManager.LoadScene("ChooseLevelScene");
    }
    public void EditorButtonOnClick()
    {
        GameSetting.isPlayerMode = false;
        SceneManager.LoadScene("ChooseLevelScene");
    }
}
