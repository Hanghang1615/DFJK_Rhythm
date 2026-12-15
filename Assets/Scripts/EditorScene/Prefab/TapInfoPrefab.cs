using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TapInfoPrefab : MonoBehaviour
{

    public float hitTime;
    public int trackId;
    public int TrackId => Math.Clamp(trackId, 0, 4);

    public Note note;

    public void SetInfoByNote(Note note)
    {
        if (note == null || note.type == NoteType.Hold) 
            return;
        hitTime = note.RealStartTime;
        trackId = note.track;
        this.note = note;
    }

    public Note GetNoteByInfo()
    {
        return new Note(hitTime , hitTime, TrackId, NoteType.Tap);
    }
}
