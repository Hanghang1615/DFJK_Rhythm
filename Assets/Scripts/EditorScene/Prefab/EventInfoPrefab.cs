using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EventInfoPrefab : MonoBehaviour
{
    public TrackEvent trackEvent;
    public TrackEventType eventType;
    public float startTime;
    public float endTime;
    public float startValue;
    public float endValue;
    public int easID;
    public int trackID;

    public void SetByEvent(TrackEvent e, int trackID)
    {
        trackEvent = e;
        eventType = e.type;
        startTime = e.StartTime -2f;
        endTime = e.EndTime - 2f;
        startValue = e.startValue;
        endValue = e.endValue;
        easID = e.easID;
        this.trackID = trackID;
    }

    public TrackEvent GetEventByInfo()
    {
        return new TrackEvent(startTime, endTime, eventType, startValue, endValue, easID);
    }
}
