using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HoldInfoPrefab : MonoBehaviour
{
    public float startTime;
    public float endTime;
    public int trackId;
    public int TrackId => Math.Clamp(trackId, 0, 4);

    public Note note;

    public void SetInfoByNote(Note note)
    {
        if (note == null || note.type == NoteType.Tap)
            return;
        startTime = note.RealStartTime;
        endTime = note.RealEndTime;
        trackId = note.track;
        this.note = note;
    }

    public Note GetNoteByInfo()
    {
        return new Note(startTime, endTime, trackId, NoteType.Hold);
    }
}
