using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

public class HoldInfoControl : MonoBehaviour
{
    public EditorLines editor;

    public HoldInfoPrefab currentNote;
    public TMP_InputField startTimeInputField;
    public TMP_InputField endTimeInputField;
    public TMP_Dropdown trackIdDropdown;

    public void SetHoldInfoPrefab(HoldInfoPrefab hold)
    {
        //取消绑定旧的
        if (currentNote != null)
        {
            startTimeInputField.onDeselect.RemoveListener(OnStartTimeChanged);
            endTimeInputField.onDeselect.RemoveListener(OnEndTimeChanged);
            trackIdDropdown.onValueChanged.RemoveListener(OnTrackIdChanged);
        }

        currentNote = hold;
        startTimeInputField.text = (editor.TimeToBeat(hold.startTime + 2f) - 8).ToString("0.000");
        endTimeInputField.text = (editor.TimeToBeat(hold.endTime + 2f) - 8).ToString("0.000");
        trackIdDropdown.value = hold.TrackId;

        //绑定新事件
        startTimeInputField.onDeselect.AddListener(OnStartTimeChanged);
        endTimeInputField.onDeselect.AddListener(OnEndTimeChanged);
        trackIdDropdown.onValueChanged.AddListener(OnTrackIdChanged);
    }


    private void OnStartTimeChanged(string value)
    {
        if (currentNote == null) return;

        if (float.TryParse(value, out float beat))
        {
            float tempBeat = beat + 8 - editor.TimeToBeat(2f);
            float newStartTime = editor.BeatToTime(tempBeat);

            if (newStartTime >= currentNote.endTime)
            {
                //显示原来的正确值
                beat = (editor.TimeToBeat(currentNote.startTime + 2f) - 8);
                startTimeInputField.text = beat.ToString("0.000");
                return;
            }

            //合法才赋值
            currentNote.startTime = newStartTime;
            currentNote.note.SetStartTime(newStartTime);
            startTimeInputField.text = beat.ToString("0.000");
            editor.SetHoldScaleY(currentNote);
        }
    }

    private void OnEndTimeChanged(string value)
    {
        if (currentNote == null) return;

        if (float.TryParse(value, out float beat))
        {
            float tempBeat = beat + 8 - editor.TimeToBeat(2f);
            float newEndTime = editor.BeatToTime(tempBeat);

            if (newEndTime <= currentNote.startTime)
            {
                //显示原来的正确值
                beat = (editor.TimeToBeat(currentNote.endTime + 2f) - 8);
                endTimeInputField.text = beat.ToString("0.000");
                return;
            }

            //合法才赋值
            currentNote.endTime = newEndTime;
            currentNote.note.SetEndTime(newEndTime);
            endTimeInputField.text = beat.ToString("0.000");
            editor.SetHoldScaleY(currentNote);
        }
    }


    private void OnTrackIdChanged(int value)
    {
        if (currentNote == null) return;

        editor.main.tracks[currentNote.trackId].notes.Remove(currentNote.note);
        currentNote.note.track = value;
        editor.main.tracks[currentNote.trackId].notes.Add(currentNote.note);
        currentNote.trackId = value;

        currentNote.note.gameObject.transform.SetParent(editor.main.tracks[currentNote.trackId].trans);
        currentNote.note.gameObject.transform.localScale = Vector3.one;
        currentNote.note.gameObject.transform.localRotation = editor.main.tracks[currentNote.trackId].trans.rotation;
    }
}
