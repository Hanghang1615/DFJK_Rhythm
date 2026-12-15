using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

public class TapInfoControl : MonoBehaviour
{
    public EditorLines editor;

    public TapInfoPrefab currentNote;
    public TMP_InputField hitTimeInputField;
    public TMP_Dropdown trackIdDropdown;

    public void SetTapInfoPrefab(TapInfoPrefab tap)
    {
        //取消绑定旧的
        if (currentNote != null)
        {
            hitTimeInputField.onDeselect.RemoveListener(OnHitTimeChanged);
            trackIdDropdown.onValueChanged.RemoveListener(OnTrackIdChanged);
        }

        currentNote = tap;
        hitTimeInputField.text = (editor.TimeToBeat(tap.hitTime + 2f) - 8).ToString("0.000");
        trackIdDropdown.value = tap.TrackId;

        //绑定新事件
        hitTimeInputField.onDeselect.AddListener(OnHitTimeChanged);
        trackIdDropdown.onValueChanged.AddListener(OnTrackIdChanged);
    }


    private void OnHitTimeChanged(string value)
    {
        if (currentNote == null) return;

        if (float.TryParse(value, out float beat))
        {
            beat = beat + 8 - editor.TimeToBeat(2f);
            currentNote.note.SetStartTime(editor.BeatToTime(beat));
            currentNote.note.SetEndTime(editor.BeatToTime(beat));
            //Debug.Log("改变后："+currentNote.note.StartTime);
            currentNote.hitTime = editor.BeatToTime(beat);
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
