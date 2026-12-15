using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Chart
{
    public int bpm;
    public float offset;
    public string chartName;
    public int chartLevel;
    public string levelCreator;
    public string score;
    public List<TrackData> datas;

    public string LevelText => "Lv." + chartLevel;

    public void AddNote(NoteInfo note,int track)
    {
        track = Math.Clamp(track, 0, 3);
        datas[track].noteList.Add(note);
    }

    public void RemoveNote(Note note)
    {
        NoteInfo infoToRemove = datas[note.track].noteList.Find(info => Mathf.Approximately(info.startTime, note.StartTime));
        datas[note.track].noteList.Remove(infoToRemove);
    }

    public void AddEvent(TrackEventInfo info, int track)
    {
        track = Math.Clamp(track, 0, 3);
        datas[track].trackEventList.Add(info);
    }
}

[System.Serializable]
public class TrackData
{
    public List<NoteInfo> noteList;
    public List<TrackEventInfo> trackEventList;

    public TrackData(List<NoteInfo> noteList, List<TrackEventInfo> trackEventList) 
    {
        this.noteList = noteList;
        this.trackEventList = trackEventList;
    }
}
