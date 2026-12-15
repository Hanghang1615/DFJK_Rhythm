using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrackEvent
{
    private float startTime;
    private float endTime;
    public TrackEventType type;
    public float startValue;
    public float endValue;
    public int easID = 0;
    public bool isOver = false;

    public float StartTime => startTime + 2f;
    public float EndTime => endTime + 2f;
    public float RealStartTime => startTime;
    public float RealEndTime => endTime;

    public TrackEvent(float startTime, float endTime, TrackEventType type, float startValue, float endValue, int easID)
    {
        this.startTime = startTime;
        this.endTime = endTime;
        this.type = type;
        this.startValue = startValue;
        this.endValue = endValue;
        this.easID = easID;
    }

    public void SetStartTime(float time)
    {
        startTime = time;
    }

    public void SetEndTime(float time)
    {
        endTime = time;
    }

    public TrackEvent(TrackEventInfo info)
    {
        startTime = info.startTime;
        endTime = info.endTime;
        type = (TrackEventType)info.type;
        startValue = info.startValue;
        endValue = info.endValue;
        easID = info.EasID;
    }

    public TrackEventInfo GetInfo() 
    {
        TrackEventInfo info = new();
        info.startTime = startTime;
        info.endTime = endTime;
        info.type = (int)type;
        info.startValue = startValue;
        info.endValue = endValue;
        info.EasID = easID;
        return info;
    }

}

[System.Serializable]
public class TrackEventInfo
{
    public float startTime;
    public float endTime;
    public int type;
    public float startValue;
    public float endValue;
    public int EasID = 0;
}

public enum TrackEventType
{
    Move_X,//X位移
    Move_Y,//Y位移
    Rotate,//旋转
    Scale_X,//X缩放
    Alpha,//透明度
    Speed,//速度
}
