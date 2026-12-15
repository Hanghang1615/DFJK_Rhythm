using PrsEditor;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;

public class Track : MonoBehaviour
{
    public Transform trans;
    public SpriteRenderer sprite;
    public int trackID;
    private float _speed = 500f;
    public float Speed => _speed * GameSetting.speedMult;


    public List<Note> notes = new();
    public List<TrackEvent> events = new();
    private float _MoveX;
    private float _MoveY;
    private float _RotateZ;
    private float _ScaleX;
    private float _Alpha;


    public void AddTapNote(float startTime)
    {
        notes.Add(new(startTime, startTime, trackID, NoteType.Tap));
    }
    public void AddHoldNote(float startTime,float endTime)
    {
        if (endTime < startTime)
        {
            (startTime, endTime) = (endTime, startTime);
        }
        endTime = Mathf.Max(endTime, startTime + 0.05f);//最少是0.05秒

        notes.Add(new(startTime, endTime, trackID, NoteType.Hold));
    }

    public void AddEvent(float startTime, float endTime, TrackEventType type, float startValue, float endValue, int easID)
    {
        if (endTime < startTime)
        {
            (startTime, endTime) = (endTime, startTime);
        }
        startTime = Mathf.Max(startTime, -2f);
        endTime = Mathf.Max(endTime, -2f);
        events.Add(new(startTime, endTime, type, startValue, endValue, easID));
    }

    public void LoadChartData(TrackData data)
    {
        //先清空
        notes.Clear();
        events.Clear();
        foreach (NoteInfo noteInfo in data.noteList)
        {
            switch(noteInfo.type)
            {
                case 0:
                    AddTapNote(noteInfo.startTime);
                    break;
                case 1:
                    AddHoldNote(noteInfo.startTime, noteInfo.endTime);
                    break;
                default:
                    break;
            }
        }
        foreach (TrackEventInfo info in data.trackEventList)
        {
            AddEvent(info.startTime, info.endTime, (TrackEventType)info.type, info.startValue, info.endValue, info.EasID);
        }
    }

    public List<NoteInfo> GetNoteInfoList()
    {
        List<NoteInfo> noteInfos = new();
        foreach (Note note in notes)
        {
            noteInfos.Add(note.GetNoteInfo());
        }
        return noteInfos;
    }

    public List<TrackEventInfo> GetTrackEventInfos()
    {
        List<TrackEventInfo> trackEventInfos = new();
        foreach (TrackEvent trackEvent in events)
        {
            trackEventInfos.Add(trackEvent.GetInfo());
        }
        return trackEventInfos;
    }

    private IEnumerator Start()
    {
        //等待所有Start都执行完
        yield return new WaitForEndOfFrame();
        SortEvents();
    }

    private void Update()
    {
        GetTrackFinalValue(GamePlayingMain.OffGameTime,
            out _MoveX, out _MoveY, out _RotateZ, out _ScaleX, out _Alpha, out _speed);

        trans.position = new(_MoveX, _MoveY);
        trans.rotation = Quaternion.Euler(0, 0, _RotateZ);
        trans.localScale = new(_ScaleX, trans.localScale.y);
        sprite.color = new(sprite.color.r, sprite.color.g, sprite.color.b, _Alpha);
    }

    public void SortEvents()
    {
        events.Sort((a, b) => a.StartTime.CompareTo(b.StartTime));
    }

    /// <summary>
    /// 获取指定时间点该轨道的最终属性（位置X、Y，旋转Z，缩放X，透明度，速度）
    /// </summary>
    public void GetTrackFinalValue(float time, out float moveX, out float moveY, out float rotateZ, out float scaleX, out float alpha, out float speed)
    {
        moveX = -300 + trackID * 200;
        moveY = -200f;
        rotateZ = 0f;
        scaleX = 1f;
        alpha = 1f;
        speed = 500f;

        foreach (TrackEvent e in events)
        {
            if (time > e.EndTime)
            {
                switch (e.type)
                {
                    case TrackEventType.Move_X: moveX = e.endValue; break;
                    case TrackEventType.Move_Y: moveY = e.endValue; break;
                    case TrackEventType.Rotate: rotateZ = e.endValue; break;
                    case TrackEventType.Scale_X: scaleX = Mathf.Max(e.endValue, 0f); break;
                    case TrackEventType.Alpha: alpha = Mathf.Clamp(e.endValue, 0f, 1f); break;
                    case TrackEventType.Speed: speed = e.endValue; break;
                }
            }
            else if (e.StartTime < time && time < e.EndTime)
            {
                float value = Easing.Cut(e.StartTime, e.EndTime, time, e.startValue, e.endValue, e.easID);
                switch (e.type)
                {
                    case TrackEventType.Move_X: moveX = value; break;
                    case TrackEventType.Move_Y: moveY = value; break;
                    case TrackEventType.Rotate: rotateZ = value; break;
                    case TrackEventType.Scale_X: scaleX = Mathf.Max(value, 0f); break;
                    case TrackEventType.Alpha: alpha = Mathf.Clamp(value, 0f, 1f); break;
                    case TrackEventType.Speed: speed = value; break;
                }
            }
        }
        
    }
}
