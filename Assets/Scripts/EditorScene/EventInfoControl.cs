using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class EventInfoControl : MonoBehaviour
{
    public EditorLines editor;
    public EventInfoPrefab currentEvent;

    public TMP_Text info;
    public TMP_Dropdown eventType;
    public TMP_InputField startTimeInputField;
    public TMP_InputField endTimeInputField;
    public TMP_InputField startValueInputField;
    public TMP_InputField endValueInputField;
    public TMP_InputField easIDInputField;

    public void SetEventInfoPrefab(EventInfoPrefab e)
    {
        if (currentEvent != null)
        {
            eventType.onValueChanged.RemoveListener(OnEventTypeChange);
            startTimeInputField.onDeselect.RemoveListener(OnStartTimeChange);
            endTimeInputField.onDeselect.RemoveListener(OnEndTimeChanged);
            startValueInputField.onDeselect.RemoveListener(OnStartValueChange);
            endValueInputField.onDeselect.RemoveListener(OnEndValueChange);
            easIDInputField.onDeselect.RemoveListener(OnEasIDChange);
        }

        currentEvent = e;
        eventType.value = (int)e.eventType;
        info.text = eventType.value switch
        {
            0 => "X位移事件信息编辑",
            1 => "Y位移事件信息编辑",
            2 => "旋转事件信息编辑",
            3 => "X缩放事件信息编辑",
            4 => "透明度事件信息编辑",
            5 => "速度事件信息编辑",
            _ => "事件信息编辑"
        };
        startTimeInputField.text = (editor.TimeToBeat(e.startTime + 2f) - 8).ToString("0.000");
        endTimeInputField.text = (editor.TimeToBeat(e.endTime + 2f) - 8).ToString("0.000");
        startValueInputField.text = $"{e.startValue}";
        endValueInputField.text = $"{e.endValue}";
        easIDInputField.text = $"{e.easID}";

        eventType.onValueChanged.AddListener(OnEventTypeChange);
        startTimeInputField.onDeselect.AddListener(OnStartTimeChange);
        endTimeInputField.onDeselect.AddListener(OnEndTimeChanged);
        startValueInputField.onDeselect.AddListener(OnStartValueChange);
        endValueInputField.onDeselect.AddListener(OnEndValueChange);
        easIDInputField.onDeselect.AddListener(OnEasIDChange);
    }

    public void OnEventTypeChange(int value)
    {
        info.text = value switch
        {
            0 => "X位移事件信息编辑",
            1 => "Y位移事件信息编辑",
            2 => "旋转事件信息编辑",
            3 => "X缩放事件信息编辑",
            4 => "透明度事件信息编辑",
            5 => "速度事件信息编辑",
            _ => "事件信息编辑"
        };

        currentEvent.eventType = (TrackEventType)value;
        currentEvent.trackEvent.type = currentEvent.eventType;
    }

    private void OnStartTimeChange(string value)
    {
        if (currentEvent == null) return;

        if (float.TryParse(value, out float beat))
        {
            float tempBeat = beat + 8 - editor.TimeToBeat(2f);
            float newStartTime = editor.BeatToTime(tempBeat);

            if (newStartTime > currentEvent.endTime)
            {
                //显示原来的正确值
                beat = (editor.TimeToBeat(currentEvent.startTime + 2f) - 8);
                startTimeInputField.text = beat.ToString("0.000");
                return;
            }

            //合法才赋值
            currentEvent.startTime = newStartTime;
            currentEvent.trackEvent.SetStartTime(newStartTime);
            startTimeInputField.text = beat.ToString("0.000");
            editor.SetEventScaleY(currentEvent);
        }
    }

    private void OnEndTimeChanged(string value)
    {
        if (currentEvent == null) return;

        if (float.TryParse(value, out float beat))
        {
            float tempBeat = beat + 8 - editor.TimeToBeat(2f);
            float newEndTime = editor.BeatToTime(tempBeat);

            if (newEndTime < currentEvent.startTime)
            {
                //显示原来的正确值
                beat = (editor.TimeToBeat(currentEvent.endTime + 2f) - 8);
                endTimeInputField.text = beat.ToString("0.000");
                return;
            }

            //合法才赋值
            currentEvent.endTime = newEndTime;
            currentEvent.trackEvent.SetEndTime(newEndTime);
            endTimeInputField.text = beat.ToString("0.000");
            editor.SetEventScaleY(currentEvent);
        }
    }

    private void OnStartValueChange(string value_)
    {
        if (currentEvent == null) return;

        if (float.TryParse(value_, out float value))
        {
            currentEvent.startValue = value;
            currentEvent.trackEvent.startValue = value;
        }
    }

    private void OnEndValueChange(string value_)
    {
        if (currentEvent == null) return;

        if (float.TryParse(value_, out float value))
        {
            currentEvent.endValue = value;
            currentEvent.trackEvent.endValue = value;
        }
    }

    private void OnEasIDChange(string value_)
    {
        if (currentEvent == null) return;

        if (int.TryParse(value_, out int value))
        {
            currentEvent.easID = value;
            currentEvent.trackEvent.easID = value;
        }
    }
}
