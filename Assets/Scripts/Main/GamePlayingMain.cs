using PrsEditor;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GamePlayingMain : MonoBehaviour
{
    [Header("歌曲名称")]
    public TMP_Text chartName;
    [Header("歌曲难度")]
    public TMP_Text chartLevel;
    [Header("游戏时间")]
    public TMP_Text timeText;
    [Header("游戏分数")]
    public TMP_Text scoreText;
    [Header("暂停页面")]
    public GameObject PauseUI;
    [Header("音符预制体")]
    public GameObject notePrefab;
    [Header("连击数")]
    public TMP_Text Combo;
    private int _combo = 0;
    [Header("打击音效")]
    public AudioClip TapSound;
    private AudioSource _audioSource;
    private AudioSource _bgmAudioSource;//背景音乐专用播放器
    private float _bgmPauseTime = 0f;//记录暂停的时间点
    private float _bgmLength = float.MaxValue;//Bgm时长

    [Header("4个轨道Track代码")]
    public Track[] tracks;

    public Chart chart;

    [Header("note对象池根节点")]
    public GameObject PoolRoot;
    GameObjectPool notePool;

    [Header("成绩页面")]
    public GameObject GradeView;
    public TMP_Text Score;
    public TMP_Text Grade;
    public TMP_Text MaxCombo;
    public TMP_Text Accuracy;
    public TMP_Text Perfect;
    public TMP_Text Good;
    public TMP_Text Bad;
    public TMP_Text Miss;
    public TMP_Text Early;
    public TMP_Text Late;
    public TMP_Text Name;
    public GameObject AutoPlay_;

    private int _maxCombo = 0;
    private int _perfect = 0;
    private int _good = 0;
    private int _bad = 0;
    private int _miss = 0;
    private int _early = 0;
    private int _late = 0;

    public float trackHeight = 800f;//轨道总高度（固定800）
    public float notePrefabHeight = 50f;//音符预制体高度（50）
    public float spawnAheadTime = 2f;//音符提前生成时间（秒）

    public int totalWeight;//总权重
    public int currentWeight;//当前权重

    private bool _bgmStarted = false;

    public static float gameTime;

    public static float OffGameTime => gameTime + GameSetting.Offset; // 游戏运行的真实时间（秒）

    /// <summary>
    /// 根据Note对象实例获取GameObj
    /// </summary>
    private readonly Dictionary<Note, GameObject> _noteGameObj = new();

    void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null)
            _audioSource = gameObject.AddComponent<AudioSource>();
        _bgmAudioSource = gameObject.AddComponent<AudioSource>();
        _bgmAudioSource.playOnAwake = false;
        _bgmAudioSource.loop = false;
        _bgmAudioSource.priority = 0;//最高优先级
        _bgmAudioSource.volume = GameSetting.BgmVolume;
        _audioSource.volume = GameSetting.TapVolume;
    }

    private void Start()
    {
        gameTime = 0;
        Combo.text = $"Combo:{_combo}";
        //Init_OnlyTest();
        notePool = new GameObjectPool(notePrefab, PoolRoot.transform);
        notePool.PreCreat(20);//预创建

        //加载谱面
        string json = File.ReadAllText(GameSetting.ChartPath[GameSetting.Index]);
        chart = JsonUtility.FromJson<Chart>(json);
        totalWeight = 0;
        for (int i = 0; i < tracks.Length; i++)
        {
            tracks[i].trackID = i;
            tracks[i].LoadChartData(chart.datas[i]);
            totalWeight += tracks[i].notes.Count * 10;
        }

        chartName.text = chart.chartName;
        chartLevel.text = chart.LevelText;
        scoreText.text = "0000000";
        GameSetting.ChartOffset = chart.offset;
        StartCoroutine(LoadBGMOnly(GameSetting.MusicPath[GameSetting.Index]));
        GameSetting.isPlaying = true;
        PauseUI.SetActive(false);
        GradeView.SetActive(false);
    }

    private void Update()
    {
        if (OffGameTime >= _bgmLength) 
        {
            GameSetting.isPlaying = false;
            OpenGradeView();
        }

        if (GameSetting.isPlaying && Input.GetKeyUp(KeyCode.Escape))
        {
            PauseGame();
        }

        if(!GameSetting.isPlaying && Input.GetKeyDown(KeyCode.Space))
        {
            ContinueButtonOnClick();
        }

        if (GameSetting.isPlaying)
        {
            //Time.deltaTime是上一帧耗时，累加后得到“真实流逝的秒数”
            //无论帧率多少，1秒后gameTime都会+1
            gameTime += Time.deltaTime;
            timeText.text = $"{OffGameTime:F3}s";
            if(GameSetting.isAutoPlay) Combo.text = $"Auto:{_combo}";
            else Combo.text = $"Combo:{_combo}";
            long score = (long)currentWeight * 1000000 / totalWeight;
            scoreText.text = score.ToString("D7");

            if (!_bgmStarted && gameTime > 2f)
            {
                _bgmStarted = true;
                ResumeBGM();
            }

            //生成note
            CreatNotes();

            //移动note
            NotesMove();

            if(GameSetting.isAutoPlay)
            {
                //奥拓普雷先生
                AutoPlay();
            }
            else
            {
                CheckPlayerInput();//检查玩家输入
                CheckMissNotes();//miss检测
            }
        }
    }

    private void PauseGame()
    {
        GameSetting.isPlaying = false;
        PauseUI.SetActive(true);
        if (OffGameTime > 2f)
        {
            PauseBGM();
        }
    }

    private void Init_OnlyTest()
    {
        tracks[0].AddEvent(-2f, 0f, TrackEventType.Alpha, 1f, 0f, 2);
        tracks[0].AddEvent(0f, 0f, TrackEventType.Move_X, -650, -650, 0);
        tracks[0].AddEvent(0.05f, 0.05f, TrackEventType.Alpha, 1, 1, 0);
        tracks[3].AddEvent(-2f, 0f, TrackEventType.Alpha, 1f, 0f, 2);
        tracks[3].AddEvent(0f, 0f, TrackEventType.Move_X, 650, 650, 0);
        tracks[3].AddEvent(0.05f, 0.05f, TrackEventType.Alpha, 1, 1, 0);

        tracks[1].AddTapNote(0.67f);
        tracks[2].AddTapNote(1.17f);
        tracks[2].AddTapNote(1.33f);
        tracks[1].AddTapNote(1.67f);
        tracks[1].AddTapNote(2f);
        tracks[2].AddTapNote(2f);
        tracks[1].AddTapNote(2.33f);
        tracks[2].AddTapNote(2.5f);
        tracks[1].AddTapNote(2.67f);
        tracks[2].AddTapNote(3f);
        tracks[1].AddHoldNote(3.33f, 4f);
        tracks[0].AddEvent(3.33f, 4f, TrackEventType.Move_X, -650, -300, 6);
        tracks[3].AddEvent(3.33f, 4f, TrackEventType.Move_X, 650, 300, 6);

        tracks[2].AddTapNote(4f);
        tracks[1].AddHoldNote(4.67f, 5f);
        tracks[2].AddTapNote(5.17f);
        tracks[1].AddTapNote(5.25f);
        tracks[3].AddTapNote(5.33f);
        tracks[2].AddTapNote(5.5f);
        tracks[1].AddTapNote(5.67f);
        tracks[0].AddTapNote(5.83f);

        tracks[0].AddEvent(6f, 6.67f, TrackEventType.Move_X, -300, -400, 2);
        tracks[1].AddEvent(6f, 6.67f, TrackEventType.Move_X, -100, -200, 2);
        tracks[2].AddEvent(6f, 6.67f, TrackEventType.Move_X, 100, 0, 2);
        tracks[3].AddEvent(6f, 6.67f, TrackEventType.Move_X, 300, 200, 2);
        tracks[2].AddHoldNote(6f, 6.67f);
        tracks[1].AddTapNote(6f);
        tracks[0].AddTapNote(6.33f);
        tracks[1].AddTapNote(6.5f);
        tracks[0].AddTapNote(6.67f);
        tracks[2].AddTapNote(7f);
        tracks[0].AddEvent(6.67f, 7.33f, TrackEventType.Move_X, -400, -300, 3);
        tracks[1].AddEvent(6.67f, 7.33f, TrackEventType.Move_X, -200, -100, 3);
        tracks[2].AddEvent(6.67f, 7.33f, TrackEventType.Move_X, 0, 100, 3);
        tracks[3].AddEvent(6.67f, 7.33f, TrackEventType.Move_X, 200, 300, 3);
        tracks[1].AddHoldNote(7.33f, 8f);
        tracks[3].AddTapNote(7.67f);
        tracks[2].AddTapNote(8f);
        tracks[0].AddEvent(7.33f, 8f, TrackEventType.Move_X, -300, -200, 2);
        tracks[1].AddEvent(7.33f, 8f, TrackEventType.Move_X, -100, 0, 2);
        tracks[2].AddEvent(7.33f, 8f, TrackEventType.Move_X, 100, 200, 2);
        tracks[3].AddEvent(7.33f, 8f, TrackEventType.Move_X, 300, 400, 2);

        tracks[0].AddEvent(8f, 8.67f, TrackEventType.Move_X, -200, -300, 3);
        tracks[1].AddEvent(8f, 8.67f, TrackEventType.Move_X, 0, -100, 3);
        tracks[2].AddEvent(8f, 8.67f, TrackEventType.Move_X, 200, 100, 3);
        tracks[3].AddEvent(8f, 8.67f, TrackEventType.Move_X, 400, 300, 3);
        tracks[0].AddEvent(8f, 8.67f, TrackEventType.Alpha, 1, 0, 3);
        tracks[0].AddEvent(8.67f, 8.67f, TrackEventType.Move_X, -650, -650, 3);
        tracks[3].AddEvent(8f, 8.67f, TrackEventType.Alpha, 1, 0, 3);
        tracks[3].AddEvent(8.67f, 8.67f, TrackEventType.Move_X, 650, 650, 3);
        tracks[2].AddHoldNote(8.67f, 9.33f);
        tracks[1].AddTapNote(9.33f);
        tracks[2].AddEvent(8.67f, 9.33f, TrackEventType.Move_X, 100, -300, 2);
        tracks[2].AddEvent(9.33f, 10f, TrackEventType.Move_X, -300, 100, 3);
        tracks[1].AddHoldNote(10f, 10.67f);
        tracks[2].AddTapNote(10.67f);
        tracks[1].AddEvent(10f, 10.67f, TrackEventType.Move_X, -100, 300, 2);
        tracks[1].AddEvent(10.67f, 11.33f, TrackEventType.Move_X, 300, -100, 3);
        tracks[2].AddTapNote(11.33f);
        tracks[1].AddTapNote(11.67f);
        tracks[2].AddTapNote(11.75f);
        tracks[1].AddHoldNote(11.83f,13.67f);
        tracks[2].AddTapNote(13.67f);
        tracks[2].AddTapNote(14f);
        tracks[0].AddEvent(12.67f, 12.67f, TrackEventType.Move_X, -300, -300, 0);
        tracks[3].AddEvent(12.67f, 12.67f, TrackEventType.Move_X, 300, 300, 0);
        tracks[0].AddEvent(12.67f, 12.67f, TrackEventType.Alpha, 1, 1, 0);
        tracks[0].AddEvent(12.83f, 12.83f, TrackEventType.Alpha, 0, 0, 0);
        tracks[0].AddEvent(13f, 13f, TrackEventType.Alpha, 1, 1, 0);
        tracks[0].AddEvent(13.17f, 13.17f, TrackEventType.Alpha, 0, 0, 0);
        tracks[0].AddEvent(13.33f, 13.33f, TrackEventType.Alpha, 1, 1, 0);
        tracks[0].AddEvent(13.42f, 13.42f, TrackEventType.Alpha, 0, 0, 0);
        tracks[0].AddEvent(13.5f, 13.5f, TrackEventType.Alpha, 1, 1, 0);
        tracks[0].AddEvent(13.58f, 13.58f, TrackEventType.Alpha, 0, 0, 0);
        tracks[0].AddEvent(13.67f, 13.67f, TrackEventType.Alpha, 1, 1, 0);
        tracks[0].AddEvent(13.75f, 13.75f, TrackEventType.Alpha, 0, 0, 0);
        tracks[0].AddEvent(13.83f, 13.83f, TrackEventType.Alpha, 1, 1, 0);
        tracks[0].AddEvent(13.92f, 13.92f, TrackEventType.Alpha, 0, 0, 0);
        tracks[0].AddEvent(14f, 14f, TrackEventType.Alpha, 1, 1, 0);
        tracks[3].AddEvent(12.67f, 12.67f, TrackEventType.Alpha, 1, 1, 0);
        tracks[3].AddEvent(12.83f, 12.83f, TrackEventType.Alpha, 0, 0, 0);
        tracks[3].AddEvent(13f, 13f, TrackEventType.Alpha, 1, 1, 0);
        tracks[3].AddEvent(13.17f, 13.17f, TrackEventType.Alpha, 0, 0, 0);
        tracks[3].AddEvent(13.33f, 13.33f, TrackEventType.Alpha, 1, 1, 0);
        tracks[3].AddEvent(13.42f, 13.42f, TrackEventType.Alpha, 0, 0, 0);
        tracks[3].AddEvent(13.5f, 13.5f, TrackEventType.Alpha, 1, 1, 0);
        tracks[3].AddEvent(13.58f, 13.58f, TrackEventType.Alpha, 0, 0, 0);
        tracks[3].AddEvent(13.67f, 13.67f, TrackEventType.Alpha, 1, 1, 0);
        tracks[3].AddEvent(13.75f, 13.75f, TrackEventType.Alpha, 0, 0, 0);
        tracks[3].AddEvent(13.83f, 13.83f, TrackEventType.Alpha, 1, 1, 0);
        tracks[3].AddEvent(13.92f, 13.92f, TrackEventType.Alpha, 0, 0, 0);
        tracks[3].AddEvent(14f, 14f, TrackEventType.Alpha, 1, 1, 0);

        tracks[3].AddTapNote(15f);
        tracks[1].AddTapNote(15.33f);
        tracks[0].AddTapNote(15.67f);
        tracks[2].AddTapNote(15.83f);
        tracks[0].AddTapNote(16.17f);
        tracks[0].AddTapNote(16.5f);

        SaveChart("Flyburg and Endroll", 12, GameSetting.ChartPath[GameSetting.Index]);
    }


    private void CreatNotes()
    {
        foreach (Track track in tracks)
        {
            if (track != null)
            {
                foreach (Note note in track.notes)
                {
                    if (!note.isSpawn && note.StartTime - spawnAheadTime < OffGameTime)
                    {
                        note.isSpawn = true;
                        float spawnHeight = tracks[note.track].Speed * spawnAheadTime;//计算生成高度
                        //对应轨道的位置基础上修改Y
                        Transform trackTrans = tracks[note.track].trans;
                        Vector3 spawnPos = trackTrans.TransformPoint(new Vector3(0f, spawnHeight, 0f));

                        GameObject noteObj = notePool.Get(spawnPos, Quaternion.identity, tracks[note.track].trans);
                        Color c = noteObj.GetComponent<SpriteRenderer>().color;
                        noteObj.GetComponent<SpriteRenderer>().color = new(c.r, c.g, c.b, 1);
                        if (note.type == NoteType.Hold)
                        {
                            float holdDuration = note.EndTime - note.StartTime;
                            float holdHeight = tracks[note.track].Speed * holdDuration;
                            float scaleY = holdHeight / notePrefabHeight;
                            noteObj.transform.localScale = new(1, scaleY);
                        }

                        _noteGameObj.Add(note, noteObj);
                    }
                }
            }
        }
    }
    private void NotesMove()
    {
        foreach (var notes in _noteGameObj)
        {
            Note note = notes.Key;
            GameObject noteObj = notes.Value;

            switch(note.type)
            {
                case NoteType.Tap:
                    if (noteObj != null && !note.isJudge)
                    {
                        Transform noteTrans = _noteGameObj[note].GetComponent<Transform>();
                        float timeDiff = note.StartTime - OffGameTime;
                        float hight = timeDiff * tracks[note.track].Speed;
                        //更新坐标
                        noteTrans.localPosition = new Vector2(0, hight);
                        noteTrans.rotation = tracks[note.track].trans.rotation;
                        noteTrans.localScale = new(1, noteTrans.localScale.y);
                    }
                    break;
                case NoteType.Hold:
                    if (noteObj == null) break;
                    if (OffGameTime < note.StartTime)//不管有没有判定，没到判定时间都往下掉。
                    {
                        Transform noteTrans = _noteGameObj[note].gameObject.GetComponent<Transform>();
                        //每帧移动的距离=速度×帧耗时
                        float timeDiff = note.StartTime - OffGameTime;
                        float hight = timeDiff * tracks[note.track].Speed;
                        //更新坐标
                        noteTrans.localPosition = new Vector2(0, hight);
                        //随时准确计算自身长度
                        float holdDuration = note.EndTime - note.StartTime;
                        float holdHeight = tracks[note.track].Speed * holdDuration;
                        float scaleY = holdHeight / notePrefabHeight;
                        noteTrans.localScale = new(noteTrans.localScale.x, scaleY);
                        noteTrans.rotation = tracks[note.track].trans.rotation;
                        noteTrans.localScale = new(1, noteTrans.localScale.y);
                    }
                    else if (note.StartTime < OffGameTime && OffGameTime < note.EndTime)
                    {
                        //到判定时间了，要开始收缩Y了，坐标就不变了
                        Transform Trans = noteObj.GetComponent<Transform>();
                        Trans.localPosition = new(0, 0);
                        Trans.rotation = tracks[note.track].trans.rotation;
                        Trans.localScale = new(1, Trans.localScale.y);
                        //计算已判定时长和收缩高度（确保和下落速度同步）
                        float elapsedTime = OffGameTime - note.StartTime;
                        float shrinkHeight = MathF.Abs(tracks[note.track].Speed) * elapsedTime; //收缩高度=速度×时间

                        //计算Hold总高度和剩余ScaleY
                        float totalHoldHeight = MathF.Abs(tracks[note.track].Speed) * (note.EndTime - note.StartTime);
                        float ScaleY = Mathf.Max((totalHoldHeight - shrinkHeight) / notePrefabHeight, 0);
                        if (tracks[note.track].Speed < 0)
                        {
                            ScaleY *= -1; //如果速度是负的则反向收缩
                        }
                        Trans.localScale = new Vector3(1, ScaleY);//修改ScaleY
                    }
                    break;
                default:
                    break;
            }
        }
    }

    private void AutoPlay()
    {
        foreach (Track track in tracks)
        {
            if (track != null)
            {
                foreach (Note note in track.notes)
                {
                    switch (note.type)
                    {
                        case NoteType.Tap:
                            if (!note.isJudge && note.StartTime < OffGameTime)
                            {
                                GameObject tempObj = _noteGameObj[note];
                                JudgeTextManager.ShowJudgeText(tempObj.transform, JudgeTextType.Perfect);
                                note.isJudge = true;
                                _audioSource.PlayOneShot(TapSound, GameSetting.TapVolume);
                                _combo++;
                                _maxCombo++;
                                _perfect++;
                                currentWeight += 10;
                                notePool.Recycle(_noteGameObj[note]);
                                _noteGameObj.Remove(note);
                            }
                            break;
                        case NoteType.Hold:
                            //显示开头Perfect
                            if (note.StartTime <= OffGameTime && OffGameTime < note.EndTime)
                            {
                                note.holdStartJudgeType = JudgeTextType.Perfect;
                                if(!note.isHoldStart)
                                {
                                    _audioSource.PlayOneShot(TapSound, GameSetting.TapVolume);
                                    note.isHoldStart = true;
                                }
                                if (note.HoldJudgeTextTimer >= 0.25f)
                                {
                                    JudgeTextManager.ShowJudgeText(_noteGameObj[note].transform, JudgeTextType.Perfect);
                                    note.HoldJudgeTextTimer = 0;
                                }
                                else
                                {
                                    note.HoldJudgeTextTimer += Time.deltaTime;
                                }

                            }
                            if(note.EndTime < OffGameTime && !note.isJudge)
                            {
                                JudgeTextManager.ShowJudgeText(_noteGameObj[note].transform, JudgeTextType.Perfect);
                                note.isJudge = true;
                                _combo++;
                                _maxCombo++;
                                _perfect++;
                                currentWeight += 10;
                                //判定结束，回收
                                //先把颜色归位（因为玩家miss会降低透明度）
                                SpriteRenderer Sprite = _noteGameObj[note].GetComponent<SpriteRenderer>();
                                Sprite.color = new(Sprite.color.r, Sprite.color.g, Sprite.color.b, 1);
                                notePool.Recycle(_noteGameObj[note]);
                                _noteGameObj.Remove(note);
                            }
                            break;
                        default:
                            break;
                    }
                }
            }
        }
    }

    //玩家输入检测
    private void CheckPlayerInput()
    {
        //轨道与按键映射：0=D, 1=F, 2=J, 3=K
        Dictionary<int, KeyCode> trackKeyMap = new Dictionary<int, KeyCode>()    
        {{0, KeyCode.D},
        {1, KeyCode.F},
        {2, KeyCode.J},
        {3, KeyCode.K} };

        //遍历所有轨道,检测按键按下（接Hold/Tap）
        foreach (var kvp in trackKeyMap)
        {
            int trackID = kvp.Key;
            KeyCode key = kvp.Value;

            if (Input.GetKeyDown(key))
            {
                //检测当前轨道可判定的音符
                JudgeTrackNote(trackID);
            }
        }

        //检测按键Hold松手（断连）
        foreach (var kvp in trackKeyMap)
        {
            int trackID = kvp.Key;
            KeyCode key = kvp.Value;

            if (Input.GetKeyUp(key)) //检测按键抬起
            {
                Track track = tracks[trackID];

                //遍历当前轨道已开始但未断连的Hold
                foreach (Note note in track.notes)
                {
                    if (note.type == NoteType.Hold && note.isHoldStart && !note.isJudge && !note.isHoldBroken)
                    {
                        float remainingBeat = (note.EndTime - OffGameTime) / (60f / chart.bpm);

                        //如果剩下≤0.25拍，不判定Miss，直接正常结束
                        if (remainingBeat <= 0.25f)
                        {
                            //什么都不做，让它自然结束，保留原有判定
                        }
                        else
                        {
                            //超过0.25拍才断连
                            note.isHoldBroken = true;
                            _combo = 0;
                            note.holdStartJudgeType = JudgeTextType.Miss;
                            _miss++;
                            JudgeTextManager.ShowJudgeText(_noteGameObj[note].transform, JudgeTextType.Miss);
                            SpriteRenderer sprite = _noteGameObj[note].GetComponent<SpriteRenderer>();
                            sprite.color = new(sprite.color.r, sprite.color.g, sprite.color.b, 0.3f);
                        }
                    }
                }
            }
        }

        //玩家版本的hold持续消失
        foreach (Track track in tracks)
        {
            if (track != null)
            {
                foreach (Note note in track.notes)
                {
                    if(note.type == NoteType.Hold && note.isHoldStart)
                    {
                        if (OffGameTime < note.EndTime)//Hold还没结束
                        {
                            if (note.HoldJudgeTextTimer >= 0.25f)
                            {
                                JudgeTextManager.ShowJudgeText(_noteGameObj[note].transform, note.holdStartJudgeType);
                                note.HoldJudgeTextTimer = 0;
                            }
                            else
                            {
                                note.HoldJudgeTextTimer += Time.deltaTime;
                            }
                        }
                        if (note.EndTime < OffGameTime && !note.isJudge)
                        {
                            JudgeTextManager.ShowJudgeText(_noteGameObj[note].transform, note.holdStartJudgeType);
                            note.isJudge = true;
                            _combo++;
                            if (_combo > _maxCombo) _maxCombo = _combo;
                            if (note.holdStartJudgeType == JudgeTextType.Perfect)
                            {
                                currentWeight += 10;
                                _perfect++;
                            }
                            else if (note.holdStartJudgeType == JudgeTextType.Good)
                            {
                                currentWeight += 6;
                                _good++;
                                if(note.holdIsEarly) _early++;
                                else _late++;
                            }
                            //判定结束，回收
                            //先把颜色归位（因为玩家miss会降低透明度）
                            SpriteRenderer sprite = _noteGameObj[note].GetComponent<SpriteRenderer>();
                            sprite.color = new(sprite.color.r, sprite.color.g, sprite.color.b, 1);
                            notePool.Recycle(_noteGameObj[note]);
                            _noteGameObj.Remove(note);
                        }
                    }
                }
            }
        }
    }

    //判定指定轨道的音符
    private void JudgeTrackNote(int trackID)
    {
        Track track = tracks[trackID];
        if (track == null) return;

        //找到该轨道未判定的音符中，最接近当前时间的那个
        Note nearestNote = null;
        float minTimeDiff = float.MaxValue;
        float _minTimeDiff = float.MaxValue;

        foreach (Note note in track.notes)
        {
            if (!note.isJudge && !note.isHoldStart)//只检查没有被判定过的
            {
                float timeDiff = OffGameTime - note.StartTime;
                // 只检测时间差在±150ms内的音符
                if (Mathf.Abs(timeDiff) <= 0.15f && Mathf.Abs(timeDiff) < minTimeDiff)
                {
                    minTimeDiff = Mathf.Abs(timeDiff);
                    _minTimeDiff = timeDiff;
                    nearestNote = note;
                }
            }
        }

        //有可判定的音符时执行判定
        if (nearestNote != null)
        {
            JudgeNote(nearestNote, _minTimeDiff);
        }
    }

    //音符判定核心逻辑
    private void JudgeNote(Note note, float timeDiff)
    {
        if (!_noteGameObj.ContainsKey(note)) return;

        GameObject noteObj = _noteGameObj[note];
        JudgeTextType judgeType;
        //判定逻辑
        float absDiff = Mathf.Abs(timeDiff);
        switch (note.type)
        {
            case NoteType.Tap:
                if (absDiff <= 0.055f)//Perfect:±55ms
                {
                    judgeType = JudgeTextType.Perfect;
                    currentWeight += 10;
                    _perfect++;
                }
                else if (absDiff <= 0.11f)//Good:±55-110ms
                {
                    judgeType = JudgeTextType.Good;
                    currentWeight += 6;
                    _good++;
                    if (timeDiff < 0) _early++;
                    else _late++;
                }
                else if (timeDiff < 0 && absDiff <= 0.15f)//Bad: 早于110-150ms
                {
                    judgeType = JudgeTextType.Bad;
                    _bad++;
                }
                else//理论上不会走到这里
                {
                    Debug.Log("怎么会呢???!!!!????!!!!");
                    judgeType = JudgeTextType.Miss;
                }

                //显示判定文本并回收音符
                JudgeTextManager.ShowJudgeText(noteObj.transform, judgeType);
                note.isJudge = true;
                if (judgeType == JudgeTextType.Perfect || judgeType == JudgeTextType.Good)
                {
                    _combo++;
                    if (_combo > _maxCombo) _maxCombo = _combo;
                    _audioSource.PlayOneShot(TapSound, GameSetting.TapVolume);
                }
                else
                {
                    _combo = 0;
                }
                notePool.Recycle(noteObj);
                _noteGameObj.Remove(note);
                break;
            case NoteType.Hold:
                if (note.isHoldStart)
                {
                    judgeType = note.holdStartJudgeType;
                }
                else
                {
                    if (absDiff <= 0.055f)//Perfect:±55ms
                    {
                        judgeType = JudgeTextType.Perfect;
                    }
                    else if (absDiff <= 0.11f)//Good:±55-110ms
                    {
                        judgeType = JudgeTextType.Good;
                        if (timeDiff < 0) note.holdIsEarly = true;
                        else note.holdIsEarly = false;
                    }
                    else if (timeDiff < 0 && absDiff <= 0.15f)//Bad: 早于110-150ms
                    {
                        //Hold没有bad
                        judgeType = JudgeTextType.Good;
                    }
          
                    else//理论上不会走到这里
                    {
                        Debug.Log("怎么会呢???!!!!????!!!!");
                        judgeType = JudgeTextType.Miss;
                    }
                }
                //标记开始，显示判定文本
                note.isHoldStart = true;
                _audioSource.PlayOneShot(TapSound, GameSetting.TapVolume);
                note.holdStartJudgeType = judgeType;
                JudgeTextManager.ShowJudgeText(noteObj.transform, judgeType);
                break;
            default:
                break;
        }
    }

    //检测Miss（超过判定时间110ms）
    private void CheckMissNotes()
    {
        foreach (Track track in tracks)
        {
            if (track == null) continue;

            foreach (Note note in track.notes)
            {
                if (!note.isJudge && (OffGameTime - note.StartTime) > 0.11f)//没有被判定且超过110ms没打击
                {
                    if (_noteGameObj.ContainsKey(note))
                    {
                        if(note.type == NoteType.Tap)
                        {
                            GameObject noteObj = _noteGameObj[note];
                            JudgeTextManager.ShowJudgeText(noteObj.transform, JudgeTextType.Miss);
                            note.isJudge = true;
                            _combo = 0;
                            _miss++;
                            notePool.Recycle(noteObj);
                            _noteGameObj.Remove(note);
                        }
                        else if(note.type == NoteType.Hold && !note.isHoldStart)
                        {
                            //Debug.Log("HoldMiss");
                            //Debug.Log(note.isHoldStart);
                            note.holdStartJudgeType = JudgeTextType.Miss;
                            note.isHoldStart = true;
                            note.isHoldBroken = true;
                            _combo = 0;
                            _miss++;
                            JudgeTextManager.ShowJudgeText(_noteGameObj[note].transform, JudgeTextType.Miss);
                            SpriteRenderer sprite = _noteGameObj[note].GetComponent<SpriteRenderer>();
                            sprite.color = new(sprite.color.r, sprite.color.g, sprite.color.b, 0.3f);
                        }
                    }
                }
            }
        }
    }

    private void SaveChart(string chartName,int level,string path)
    {
        chart = new();
        chart.chartName = chartName;
        chart.chartLevel = level;
        chart.datas = new()
        {
            new TrackData(tracks[0].GetNoteInfoList(), tracks[0].GetTrackEventInfos()),
            new TrackData(tracks[1].GetNoteInfoList(), tracks[1].GetTrackEventInfos()),
            new TrackData(tracks[2].GetNoteInfoList(), tracks[2].GetTrackEventInfos()),
            new TrackData(tracks[3].GetNoteInfoList(), tracks[3].GetTrackEventInfos())
        };
        string json = JsonUtility.ToJson(chart);
        File.WriteAllText(path, json);
    }

    IEnumerator LoadBGMOnly(string audioPath)
    {
        string url = "file://" + audioPath;

        using (var uwr = UnityEngine.Networking.UnityWebRequestMultimedia.GetAudioClip(url, UnityEngine.AudioType.MPEG))
        {
            yield return uwr.SendWebRequest();
            AudioClip clip = UnityEngine.Networking.DownloadHandlerAudioClip.GetContent(uwr);
            _bgmAudioSource.clip = clip;
            _bgmAudioSource.time = 0;

            _bgmLength = _bgmAudioSource.clip.length;
        }
    }

    //暂停BGM
    public void PauseBGM()
    {
        _bgmPauseTime = _bgmAudioSource.time;
        _bgmAudioSource.Pause();
    }

    //继续BGM
    public void ResumeBGM()
    {
        _bgmAudioSource.volume = GameSetting.BgmVolume;
        _bgmAudioSource.time = _bgmPauseTime;
        _bgmAudioSource.Play();
    }

    private void OnDestroy()
    {
        JudgeTextManager.textPool.AllClear();
        notePool.AllClear();
    }

    /// <summary>
    /// 跳转到指定游戏时间，并正确对齐 2s 才开始的 BGM
    /// </summary>
    public void JumpToTime(float targetGameTime)
    {
        targetGameTime -= GameSetting.Offset;
        //停止
        PauseGame();
        //StopAllCoroutines();

        //清空所有音符
        ClearAllNotes();

        //设置游戏时间
        gameTime = targetGameTime;

        //重新加载谱面数据
        for (int i = 0; i < tracks.Length; i++)
        {
            tracks[i].trackID = i;
            tracks[i].LoadChartData(chart.datas[i]);
        }

        //生成当前时间该有的音符
        ForceSpawnNotesAtTime(OffGameTime);

        Combo.text = $"Combo:{_combo}";

        //
        //对齐BGM
        if (gameTime >= 2f)
        {
            //音乐已经在播放，BGM 时间 = 游戏时间 - 2秒
            _bgmPauseTime = gameTime - 2f;

            if (_bgmPauseTime < 0f)
            {
                _bgmPauseTime = 0f;
                _bgmStarted = false;
            }
            else
            {
                _bgmStarted = true;
            }
            _bgmStarted = true;
        }
        else
        {
            //还没到音乐开始时间
            _bgmPauseTime = 0f;
            _bgmStarted = false;
        }
        _bgmAudioSource.time = _bgmPauseTime;
        //变化到当前时间点的轨道事件
        ForceUpdateTrackEvents(OffGameTime);
        //Debug.Log($"跳转成功：gameTime = {gameTime:F3}，真实时间 = {OffGameTime:F3}，BGM时间 = {_bgmAudioSource.time:F3}");
    }

    private void ClearAllNotes()
    {
        foreach (var item in _noteGameObj)
        {
            if (item.Value != null)
                notePool.Recycle(item.Value);
        }
        _noteGameObj.Clear();

        foreach (var track in tracks)
        {
            //重置音符
            foreach (var note in track.notes)
            {
                note.isSpawn = false;
                note.isJudge = false;
                note.isHoldStart = false;
                note.isHoldBroken = false;
                note.HoldJudgeTextTimer = 0;
            }
            //重置轨道事件
            foreach (var evt in track.events)
            {
                evt.isOver = false;
            }
        }
    }

    /// <summary>
    /// 强制生成当前时间点应该存在的所有音符（用于跳转）
    /// </summary>
    private void ForceSpawnNotesAtTime(float currentTime)
    {
        foreach (Track track in tracks)
        {
            if (track == null) continue;

            foreach (Note note in track.notes)
            {
                bool shouldExist = false;

                if (note.type == NoteType.Tap)
                {
                    shouldExist = note.StartTime - spawnAheadTime < currentTime;
                }
                else if (note.type == NoteType.Hold)
                {
                    shouldExist = note.StartTime - spawnAheadTime < currentTime
                               && currentTime < note.EndTime;
                }

                if (shouldExist && !note.isSpawn)
                {
                    SpawnNoteDirectly(note, currentTime);
                }
            }
        }
    }

    /// <summary>
    /// 直接生成一个音符，并设置正确的位置
    /// </summary>
    private void SpawnNoteDirectly(Note note, float currentTime)
    {
        note.isSpawn = true;
        Track track = tracks[note.track];


        //已经完全结束的音符，直接标记判定，不让AutoPlay再处理
        if (currentTime > note.EndTime)
        {
            note.isJudge = true;
            note.isHoldStart = true;
            // 直接回收，不生成
            note.isSpawn = false;
            return;
        }

        //计算该音符当前应该在的位置
        float timeSinceSpawn = currentTime - (note.StartTime - spawnAheadTime);
        float moveDistance = track.Speed * timeSinceSpawn;
        float spawnHeight = track.Speed * spawnAheadTime;
        float currentY = spawnHeight - moveDistance;

        Vector3 spawnPos = track.trans.TransformPoint(new Vector3(0, currentY, 0));
        GameObject noteObj = notePool.Get(spawnPos, Quaternion.identity, track.trans);

        //Hold处理长度
        if (note.type == NoteType.Hold)
        {
            float holdDuration = note.EndTime - note.StartTime;
            float totalHoldHeight = track.Speed * holdDuration;
            float scaleY = totalHoldHeight / notePrefabHeight;
            noteObj.transform.localScale = new Vector3(noteObj.transform.localScale.x, scaleY, 1);

            if (currentTime >= note.StartTime && currentTime <= note.EndTime)
            {
                //正在按住中
                noteObj.transform.localPosition = new Vector3(0, 0, 0);
                note.isHoldStart = true;
                note.holdStartJudgeType = JudgeTextType.Perfect;

                //立刻设置正确的缩放（正在缩短）
                float elapsedTime = currentTime - note.StartTime;
                float shrinkHeight = track.Speed * elapsedTime;
                float remainingScale = Mathf.Max((totalHoldHeight - shrinkHeight) / notePrefabHeight, 0);
                noteObj.transform.localScale = new Vector3(noteObj.transform.localScale.x, remainingScale, 1);
            }
            //已经结束的 Hold
            else if (currentTime > note.EndTime)
            {
                note.isJudge = true; //直接标记已完成
                note.isHoldStart = true;
            }
        }

        _noteGameObj.Add(note, noteObj);
    }

    /// <summary>
    /// 跳转到时间后，强制把轨道事件刷到当前状态
    /// </summary>
    private void ForceUpdateTrackEvents(float currentTime)
    {
        foreach (Track track in tracks)
        {
            foreach (TrackEvent e in track.events)
            {
                if (currentTime < e.StartTime)
                    continue;

                if (currentTime > e.EndTime)
                {
                    e.isOver = true;
                }
                if(currentTime > e.StartTime && currentTime < e.EndTime)
                {
                    //直接执行一帧，把位置/旋转/透明度刷对
                    switch (e.type)
                    {
                        case TrackEventType.Move_X:
                            float x = Easing.Cut(e.StartTime, e.EndTime, currentTime, e.startValue, e.endValue, e.easID);
                            track.trans.position = new(x, track.trans.position.y);
                            break;
                        case TrackEventType.Move_Y:
                            float y = Easing.Cut(e.StartTime, e.EndTime, currentTime, e.startValue, e.endValue, e.easID);
                            track.trans.position = new(track.trans.position.x, y);
                            break;
                        case TrackEventType.Rotate:
                            float z = Easing.Cut(e.StartTime, e.EndTime, currentTime, e.startValue, e.endValue, e.easID);
                            track.trans.rotation = Quaternion.Euler(0, 0, z);
                            break;
                        case TrackEventType.Scale_X:
                            e.startValue = Mathf.Max(e.startValue, 0f);
                            e.endValue = Mathf.Max(e.endValue, 0f);
                            float scale = Easing.Cut(e.StartTime, e.EndTime, currentTime, e.startValue, e.endValue, e.easID);
                            track.trans.localScale = new(scale, track.trans.localScale.y);
                            break;
                        case TrackEventType.Alpha:
                            e.startValue = Mathf.Clamp(e.startValue, 0f, 1f);
                            e.endValue = Mathf.Clamp(e.endValue, 0f, 1f);
                            float a = Easing.Cut(e.StartTime, e.EndTime, currentTime, e.startValue, e.endValue, e.easID);
                            track.sprite.color = new(track.sprite.color.r, track.sprite.color.g, track.sprite.color.b, a);
                            break;
                    }
                }
            }
        }
    }

    public void ExitButtonOnClick()
    {
        GameSetting.isPlayerMode = true;
        SceneManager.LoadScene("ChooseLevelScene");
    }

    public void ReStartButtonOnClick()
    {
        JumpToTime(GameSetting.Offset);
        _combo = 0;
        _maxCombo = 0;
        _perfect = 0;
        _good = 0;
        _bad = 0;
        _miss = 0;
        _early = 0;    
        _late = 0;
        currentWeight = 0;
        GradeView.SetActive(false);
        ContinueButtonOnClick();
    }

    public void ContinueButtonOnClick()
    {
        GameSetting.isPlaying = true;
        PauseUI.SetActive(false);
        if (gameTime > 2f)
        {
            ResumeBGM();
        }
    }

    public void OpenGradeView()
    {
        PauseUI.SetActive(false);
        foreach (var t in tracks)
        {
            t.trans.position = new(0, 1000, 0);
        }
        GradeView.SetActive(true);
        Score.text = scoreText.text;
        long nowScore = long.Parse(scoreText.text);

        double acc = (double)currentWeight / totalWeight;
        Grade.text = (acc * 1000000) switch
        {
            1000000 => "SSS",
            >= 990000 => "SS",
            >= 980000 => "S",
            >= 960000 => "V",
            >= 900000 => "A",
            >= 800000 => "B",
            >= 700000 => "C",
            >= 600000 => "D",
            _ => "F"
        };
        Grade.color = Grade.text switch
        {
            "SSS" => Color.yellow,
            "SS" => Color.yellow,
            "S" => Color.yellow,
            "V" => Color.blue,
            "A" => Color.white,
            "B" => Color.white,
            "C" => Color.white,
            "D" => Color.white,
            "F" => Color.white,
            _ => Color.white
        };
        MaxCombo.text = $"{_maxCombo}";
        Accuracy.text = $"{(acc * 100):F2}%";
        Perfect.text = $"{_perfect}";
        Good.text = $"{_good}";
        Bad.text = $"{_bad}";
        Miss.text = $"{_miss}";
        Early.text = $"{_early}";
        Late.text = $"{_late}";

        Name.text = $"- {chart.chartName} -";
        AutoPlay_.SetActive(GameSetting.isAutoPlay);

        if (!GameSetting.isAutoPlay)//自动游玩不保存成绩
        {
            long.TryParse(chart.score, out long oldScore);

            if (nowScore > oldScore)
            {
                chart.score = scoreText.text;

                string savePath = GameSetting.ChartPath[GameSetting.Index];
                string json = JsonUtility.ToJson(chart, true);
                File.WriteAllText(savePath, json);
            }
        }
    }
}
