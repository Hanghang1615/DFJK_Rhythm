using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class Note 
{
    private float startTime;
    private float endTime;//仅Hold需要设置
    public NoteType type;
    public GameObject gameObject;

    public float StartTime => startTime + 2f;
    public float EndTime => endTime + 2f;

    public float RealStartTime => startTime;
    public float RealEndTime => endTime;

    public int track;//0-D,1-F,3-J,4-K


    public bool isSpawn = false;//是否已经生成
    public bool isJudge = false;//是否已经判定

    public bool isHoldStart = false; // Hold是否开始判定（玩家接住）
    public float HoldJudgeTextTimer = 0.25f; //Hold判定文字计时器
    public bool isHoldBroken = false; //Hold是否中途断掉
    public JudgeTextType holdStartJudgeType = JudgeTextType.Miss; //记录开头判定等级（Perfect/Good）
    public bool holdIsEarly = true; //记录是early或者late

    public Note(float startTime, float endTime, int track, NoteType type)
    {
        this.startTime = startTime;
        this.endTime = endTime;
        this.track = track;
        this.type = type;
    }

    public Note(NoteInfo noteInfo,int track)
    {
        startTime = noteInfo.startTime;
        endTime = noteInfo.endTime;
        type = (NoteType)noteInfo.type;
        this.track = track;
    }

    public NoteInfo GetNoteInfo()
    {
        NoteInfo info = new();
        info.startTime = startTime;
        info.endTime = endTime;
        info.type = (int)type;
        return info;
    }

    public void SetStartTime(float startTime) 
    {
        this.startTime = startTime;
    }

    public void SetEndTime(float endTime) 
    {
        this.endTime = endTime;
    }
}

[System.Serializable]
public class NoteInfo
{
    public float startTime;
    public float endTime;
    public int type;//0为tap，1为hold
}


public enum NoteType
{
    Tap,
    Hold
}

