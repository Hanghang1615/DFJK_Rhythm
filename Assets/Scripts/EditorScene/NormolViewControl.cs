using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class NormolViewControl : MonoBehaviour
{
    [Header("编辑器")]
    public EditorLines editor;

    [Header("编辑器属性控制器")]
    public TMP_InputField lineCountInput;
    public TMP_InputField mouseInput;
    public TMP_InputField beatPixelInput;
    public TMP_InputField bpmInput;
    public TMP_InputField offsetInput;
    public TMP_InputField chartNameInput;
    public TMP_InputField chartLevelInput;
    public TMP_InputField LevelCreatorInput;

    private IEnumerator Start()
    {
        //等待所有Start都执行完
        yield return new WaitForEndOfFrame();
        lineCountInput.text = $"{editor.horizontalCount}";
        mouseInput.text = $"{editor.MouseStep}";
        beatPixelInput.text = $"{editor.beatPixelHeight}";
        bpmInput.text = $"{editor.main.chart.bpm}";
        offsetInput.text = $"{editor.main.chart.offset}";
        chartNameInput.text = $"{editor.main.chart.chartName}";
        chartLevelInput.text = $"{editor.main.chart.chartLevel}";
        LevelCreatorInput.text = $"{editor.main.chart.levelCreator}";

        lineCountInput.onDeselect.AddListener(OnLineCountDeselect);
        mouseInput.onDeselect.AddListener(OnMouseStepDeselect);
        beatPixelInput.onDeselect.AddListener(OnBeatPiexlDeselect);
        bpmInput.onDeselect.AddListener(OnBpmDeselect);
        offsetInput.onDeselect.AddListener(OnOffsetDeselect);
        chartNameInput.onDeselect.AddListener(OnChartNameDeselect);
        chartLevelInput.onDeselect.AddListener(OnChartLevelDeselect);
        LevelCreatorInput.onDeselect.AddListener(OnLevelCreatorDeselect);
    }

    private void OnBpmDeselect(string value)
    {
        if (int.TryParse(value, out int bpm))
        {
            editor.bpm = bpm;
            editor.main.chart.bpm = bpm;
        }
    }

    private void OnOffsetDeselect(string value)
    {
        if (float.TryParse(value, out float offset))
        {
            editor.main.chart.offset = offset;
            GameSetting.ChartOffset = offset;
        }
    }

    private void OnLineCountDeselect(string value)
    {
        if (int.TryParse(value, out int count))
        {
            count = Math.Clamp(count, 1, 16);
            editor.horizontalCount = count;
            editor.HideAll();
        }
    }

    private void OnMouseStepDeselect(string value)
    {
        if (float.TryParse(value, out float step))
        {
            editor.MouseStep = step;
        }
    }

    private void OnChartNameDeselect(string value)
    {
        if (value == null || value == "")
        {
            value = "Null";
        }
        editor.main.chart.chartName = value;
        editor.main.chartName.text = value;
    }

    private void OnChartLevelDeselect(string value)
    {
        if (int.TryParse(value, out int level))
        {
            editor.main.chart.chartLevel = level;
            editor.main.chartLevel.text = editor.main.chart.LevelText;
        }
    }

    private void OnBeatPiexlDeselect(string value)
    {
        if (int.TryParse(value, out int height))
        {
            height = Math.Clamp(height, 200, 1000);
            editor.beatPixelHeight = height;
            foreach(var hold in editor.holdNotePool.AllCreatedObjects())
            {
                HoldInfoPrefab info = hold.GetComponent<HoldInfoPrefab>();
                editor.SetHoldScaleY(info);
            }
            foreach (var pool in editor.eventPools)
            {
                foreach (var e in pool.AllCreatedObjects())
                {
                    EventInfoPrefab info = e.GetComponent<EventInfoPrefab>();
                    editor.SetEventScaleY(info);
                }
            }
        }
    }

    private void OnLevelCreatorDeselect(string value)
    {
        if (value == null || value == "") 
        {
            value = "Null";
        }
        editor.main.chart.levelCreator = value;
    }
}
