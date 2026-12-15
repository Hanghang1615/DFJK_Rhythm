using PrsEditor;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ChartEditorMain : MonoBehaviour
{
    #region 好多变量看着好烦
    [Header("编辑器")]
    public EditorLines editor;

    [Header("歌曲名称")]
    public TMP_Text chartName;
    [Header("歌曲难度")]
    public TMP_Text chartLevel;
    [Header("游戏时间")]
    public TMP_Text timeText;
    [Header("音符预制体")]
    public GameObject notePrefab;
    [Header("连击数")]
    public TMP_Text Combo;
    private int _combo = 0;
    [Header("打击音效")]
    public AudioClip TapSound;
    private AudioSource _audioSource;
    public AudioSource bgmAudioSource;//背景音乐专用播放器
    public float bgmPauseTime = 0f;//记录暂停的时间点

    [Header("4个轨道Track代码")]
    public Track[] tracks;

    public Chart chart;

    [Header("note对象池根节点")]
    public GameObject PoolRoot;
    public GameObjectPool notePool;


    public Transform textRoot;

    public float trackHeight = 800f;//轨道总高度（固定800）
    public float notePrefabHeight = 50f;//音符预制体高度（50）
    public float spawnAheadTime = 2f;//音符提前生成时间（秒）

    private bool _bgmStarted = false;

    /// <summary>
    /// 根据Note对象实例获取GameObj
    /// </summary>
    //public readonly Dictionary<Note, GameObject> noteGameObj = new();
    //public readonly List<Note> allNoteList = new();
    /* --- --- --- --- --- --- --- --- --- --- */
    public bool isEditor;
    public GameObject EditorView;
    public GameObject EasingFuctionImage;

    public GameObject ExitView;
    #endregion

    void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null)
            _audioSource = gameObject.AddComponent<AudioSource>();
        bgmAudioSource = gameObject.AddComponent<AudioSource>();
        bgmAudioSource.playOnAwake = false;
        bgmAudioSource.loop = false;
        bgmAudioSource.priority = 0;//最高优先级
        bgmAudioSource.volume = GameSetting.BgmVolume;
        _audioSource.volume = GameSetting.TapVolume;
    }

    private void Start()
    {
        GamePlayingMain.gameTime = 0;
        Combo.text = $"Combo:{_combo}";
        notePool = new GameObjectPool(notePrefab, PoolRoot.transform);
        notePool.PreCreat(20);//预创建

        //加载谱面
        string json = File.ReadAllText(GameSetting.ChartPath[GameSetting.Index]);
        chart = JsonUtility.FromJson<Chart>(json);
        for (int i = 0; i < tracks.Length; i++)
        {
            tracks[i].trackID = i;
            tracks[i].LoadChartData(chart.datas[i]);
        }
        chartName.text = chart.chartName;
        chartLevel.text = chart.LevelText;
        GameSetting.ChartOffset = chart.offset;
        editor.bpm = chart.bpm;
        StartCoroutine(LoadBGMOnly(GameSetting.MusicPath[GameSetting.Index]));
        GameSetting.isPlaying = false;
        isEditor = true;
    }

    private void Update()
    {
        if(Input.GetKeyUp(KeyCode.Tab))
        {
            if(isEditor)
            {
                isEditor = false;
                EditorView.SetActive(false);
                editor.HideAll();
            }
            else
            {
                isEditor = true;
                EditorView.SetActive(true);
            }
        }

        EasingFuctionImage.SetActive(Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt));

        if (Input.GetKeyDown(KeyCode.Space))
        {
            if(GameSetting.isPlaying)
            {
                PauseGame();
            }
            else
            {
                ContinueButtonOnClick();
            }
        }
        timeText.text = $"{GamePlayingMain.OffGameTime:F3}s";

        //移动note
        NotesMove();
        UpdateNotes();
        if (GameSetting.isPlaying)
        {

            //Time.deltaTime是上一帧耗时，累加后得到“真实流逝的秒数”
            //无论帧率多少，1秒后gameTime都会+1
            GamePlayingMain.gameTime += Time.deltaTime;

            Combo.text = $"Combo:{_combo}";

            if (!_bgmStarted && GamePlayingMain.gameTime > 2f)
            {
                _bgmStarted = true;
                ResumeBGM();
            }
        }
    }
    #region GamePlaySecne功能

    private void UpdateNotes()
    {
        foreach (Track track in tracks)
        {
            if (track != null)
            {
                foreach (Note note in track.notes)
                {
                    if (note.gameObject == null && InTimeRange(note))
                    {
                        float spawnHeight = tracks[note.track].Speed * spawnAheadTime;//计算生成高度
                        //对应轨道的位置基础上修改Y
                        Transform trackTrans = tracks[note.track].trans;
                        Vector3 spawnPos = trackTrans.TransformPoint(new Vector3(0f, spawnHeight, 0f));

                        GameObject noteObj = notePool.Get(spawnPos, tracks[note.track].trans.rotation, tracks[note.track].trans);
                        if(note.type == NoteType.Hold)
                        {
                            float holdDuration = note.EndTime - note.StartTime;
                            float holdHeight = tracks[note.track].Speed * holdDuration;
                            float scaleY = holdHeight / notePrefabHeight;
                            noteObj.transform.localScale = new(noteObj.transform.localScale.x, scaleY);
                        }

                        note.gameObject = noteObj;
                    }
                    if(note.gameObject != null &&!InTimeRange(note))
                    {
                        notePool.Recycle(note.gameObject);
                        if(GameSetting.isPlaying && note.type == NoteType.Tap)
                        {
                            JudgeTextManager.ShowJudgeText(note.gameObject.transform, JudgeTextType.Perfect);
                            _audioSource.PlayOneShot(TapSound, GameSetting.TapVolume);
                        }
                        //combo
                        note.gameObject.GetComponent<SpriteRenderer>().color = Color.blue;
                        note.gameObject = null;
                    }
                }
            }
        }
    }
    private bool InTimeRange(Note note)
    {
        return note.StartTime - spawnAheadTime < GamePlayingMain.OffGameTime && note.EndTime > GamePlayingMain.OffGameTime;
    }
    private void NotesMove()
    {
        foreach(Track track in tracks)
        {
            foreach (Note note in track.notes)
            {
                switch (note.type)
                {
                    case NoteType.Tap:
                        if (note.gameObject != null && !note.isJudge)
                        {
                            Transform noteTrans = note.gameObject.GetComponent<Transform>();
                            float timeDiff = note.StartTime - GamePlayingMain.OffGameTime;
                            float hight = timeDiff * tracks[note.track].Speed;
                            //更新坐标
                            noteTrans.localPosition = new Vector2(0, hight);
                            noteTrans.rotation = tracks[note.track].trans.rotation;
                            noteTrans.localScale = new(1, noteTrans.localScale.y);
                        }
                        break;
                    case NoteType.Hold:
                        if (note.gameObject == null) break;
                        if (GamePlayingMain.OffGameTime < note.StartTime)//不管有没有判定，没到判定时间都往下掉。
                        {
                            note.isHoldStart = false;
                            Transform noteTrans = note.gameObject.GetComponent<Transform>();
                            //每帧移动的距离=速度×帧耗时
                            float timeDiff = note.StartTime - GamePlayingMain.OffGameTime;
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
                        else if (note.StartTime <= GamePlayingMain.OffGameTime && GamePlayingMain.OffGameTime < note.EndTime)//到判定时间就开始收缩
                        {
                            //到判定时间了，要开始收缩Y了，坐标就不变了
                            Transform Trans = note.gameObject.GetComponent<Transform>();
                            Trans.localPosition = new(0, 0);
                            Trans.rotation = tracks[note.track].trans.rotation;
                            Trans.localScale = new(1, Trans.localScale.y);

                            //计算已判定时长和收缩高度（确保和下落速度同步）
                            float elapsedTime = GamePlayingMain.OffGameTime - note.StartTime;
                            float shrinkHeight = MathF.Abs(tracks[note.track].Speed) * elapsedTime; //收缩高度=速度×时间

                            //计算Hold总高度和剩余ScaleY
                            float totalHoldHeight = MathF.Abs(tracks[note.track].Speed) * (note.EndTime - note.StartTime);
                            float ScaleY = Mathf.Max((totalHoldHeight - shrinkHeight) / notePrefabHeight, 0);
                            if (tracks[note.track].Speed < 0)
                            {
                                ScaleY *= -1; //如果速度是负的则反向收缩
                            }

                            Trans.localScale = new Vector3(Trans.localScale.x, ScaleY);//修改ScaleY
                        }
                        if(GameSetting.isPlaying)
                        {
                            if (note.StartTime < GamePlayingMain.OffGameTime && GamePlayingMain.OffGameTime < note.EndTime)
                            {
                                note.holdStartJudgeType = JudgeTextType.Perfect;
                                if (!note.isHoldStart)
                                {
                                    _audioSource.PlayOneShot(TapSound, GameSetting.TapVolume);
                                    note.isHoldStart = true;
                                }
                                if (note.HoldJudgeTextTimer >= 0.25f)
                                {
                                    JudgeTextManager.ShowJudgeText(note.gameObject.transform, JudgeTextType.Perfect);
                                    note.HoldJudgeTextTimer = 0;
                                }
                                else
                                {
                                    note.HoldJudgeTextTimer += Time.deltaTime;
                                }

                            }
                            if (note.EndTime < GamePlayingMain.OffGameTime && !note.isJudge)
                            {
                                JudgeTextManager.ShowJudgeText(note.gameObject.transform, JudgeTextType.Perfect);
                            }
                        }
                        break;
                    default:
                        break;
                }
            }
        }
    }

    IEnumerator LoadBGMOnly(string audioPath)
    {
        string url = "file://" + audioPath;

        using (var uwr = UnityEngine.Networking.UnityWebRequestMultimedia.GetAudioClip(url, UnityEngine.AudioType.MPEG))
        {
            yield return uwr.SendWebRequest();
            AudioClip clip = UnityEngine.Networking.DownloadHandlerAudioClip.GetContent(uwr);
            bgmAudioSource.clip = clip;
            bgmAudioSource.time = 0;
        }
    }

    //暂停BGM
    public void PauseBGM()
    {
        bgmPauseTime = bgmAudioSource.time;
        bgmAudioSource.Pause();
    }

    //继续BGM
    public void ResumeBGM()
    {
        bgmAudioSource.volume = GameSetting.BgmVolume;
        bgmAudioSource.time = bgmPauseTime;
        bgmAudioSource.Play();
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

        GamePlayingMain.gameTime = targetGameTime;

        //对齐BGM
        if (GamePlayingMain.OffGameTime >= 2f)
        {
            // 音乐已经在播放，BGM 时间 = 游戏时间 - 2秒
            bgmPauseTime = GamePlayingMain.gameTime - 2f;

            if (bgmPauseTime < 0f)
            {
                bgmPauseTime = 0f;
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
            bgmPauseTime = 0f;
            _bgmStarted = false;
        }
        bgmAudioSource.time = bgmPauseTime;
    }

    public void ReStartButtonOnClick()
    {
        JumpToTime(GameSetting.Offset);
        ContinueButtonOnClick();
    }

    public void ContinueButtonOnClick()
    {
        GameSetting.isPlaying = true;
        if (GamePlayingMain.gameTime > 2f)
        {
            ResumeBGM();
        }
    }    

    public void PauseGame()
    {
        GameSetting.isPlaying = false;
        if (GamePlayingMain.gameTime > 2f)
        {
            PauseBGM();
        }
    }
    #endregion

    public void OpenExitView()
    {
        editor.HideAllMode = true;
        editor.HideAll();
        ExitView.SetActive(true);
    }

    public void CloseExitView()
    {
        editor.HideAllMode = false;
        ExitView.SetActive(false);
    }

    public void Exit()
    {
        GameSetting.isPlayerMode = false;
        SceneManager.LoadScene("ChooseLevelScene");
    }
}
