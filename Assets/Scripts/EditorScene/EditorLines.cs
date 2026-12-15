using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum SelectionType
{
    None,
    Note,
    TrackEvent
}


public class EditorLines : MonoBehaviour
{
    [Header("ChartEditorMain")]
    public ChartEditorMain main;
    [Header("预制体根物体")]
    public Transform prefabRoot;
    [Header("提示文本的根物体")]
    public Transform textRoot;

    [Header("编辑器Tap预制体")]
    public GameObject tapPrefab;
    [Header("tap信息页面及控制器")]
    public GameObject tapInfoView;
    public TapInfoControl tapInfoControl;

    [Header("编辑器Hold预制体")]
    public GameObject holdPrefab;
    [Header("hold信息页面及控制器")]
    public GameObject holdInfoView;
    public HoldInfoControl holdInfoControl;

    [Header("编辑器Event预制体")]
    public GameObject eventPrefab;
    [Header("event信息页面及控制器")]
    public GameObject eventInfoView;
    public EventInfoControl eventInfoControl;
    public GameObject tips;
    private bool tipsActive = true;

    [Header("谱面信息及编辑器设置页面")]
    public GameObject normolInfoView;
    public TMP_Text modeText;

    [Header("Beat数字")]
    public GameObject numberPrefab;
    public Transform numberRoot;

    [Header("时间进度条")]
    public Slider timeSlider;
    private float audioLength;

    [Header("编辑器基础属性")]
    public bool noteMode = true; //true=>音符编辑|false=>事件编辑
    public int bpm = 180;
    public int horizontalCount = 2;
    public float MouseStep;

    private readonly List<LineRenderer> lines = new();

    public GameObjectPool tapNotePool; //Tap音符对象池
    public GameObjectPool holdNotePool; //Hold音符对象池
    public readonly List<GameObjectPool> eventPools = new(); //4个轨道事件的对象池
    public GameObjectPool numberPool; //Number对象池

    private GameObject selectedItem; //当前选中的note或event
    private bool holdLock = false; //Hold锁
    private bool eventLock = false; //Event锁
    private float tempHoldStartTime;

    private int event_trackID = 0;

    public float beatPixelHeight = 265f;//每拍占据的像素高度
    public bool HideAllMode = false;

    //多选功能(HashSet不允许重复的元素被添加)
    public readonly HashSet<Note> multipleChoiceNotes = new();
    public readonly HashSet<TrackEvent> multipleChoiceEvents = new();
    public readonly HashSet<GameObject> multipleChoiceItems = new();
    public SelectionType multipleChoicetype = SelectionType.None;

    //剪贴板
    private readonly List<Note> clipboardNotes = new();
    private readonly List<TrackEvent> clipboardEvents = new();
    #region 一些常量
    private readonly float baseY = -250f;//基准线Y（lines[0]）
    private readonly float MaxY = 300f;//竖线最高点Y
    private readonly float MinY = -250f;//竖线最低点Y
    private readonly float MaxX = -450f;//横线最左点X
    private readonly float MinX = 200f;//横线最右点X

    //四个轨道对应的4根竖线的X坐标
    private readonly float X1 = -400;
    private readonly float X2 = -290;
    private readonly float X3 = -180;
    private readonly float X4 = -70;
    private readonly float X5 = 40;
    private readonly float X6 = 150;
    
    private Color originalColor = Color.white; // 原始颜色
    private Color selectedColor = Color.green; // 选中颜色
    #endregion


    private IEnumerator Start()
    {
        LinesInit();
        tapNotePool = new GameObjectPool(tapPrefab, prefabRoot);
        holdNotePool = new GameObjectPool(holdPrefab, prefabRoot);
        eventPools.Add(new GameObjectPool(eventPrefab, prefabRoot));
        eventPools.Add(new GameObjectPool(eventPrefab, prefabRoot));
        eventPools.Add(new GameObjectPool(eventPrefab, prefabRoot));
        eventPools.Add(new GameObjectPool(eventPrefab, prefabRoot));
        numberPool = new GameObjectPool(numberPrefab, numberRoot);
        // 等待BGM加载完毕
        yield return new WaitUntil(() => main.bgmAudioSource.clip != null);

        // 读取真实音频长度
        audioLength = main.bgmAudioSource.clip.length;

        // 注册Slider事件
        if (timeSlider != null)
            timeSlider.onValueChanged.AddListener(OnTimeSliderChanged);
        //等待所有Start都执行完
        yield return new WaitForEndOfFrame();
        AllItemInit();
        HideAll();
    }

    private void Update()
    {
        if(main.isEditor)
        {
            HandleMouseWheelTime();
            if (!HideAllMode) 
            {
                DrawLines(GamePlayingMain.OffGameTime);
                UpdateSpawnedItems();
            }

            if (main.isEditor && timeSlider != null && audioLength > 0)
            {
                float currentTime = GamePlayingMain.OffGameTime - GameSetting.ChartOffset;
                timeSlider.SetValueWithoutNotify(Mathf.Clamp01(currentTime / audioLength));
            }

            //放置：Q-Tap，W-Hold，E-事件（L可以查看每根竖线代表的事件类型）
            if (noteMode)
            {
                if (Input.GetKeyUp(KeyCode.Q))
                {
                    if (holdLock) JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置Hold！", Color.red, 1.5f);
                    else CrateTapInfo();
                }
                if (Input.GetKeyUp(KeyCode.W))
                {
                    CrateHoldInfo();
                }
            }
            else
            {
                if (Input.GetKeyUp(KeyCode.E))
                {
                    CrateEventInfo();
                }
                if (Input.GetKeyUp(KeyCode.L))
                {
                    tipsActive = !tipsActive;
                    tips.SetActive(tipsActive);
                }
            }

            //鼠标左右键，左键选中，右键删除当前选中的那一个。如果按下Ctrl还可以进行多选
            if (Input.GetMouseButtonDown(0))
            {
                if (holdLock) JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置Hold！", Color.red, 1.5f);
                else if (eventLock) JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置事件！", Color.red, 1.5f);
                else CheckClickItem();
            }
            if (Input.GetMouseButtonDown(1))
            {
                if (holdLock) JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置Hold！", Color.red, 1.5f);
                else if (eventLock) JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置事件！", Color.red, 1.5f);
                else TryDeleteSelectedItem();
            }

            //Delete或D删除（删除所有选中的内容，包括多选）
            if (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.D))
            {
                if (holdLock) JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置Hold！", Color.red, 1.5f);
                else if (eventLock) JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置事件！", Color.red, 1.5f);
                else DeleteAllInMultiSelection();
            }

            if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
            {
                //Ctrl+0：打开note编辑页面
                if (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0))
                {
                    if (holdLock)
                    {
                        JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置Hold！", Color.red, 1.5f);
                        return;
                    }
                    else if (eventLock)
                    {
                        JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置事件！", Color.red, 1.5f);
                        return;
                    }
                    HideAll();
                    ShowView(null);
                    noteMode = true;
                    modeText.text = "Note\nMode";
                }

                //Ctrl+(1-4)：对应四个轨道的事件
                else if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
                    SwitchEventMode(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
                    SwitchEventMode(1);
                else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
                    SwitchEventMode(2);
                else if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4))
                    SwitchEventMode(3);

                //Ctrl+S：保存
                if (Input.GetKeyDown(KeyCode.S))
                {
                    if (holdLock) JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置Hold！", Color.red, 1.5f);
                    else if (eventLock) JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置事件！", Color.red, 1.5f);
                    else SaveCurrentChart();
                }
                //Ctrl+C：复制
                else if (Input.GetKeyDown(KeyCode.C))
                {
                    if (holdLock) JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置Hold！", Color.red, 1.5f);
                    else if (eventLock) JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置事件！", Color.red, 1.5f);
                    else CopyMultiSelection();
                }
                //Ctrl+X：剪贴
                else if (Input.GetKeyDown(KeyCode.X))
                {
                    if (holdLock) JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置Hold！", Color.red, 1.5f);
                    else if (eventLock) JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置事件！", Color.red, 1.5f);
                    else
                    {
                        CopyMultiSelection();
                        DeleteAllInMultiSelection();
                    }
                }
                //Ctrl+V：粘贴
                else if (Input.GetKeyDown(KeyCode.V))
                {
                    if (holdLock) JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置Hold！", Color.red, 1.5f);
                    else if (eventLock) JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置事件！", Color.red, 1.5f);
                    else PasteFromClipboard();
                }
                //Ctrl+B：镜像粘贴
                else if (Input.GetKeyDown(KeyCode.B))
                {
                    if (holdLock) JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置Hold！", Color.red, 1.5f);
                    else if (eventLock) JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置事件！", Color.red, 1.5f);
                    else MirrorPasteFromClipboard();
                }
            }

            //ESC
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                DeselectCurrentNote(); 
            }
        }
    }

    public void LinesInit()
    {
        lines.Clear();
        for (int i = 0; i < 200; i++)
        {
            GameObject lineObj = new("Line_" + i);
            lineObj.transform.SetParent(transform);
            LineRenderer lr = lineObj.AddComponent<LineRenderer>();
            lines.Add(lr);

            lr.startWidth = 3;
            lr.endWidth = 3;
            lr.positionCount = 2;
            lr.useWorldSpace = true;

            lines[i].SetPosition(0, Vector3.zero);
            lines[i].SetPosition(1, Vector3.zero);

            lr.material = new Material(Shader.Find("Sprites/Default"));

        }
    }

    public void AllItemInit()
    {
        foreach (Track track in main.tracks)
        {
            foreach (Note note in track.notes)
            {
                if(note.type == NoteType.Tap)
                {
                    GameObject noteObj = tapNotePool.Get(Vector3.zero, Quaternion.identity, prefabRoot);
                    TapInfoPrefab tapInfo = noteObj.GetComponent<TapInfoPrefab>();
                    tapInfo.SetInfoByNote(note);
                }
                else //NoteType.Hold
                {
                    GameObject noteObj = holdNotePool.Get(Vector3.zero, Quaternion.identity, prefabRoot);
                    HoldInfoPrefab holdInfo = noteObj.GetComponent<HoldInfoPrefab>();
                    holdInfo.SetInfoByNote(note);
                    SetHoldScaleY(holdInfo);
                }
            }

            foreach (TrackEvent trackEvent in track.events)
            {
                GameObject eventObj = eventPools[track.trackID].Get(Vector3.zero, Quaternion.identity, prefabRoot);
                EventInfoPrefab eventInfo = eventObj.GetComponent<EventInfoPrefab>();
                eventInfo.SetByEvent(trackEvent, track.trackID);
                SetEventScaleY(eventInfo);
            }
        }

        numberPool.PreCreat(10);
    }

    public void DrawLines(float gameTime)
    {
        float beatDuration = BeatToTime(1);
        float currentBeat = gameTime / beatDuration;//加载3beat
        float endBeat = currentBeat + 2;//加载2beat
        int firstIntBeat = Mathf.FloorToInt(currentBeat);
        int endIntBeat = Mathf.CeilToInt(endBeat);
        //假如现在是第1.5拍，要加载2拍就是1.5-3.5拍，第1拍在y=-250，第3.5拍在y=280，横线的x范围是[-450,200]。
        //其中要加载的整数牌就只有1，2，3，4。
        for (int i = 0; i <= 6; i++)
        {
            if (i == 0) 
            {
                lines[i].startColor = Color.red;
                lines[i].endColor = Color.red;
                lines[i].SetPosition(0, new Vector3(MinX, baseY));
                lines[i].SetPosition(1, new Vector3(MaxX, baseY));
                continue;
            }
            lines[i].startColor = Color.yellow;
            lines[i].endColor = Color.yellow;
            lines[i].SetPosition(0, new Vector3(-400 + (i - 1) * 110, MaxY));
            lines[i].SetPosition(1, new Vector3(-400 + (i - 1) * 110, MinY));
            if (noteMode && (i == 1 || i == 6)) 
            {
                lines[i].SetPosition(0, Vector3.zero);
                lines[i].SetPosition(1, Vector3.zero);
            }
        }

        //清空数字
        foreach (var n in numberPool.AllCreatedObjects())
        {
            n.GetComponent<TextMesh>().text = "";
        }
        float firstY = -250 - (currentBeat - firstIntBeat) * beatPixelHeight;
        int extraIndex = 0;

        for (int i = 0; i <= endIntBeat - firstIntBeat; i++) 
        {
            //画整数拍
            if (7 + i > lines.Count) break;
            lines[7 + i].startColor = Color.green;
            lines[7 + i].endColor = Color.green;
            float lineY = firstY + beatPixelHeight * i;
            lines[7 + i].SetPosition(0, new Vector3(MinX, lineY));
            lines[7 + i].SetPosition(1, new Vector3(MaxX, lineY));

            //显示Beat数字
            if (i < numberPool.AllCreatedObjects().Count)
            {
                var numObj = numberPool.AllCreatedObjects()[i];
                var tmp = numObj.GetComponent<TextMesh>();
                if (tmp != null)
                {
                    tmp.text = (firstIntBeat + i - 8).ToString();
                    numObj.transform.position = new Vector3(-490f, lineY, 0);
                    numObj.SetActive(true);
                }
            }


            for (int j = 1; j < horizontalCount; j++) 
            {
                //画非整数拍（当前整数拍的上面n个）
                if (11 + extraIndex > lines.Count) break;
                lines[11 + extraIndex].startColor = Color.blue;
                lines[11 + extraIndex].endColor = Color.blue;
                lines[11 + extraIndex].SetPosition(0, new Vector3(MinX, firstY + beatPixelHeight * i + beatPixelHeight / horizontalCount * j));
                lines[11 + extraIndex].SetPosition(1, new Vector3(MaxX, firstY + beatPixelHeight * i + beatPixelHeight / horizontalCount * j));
                extraIndex++;
            }
        }
    }

    private void HandleMouseWheelTime()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");

        if (Mathf.Abs(scroll) > 0.01f)
        {
            float targetGameTime = GamePlayingMain.OffGameTime + scroll * MouseStep;
            targetGameTime = Mathf.Max(targetGameTime, GameSetting.Offset - 1f);

            main.JumpToTime(targetGameTime);
        }
    }

    public void HideAll()
    {
        foreach (LineRenderer line in lines) 
        {
            line.SetPosition(0, Vector3.zero);
            line.SetPosition(1, Vector3.zero);
        }

        foreach (var tap in tapNotePool.AllCreatedObjects())
        {
            tap.SetActive(false);
        }
        foreach (var hold in holdNotePool.AllCreatedObjects())
        {
            hold.SetActive(false);
        }
        foreach (var pool in eventPools)
        {
            foreach (var e in pool.AllCreatedObjects())
            {
                e.SetActive(false);
            }
        }
        foreach (var n in numberPool.AllCreatedObjects())
        {
            n.GetComponent<TextMesh>().text = "";
        }
        tips.SetActive(false);
    }

    private void UpdateSpawnedItems()
    {
        float currentTime = GamePlayingMain.OffGameTime;
        float beatDuration = BeatToTime(1);
        float currentBeat = currentTime / beatDuration;

        //可见区域
        float visibleStartBeat = currentBeat - 1f;
        float visibleEndBeat = currentBeat + 3f;
        if(noteMode)
        {
            //tap
            foreach (GameObject obj in tapNotePool.AllCreatedObjects())
            {
                TapInfoPrefab info = obj.GetComponent<TapInfoPrefab>();
                if (info == null) continue;

                float targetBeat = TimeToBeat(info.hitTime + 2f);

                if (targetBeat >= visibleStartBeat && targetBeat <= visibleEndBeat)
                {
                    if (!obj.activeSelf)
                        obj.SetActive(true);

                    float beatOffset = targetBeat - currentBeat;
                    float y = baseY + beatOffset * beatPixelHeight;

                    float x = info.trackId switch
                    {
                        0 => X2,
                        1 => X3,
                        2 => X4,
                        3 => X5,
                        _ => 0
                    };

                    obj.transform.position = new Vector2(x, y);
                }
                else
                {
                    if (obj.activeSelf)
                        obj.SetActive(false);
                }
            }
            //hold
            foreach (GameObject obj in holdNotePool.AllCreatedObjects())
            {
                HoldInfoPrefab info = obj.GetComponent<HoldInfoPrefab>();
                if (info == null) continue;

                float targetStartBeat = TimeToBeat(info.startTime + 2f);
                float targetEndBeat = TimeToBeat(info.endTime + 2f);
                //开始小于可视的end，结束大于可视的start就展示
                //或者这么说，只有开始都大于可视end了或者结束还小于可视start就不显示
                if (targetEndBeat >= visibleStartBeat && targetStartBeat <= visibleEndBeat)
                {
                    if (!obj.activeSelf)
                        obj.SetActive(true);

                    float beatOffset = targetStartBeat - currentBeat;
                    float y = baseY + beatOffset * beatPixelHeight;

                    float x = info.trackId switch
                    {
                        0 => X2,
                        1 => X3,
                        2 => X4,
                        3 => X5,
                        _ => 0
                    };

                    obj.transform.position = new Vector2(x, y);
                }
                else
                {
                    if (obj.activeSelf)
                        obj.SetActive(false);
                }
            }
        }
        else
        {
            //event
            foreach(GameObject obj in eventPools[event_trackID].AllCreatedObjects())
            {
                EventInfoPrefab info = obj.GetComponent<EventInfoPrefab>();
                if (info == null) continue;

                float targetStartBeat = TimeToBeat(info.startTime + 2f);
                float targetEndBeat = TimeToBeat(info.endTime + 2f);
                if (targetEndBeat >= visibleStartBeat && targetStartBeat <= visibleEndBeat)
                {
                    if (!obj.activeSelf)
                        obj.SetActive(true);

                    float beatOffset = targetStartBeat - currentBeat;
                    float y = baseY + beatOffset * beatPixelHeight;

                    float x = info.eventType switch
                    {
                        TrackEventType.Move_X => X1,
                        TrackEventType.Move_Y => X2,
                        TrackEventType.Rotate => X3,
                        TrackEventType.Scale_X => X4,
                        TrackEventType.Alpha => X5,
                        TrackEventType.Speed => X6,
                        _ => 0
                    };

                    obj.transform.position = new Vector2(x, y);
                }
                else
                {
                    if (obj.activeSelf)
                        obj.SetActive(false);
                }
            }
        }
    }

    /// <summary>
    /// 传入坐标，返回最近的横竖线交点坐标（自动吸附）
    /// </summary>
    /// <param name="inputPos">鼠标/输入坐标</param>
    /// <returns>最近横竖线的交点</returns>
    public Vector2 GetNearestLineIntersection(Vector2 inputPos,bool only_4 = false)
    {
        //收集所有有效竖线（lines[1]-lines[6]）
        List<Vector2> verticalLineXPositions = new List<Vector2>();
        for (int i = 1; i <= 6; i++)
        {
            if (i >= lines.Count) break;
            if (only_4 && (i == 1 || i == 6)) 
            {
                continue;//只选4竖线的时候，跳过两边的线
            }
            LineRenderer line = lines[i];
            //跳过无效线
            if (line.GetPosition(0) == Vector3.zero && line.GetPosition(1) == Vector3.zero)
                continue;

            //竖线的X坐标固定，取第一个点的X
            float x = line.GetPosition(0).x;
            verticalLineXPositions.Add(new Vector2(x, 0));
        }

        //收集所有有效横线（lines[0] + lines[7]及以后）
        List<Vector2> horizontalLineYPositions = new List<Vector2>();
        for (int i = 0; i < lines.Count; i++)
        {
            //跳过1-6竖线
            if (i >= 1 && i <= 6)
                continue;
            LineRenderer line = lines[i];
            if (line.GetPosition(0) == Vector3.zero && line.GetPosition(1) == Vector3.zero)
                continue;

            // 横线Y坐标固定，取第一个点的Y
            float y = line.GetPosition(0).y;
            horizontalLineYPositions.Add(new Vector2(0, y));
        }

        //找到最近的竖线X
        float nearestX = inputPos.x;
        float minXDistance = float.MaxValue;
        foreach (var vLine in verticalLineXPositions)
        {
            float distance = Mathf.Abs(inputPos.x - vLine.x);
            if (distance < minXDistance)
            {
                minXDistance = distance;
                nearestX = vLine.x;
            }
        }

        //找到最近的横线Y
        float nearestY = inputPos.y;
        float minYDistance = float.MaxValue;
        foreach (var hLine in horizontalLineYPositions)
        {
            float distance = Mathf.Abs(inputPos.y - hLine.y);
            if (distance < minYDistance)
            {
                minYDistance = distance;
                nearestY = hLine.y;
            }
        }

        //返回交点
        return new Vector2(nearestX, nearestY);
    }

    /// <summary>
    /// 根据屏幕Y坐标，计算出对应的真实游戏时间（结合当前滚动时间）
    /// </summary>
    /// <param name="worldY">世界坐标的Y值</param>
    /// <returns>对应的时间（s）</returns>
    public float YToGameTime(float worldY)
    {
        float beatDuration = BeatToTime(1);//每拍时长
        float currentGameTime = GamePlayingMain.OffGameTime;
        float currentBeat = currentGameTime / beatDuration;

        float yOffset = worldY - baseY;//计算Y相对于基准线的偏移量
        float beatOffset = yOffset / beatPixelHeight;//用Y偏移量计算beat偏移量
        float targetBeat = currentBeat + beatOffset;//用beat偏移量计算目标总节拍
        float targetTime = targetBeat * beatDuration;//把节拍数转换成时间

        return targetTime;
    }

    public void CrateTapInfo()
    {
        //获取吸附位置
        var snappedPos = GetSnappedMousePosition();
        if (!snappedPos.HasValue) return;

        //生成Prefab
        GameObject noteObj = tapNotePool.Get(snappedPos.Value, Quaternion.identity, prefabRoot);

        //赋值信息
        TapInfoPrefab tapInfo = noteObj.GetComponent<TapInfoPrefab>();
        if (tapInfo == null) return;

        tapInfo.hitTime = YToGameTime(snappedPos.Value.y) - 2f;
        tapInfo.trackId = snappedPos.Value.x switch
        {
            float x when Mathf.Approximately(x, X2) => 0,
            float x when Mathf.Approximately(x, X3) => 1,
            float x when Mathf.Approximately(x, X4) => 2,
            float x when Mathf.Approximately(x, X5) => 3,
            _ => 0
        };

        Note newNote = tapInfo.GetNoteByInfo();
        tapInfo.note = newNote;
        main.tracks[newNote.track].notes.Add(newNote);
    }

    public void CrateHoldInfo()
    {
        if(!holdLock)//第一次按，获取开始时间信息
        {
            //获取吸附位置
            var snappedPos = GetSnappedMousePosition();
            if (!snappedPos.HasValue) return;

            tempHoldStartTime = YToGameTime(snappedPos.Value.y) - 2f;
            JudgeTextManager.ShowJudgeText(textRoot, "按ESC取消放置", Color.white, 1.5f);
            holdLock = true;
        }
        else//第二次按，生成Hold
        {
            //获取吸附位置
            var snappedPos = GetSnappedMousePosition();
            if (!snappedPos.HasValue) return;
            //生成Prefab
            GameObject noteObj = holdNotePool.Get(snappedPos.Value, Quaternion.identity, prefabRoot);

            //赋值信息
            HoldInfoPrefab holdInfo = noteObj.GetComponent<HoldInfoPrefab>();
            if (holdInfo == null) return;

            holdInfo.startTime = tempHoldStartTime;
            holdInfo.endTime = YToGameTime(snappedPos.Value.y) - 2f;
            holdInfo.trackId = snappedPos.Value.x switch
            {
                float x when Mathf.Approximately(x, X2) => 0,
                float x when Mathf.Approximately(x, X3) => 1,
                float x when Mathf.Approximately(x, X4) => 2,
                float x when Mathf.Approximately(x, X5) => 3,
                _ => 0
            };

            //时间修正
            if (holdInfo.endTime < holdInfo.startTime)
            {
                (holdInfo.endTime, holdInfo.startTime) = (holdInfo.startTime, holdInfo.endTime);
            }
            holdInfo.endTime = MathF.Max(holdInfo.startTime + 0.1f, holdInfo.endTime);
            //修正长度
            SetHoldScaleY(holdInfo);

            Note newNote = holdInfo.GetNoteByInfo();
            holdInfo.note = newNote;
            main.tracks[newNote.track].notes.Add(newNote);
            holdLock = false;
        }
    }

    public void CrateEventInfo()
    {
        if (!eventLock)//第一次按，获取开始时间信息
        {
            //获取吸附位置
            var snappedPos = GetSnappedMousePosition(false);
            if (!snappedPos.HasValue) return;

            tempHoldStartTime = YToGameTime(snappedPos.Value.y) - 2f;
            JudgeTextManager.ShowJudgeText(textRoot, "按ESC取消放置", Color.white, 1.5f);
            eventLock = true;
        }
        else//第二次按，生成Event
        {
            //获取吸附位置
            var snappedPos = GetSnappedMousePosition(false);
            if (!snappedPos.HasValue) return;
            //生成Prefab
            GameObject eventObj = eventPools[event_trackID].Get(snappedPos.Value, Quaternion.identity, prefabRoot);

            //赋值信息
            EventInfoPrefab eventInfo = eventObj.GetComponent<EventInfoPrefab>();
            if (eventInfo == null) return;

            eventInfo.startTime = tempHoldStartTime;
            eventInfo.endTime = YToGameTime(snappedPos.Value.y) - 2f;
            eventInfo.trackID = event_trackID;
            eventInfo.eventType = snappedPos.Value.x switch
            {
                float x when Mathf.Approximately(x, X1) => TrackEventType.Move_X,
                float x when Mathf.Approximately(x, X2) => TrackEventType.Move_Y,
                float x when Mathf.Approximately(x, X3) => TrackEventType.Rotate,
                float x when Mathf.Approximately(x, X4) => TrackEventType.Scale_X,
                float x when Mathf.Approximately(x, X5) => TrackEventType.Alpha,
                float x when Mathf.Approximately(x, X6) => TrackEventType.Speed,
                _ => TrackEventType.Alpha
            };
            main.tracks[event_trackID].GetTrackFinalValue(tempHoldStartTime + 2f, out float tmp_x, out float tmp_y, out float tmp_rot, out float tmp_scale, out float tmp_a, out float tmp_speed);
            eventInfo.startValue = eventInfo.eventType switch
            {
                TrackEventType.Move_X => tmp_x,
                TrackEventType.Move_Y => tmp_y,
                TrackEventType.Rotate => tmp_rot,
                TrackEventType.Scale_X => tmp_scale,
                TrackEventType.Alpha => tmp_a,
                TrackEventType.Speed => tmp_speed,
                _ => 0
            };
            eventInfo.endValue = eventInfo.startValue;
            eventInfo.easID = 0;

            //时间修正
            if (eventInfo.endTime < eventInfo.startTime)
            {
                (eventInfo.endTime, eventInfo.startTime) = (eventInfo.startTime, eventInfo.endTime);
            }
            //eventInfo.endTime = MathF.Max(eventInfo.startTime + 0.1f, eventInfo.endTime);(不再限制时间长度)
            //修正长度
            SetEventScaleY(eventInfo);

            TrackEvent newEvent = eventInfo.GetEventByInfo();
            eventInfo.trackEvent = newEvent;
            main.tracks[eventInfo.trackID].events.Add(newEvent);
            main.tracks[eventInfo.trackID].SortEvents();//重新排序

            eventLock = false;
        }
    }

    /// <summary>
    /// 获取鼠标吸附后的世界坐标
    /// </summary>
    private Vector2? GetSnappedMousePosition(bool only_4 = true)
    {
        //获取鼠标世界坐标
        Vector3 mouseScreenPos = Input.mousePosition;
        mouseScreenPos.z = Mathf.Abs(Camera.main.transform.position.z);
        Vector2 mouseWorldPos = Camera.main.ScreenToWorldPoint(mouseScreenPos);

        //获取最近交点
        Vector2 snappedPos = GetNearestLineIntersection(mouseWorldPos, only_4);

        //距离超过100不生成
        float distance = Vector2.Distance(mouseWorldPos, snappedPos);
        if (distance > 100f)
            return null;

        ////该位置已经有物体则不生成
        Collider2D hit = Physics2D.OverlapPoint(new Vector2(snappedPos.x, snappedPos.y + 1));
        if (hit != null && (hit.TryGetComponent<TapInfoPrefab>(out _) || hit.TryGetComponent<HoldInfoPrefab>(out _)))
        {
            JudgeTextManager.ShowJudgeText(textRoot, "不可以重复放置！", Color.red, 1.5f);
            return null;
        }

        return snappedPos;
    }

    /// <summary> 
    /// 选中物体
    /// </summary>
    private void SelectItem(GameObject obj)
    {
        if (!(Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)))
        {
            //如果没有按下Control就是单选，要清空旧的
            //也就是说按下Control旧不清空多选，也不改颜色
            //取消旧选中
            if (selectedItem != null && selectedItem != obj)
            {
                ResetItemColor(selectedItem);
            }
            if(multipleChoicetype != SelectionType.None)
            {
                ClearAllMultipleChoice();//如果之前有多选则要先清空
            }
        }
        //不管单选多选都要把当前选中的信息进行展示，并且加入multipleChoice
        //设置新选中
        selectedItem = obj;
        selectedItem.GetComponent<SpriteRenderer>().color = selectedColor;

        //如果是tap的信息
        if (obj.TryGetComponent(out TapInfoPrefab tap))
        {
            if (multipleChoicetype == SelectionType.TrackEvent)
            {
                //如果之前存的是事件，则要清空
                ClearAllMultipleChoice();
            }
            multipleChoiceItems.Add(selectedItem);
            multipleChoiceNotes.Add(tap.note);
            multipleChoicetype = SelectionType.Note;

            if (tap.note.gameObject != null)
                tap.note.gameObject.GetComponent<SpriteRenderer>().color = selectedColor;
            tapInfoControl.SetTapInfoPrefab(tap);
            ShowView(tapInfoView);
        }
        //如果是hold的信息
        else if (obj.TryGetComponent(out HoldInfoPrefab hold))
        {
            if (multipleChoicetype == SelectionType.TrackEvent)
            {
                //如果之前存的是事件，则要清空
                ClearAllMultipleChoice();
            }
            multipleChoiceItems.Add(selectedItem);
            multipleChoiceNotes.Add(hold.note);
            multipleChoicetype = SelectionType.Note;

            if (hold.note.gameObject != null)
                hold.note.gameObject.GetComponent<SpriteRenderer>().color = selectedColor;
            holdInfoControl.SetHoldInfoPrefab(hold);
            ShowView(holdInfoView);
        }
        //如果是事件信息
        else if (obj.TryGetComponent(out EventInfoPrefab e))
        {
            if (multipleChoicetype == SelectionType.Note)
            {
                //如果之前存的是音符，则要清空
                ClearAllMultipleChoice();
            }
            multipleChoiceItems.Add(selectedItem);
            multipleChoiceEvents.Add(e.trackEvent);
            multipleChoicetype = SelectionType.TrackEvent;

            if (main.tracks[e.trackID].gameObject != null)
            {
                SpriteRenderer sprite = main.tracks[e.trackID].gameObject.GetComponent<SpriteRenderer>();
                Color newColor = selectedColor;
                newColor.a = sprite.color.a;
                sprite.color = newColor;
            }
            eventInfoControl.SetEventInfoPrefab(e);
            ShowView(eventInfoView);
        }
    }

    /// <summary> 
    /// 取消选中
    /// </summary>
    public void DeselectCurrentNote()
    {
        if (selectedItem != null)
        {
            ResetItemColor(selectedItem);
            selectedItem = null;
        }
        if (holdLock) 
        {
            JudgeTextManager.ShowJudgeText(textRoot, "已取消放置Hold！", Color.white, 1.5f);
            holdLock = false;
        }
        if (eventLock)
        {
            JudgeTextManager.ShowJudgeText(textRoot, "已取消放置事件！", Color.white, 1.5f);
            eventLock = false;
        }
        ClearAllMultipleChoice();
        ShowView(null);
    }

    /// <summary>
    /// 重置Item颜色以及对应的游戏物体的颜色
    /// </summary>
    public void ResetItemColor(GameObject obj)
    {
        if (obj == null) return;

        //恢复自身原色
        obj.GetComponent<SpriteRenderer>().color = originalColor;

        //恢复对应的游戏物体颜色
        if (obj.TryGetComponent(out TapInfoPrefab tap_))
        {
            if (tap_.note != null && tap_.note.gameObject != null)
                tap_.note.gameObject.GetComponent<SpriteRenderer>().color = Color.blue;
        }
        else if (obj.TryGetComponent(out HoldInfoPrefab hold_))
        {
            if (hold_.note != null && hold_.note.gameObject != null)
                hold_.note.gameObject.GetComponent<SpriteRenderer>().color = Color.blue;
        }
        else if (obj.TryGetComponent(out EventInfoPrefab e_))
        {
            if (main.tracks[e_.trackID].gameObject != null)
            {
                SpriteRenderer sprite = main.tracks[e_.trackID].gameObject.GetComponent<SpriteRenderer>();
                ColorUtility.TryParseHtmlString("#A5A5A5", out Color newColor);
                newColor.a = sprite.color.a;
                sprite.color = newColor;
            }
        }
    }

    /// <summary>
    /// 清空多选
    /// </summary>
    public void ClearAllMultipleChoice()
    {
        foreach (var item in multipleChoiceItems)
        {
            ResetItemColor(item);
        }
        multipleChoiceItems.Clear();
        multipleChoiceNotes.Clear();
        multipleChoiceEvents.Clear();
        multipleChoicetype = SelectionType.None;
    }

    /// <summary>
    /// 检测鼠标点中物体
    /// </summary>
    private void CheckClickItem()
    {
        RaycastHit2D hit = Physics2D.Raycast(Camera.main.ScreenToWorldPoint(Input.mousePosition), Vector2.zero);
        if (hit && (hit.collider.TryGetComponent<TapInfoPrefab>(out _) || hit.collider.TryGetComponent<HoldInfoPrefab>(out _) || hit.collider.TryGetComponent<EventInfoPrefab>(out _)))
        {
            SelectItem(hit.collider.gameObject);
        }
    }

    /// <summary>
    /// 右键删除item
    /// </summary>
    private void TryDeleteSelectedItem()
    {
        if (selectedItem == null)
            return;

        RaycastHit2D hit = Physics2D.Raycast(Camera.main.ScreenToWorldPoint(Input.mousePosition),Vector2.zero);
        if (!hit || hit.collider.gameObject != selectedItem)
            return;

        multipleChoiceItems.Remove(selectedItem);
        ResetItemColor(selectedItem);

        //删除的是tap
        if (selectedItem.TryGetComponent<TapInfoPrefab>(out var tapInfo))
        {

            Note noteToRemove = tapInfo.note;
            multipleChoiceNotes.Remove(noteToRemove);
            main.notePool.Recycle(noteToRemove.gameObject);
            if (noteToRemove != null)
            {
                main.tracks[tapInfo.trackId].notes.Remove(noteToRemove);
            }
            tapInfo.note = null;
            tapNotePool.Recycle(selectedItem);
        }
        //删除的是hold
        else if (selectedItem.TryGetComponent<HoldInfoPrefab>(out var holdInfo))
        {
            Note noteToRemove = holdInfo.note;
            multipleChoiceNotes.Remove(noteToRemove);
            main.notePool.Recycle(noteToRemove.gameObject);
            if (noteToRemove != null)
            {
                main.tracks[holdInfo.trackId].notes.Remove(noteToRemove);
            }
            holdInfo.note = null;
            holdNotePool.Recycle(selectedItem);
        }
        //删除的是事件
        else if (selectedItem.TryGetComponent<EventInfoPrefab>(out var eventInfo))
        {
            TrackEvent eventToRemove = eventInfo.trackEvent;
            multipleChoiceEvents.Remove(eventToRemove);
            if(eventToRemove != null)
            {
                main.tracks[eventInfo.trackID].events.Remove(eventToRemove);
                main.tracks[eventInfo.trackID].SortEvents();
            }
            eventInfo.trackEvent = null;
            eventPools[eventInfo.trackID].Recycle(selectedItem);
        }

        selectedItem = null;
        ShowView(null);
    }

    private void SaveCurrentChart()
    {
        try
        {
            string levelCreator = main.chart.levelCreator;
            int level = main.chart.chartLevel;
            string score = main.chart.score;
            main.chart = new();
            main.chart.bpm = bpm;
            main.chart.offset = GameSetting.ChartOffset;
            main.chart.chartName = main.chartName.text;
            main.chart.levelCreator = levelCreator;
            main.chart.chartLevel = level;
            main.chart.score = score;
            main.chart.datas = new()
            {
                new TrackData(main.tracks[0].GetNoteInfoList(), main.tracks[0].GetTrackEventInfos()),
                new TrackData(main.tracks[1].GetNoteInfoList(), main.tracks[1].GetTrackEventInfos()),
                new TrackData(main.tracks[2].GetNoteInfoList(), main.tracks[2].GetTrackEventInfos()),
                new TrackData(main.tracks[3].GetNoteInfoList(), main.tracks[3].GetTrackEventInfos())
            };
            string json = JsonUtility.ToJson(main.chart);
            File.WriteAllText(GameSetting.ChartPath[GameSetting.Index], json);

            JudgeTextManager.ShowJudgeText(textRoot, "谱面保存成功!", Color.yellow, 1.5f);
            Debug.Log($"<color=yellow>谱面保存成功！</color>");
        }
        catch (Exception e)
        {
            JudgeTextManager.ShowJudgeText(textRoot, "谱面保存失败!", Color.red, 1.5f);
            Debug.LogError($"<color=red>谱面保存失败！错误信息：{e}</color>");
        }
    }

    public void SetHoldScaleY(HoldInfoPrefab holdInfo)
    {
        GameObject holdInfoPrefab = holdInfo.gameObject;
        float beatCount = TimeToBeat(holdInfo.endTime - holdInfo.startTime);
        float totalPixelHeight = beatCount * beatPixelHeight;

        const float prefabOriginalHeight = 50f;

        float scaleY = totalPixelHeight / prefabOriginalHeight;
        scaleY =  Mathf.Max(scaleY, 0.1f);
        holdInfoPrefab.transform.localScale = new(holdInfoPrefab.transform.localScale.x, scaleY);
    }

    public void SetEventScaleY(EventInfoPrefab eventInfo)
    {
        GameObject eventInfoPrefab = eventInfo.gameObject;
        float beatCount = TimeToBeat(eventInfo.endTime - eventInfo.startTime);
        float totalPixelHeight = beatCount * beatPixelHeight;

        const float prefabOriginalHeight = 50f;

        float scaleY = totalPixelHeight / prefabOriginalHeight;
        scaleY = Mathf.Max(scaleY, 0.1f);
        eventInfoPrefab.transform.localScale = new(eventInfoPrefab.transform.localScale.x, scaleY);
    }

    public void ShowView(GameObject targetView)
    {
        //全部隐藏
        tapInfoView.SetActive(false);
        holdInfoView.SetActive(false);
        eventInfoView.SetActive(false);
        //normolInfoView.SetActive(false);

        //只显示目标
        if (targetView != null)
            targetView.SetActive(true);
    }
    private void OnTimeSliderChanged(float value)
    {
        if (!main.isEditor || holdLock || eventLock) return;

        // 计算目标时间
        float targetTime = value * audioLength + GameSetting.ChartOffset;
        main.JumpToTime(targetTime);
    }

    public float BeatToTime(float beat)
    {
        return beat * (60f / bpm);
    }

    public float TimeToBeat(float time)
    {
        return time * (bpm / 60f);
    }

    public void OpenNormolView()
    {
        normolInfoView.SetActive(true);
    }

    public void CloseNormolView()
    {
        normolInfoView.SetActive(false);
    }

    private void SwitchEventMode(int trackID)
    {
        if (holdLock)
        {
            JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置Hold！", Color.red, 1.5f);
            return;
        }
        if (eventLock)
        {
            JudgeTextManager.ShowJudgeText(textRoot, "当前正在放置事件！", Color.red, 1.5f);
            return;
        }
        Debug.Log(trackID + 1);
        HideAll();
        tips.SetActive(tipsActive);
        noteMode = false;
        event_trackID = trackID;
        modeText.text = $"{trackID + 1}-Track\nMode";
        ShowView(null);
    }

    /// <summary>
    /// 获取当前剪切板里最早的开始时间（没有选中任何东西时返回 null）
    /// </summary>
    public float? GetStartTimeInClipboard()
    {
        if (clipboardNotes.Count == 0 && clipboardEvents.Count == 0)
            return null;

        //初始化为极大值
        float minTime = float.MaxValue;

        foreach (var note in clipboardNotes)
        {
            if (note.StartTime < minTime)
                minTime = note.StartTime;
        }
        foreach (var evt in clipboardEvents)
        {
            if (evt.StartTime < minTime)
                minTime = evt.StartTime;
        }
        return minTime;
    }

    /// <summary>
    /// 批量删除当前多选里的所有物品
    /// </summary>
    public void DeleteAllInMultiSelection()
    {
        if (multipleChoiceItems.Count == 0) return;

        foreach(var item in multipleChoiceItems)
        {
            ResetItemColor(item);

            //删除的是tap
            if (item.TryGetComponent<TapInfoPrefab>(out var tapInfo))
            {
                Note noteToRemove = tapInfo.note;
                main.notePool.Recycle(noteToRemove.gameObject);
                if (noteToRemove != null)
                {
                    main.tracks[tapInfo.trackId].notes.Remove(noteToRemove);
                }
                tapInfo.note = null;
                tapNotePool.Recycle(item);
            }
            //删除的是hold
            else if (item.TryGetComponent<HoldInfoPrefab>(out var holdInfo))
            {
                Note noteToRemove = holdInfo.note;
                main.notePool.Recycle(noteToRemove.gameObject);
                if (noteToRemove != null)
                {
                    main.tracks[holdInfo.trackId].notes.Remove(noteToRemove);
                }
                holdInfo.note = null;
                holdNotePool.Recycle(item);
            }
            //删除的是事件
            else if (item.TryGetComponent<EventInfoPrefab>(out var eventInfo))
            {
                TrackEvent eventToRemove = eventInfo.trackEvent;
                if (eventToRemove != null)
                {
                    main.tracks[eventInfo.trackID].events.Remove(eventToRemove);
                    main.tracks[eventInfo.trackID].SortEvents();
                }
                eventInfo.trackEvent = null;
                eventPools[eventInfo.trackID].Recycle(item);
            }
        }
        
        selectedItem = null;
        ClearAllMultipleChoice();
        ShowView(null);
    }

    /// <summary>
    /// 复制当前多选到剪贴板
    /// </summary>
    public void CopyMultiSelection()
    {
        if (multipleChoiceItems.Count == 0)
        {
            JudgeTextManager.ShowJudgeText(textRoot, "未选中任何内容!", Color.red, 1.5f);
            return;
        }

        //清空旧剪贴板
        clipboardNotes.Clear();
        clipboardEvents.Clear();

        //复制Note
        foreach (var note in multipleChoiceNotes)
        {
            //深拷贝（避免引用同一个对象）
            clipboardNotes.Add(new(
                note.RealStartTime,
                note.RealEndTime,
                note.track,
                note.type
            ));
        }

        //复制TrackEvent
        foreach (var evt in multipleChoiceEvents)
        {
            //深拷贝（避免引用同一个对象）
            clipboardEvents.Add(new(
                evt.RealStartTime,
                evt.RealEndTime,
                evt.type,
                evt.startValue,
                evt.endValue,
                evt.easID
            ));
        }

        JudgeTextManager.ShowJudgeText(textRoot, "已复制选中内容", Color.green, 1.5f);
    }

    public void PasteFromClipboard()
    {
        if (clipboardNotes.Count == 0 && clipboardEvents.Count == 0)
        {
            JudgeTextManager.ShowJudgeText(textRoot, "剪贴板是空的!", Color.red, 1.5f);
            return;
        }

        //获取吸附位置
        var snappedPos = GetSnappedMousePosition(noteMode);
        if (!snappedPos.HasValue) return;
        float pasteTime = YToGameTime(snappedPos.Value.y) - 2f;

        //获取复制内容里最早的时间
        float? originalMin = GetStartTimeInClipboard();
        if (!originalMin.HasValue) return;

        //偏移量=剪贴的时间-最早时间
        float offset = pasteTime - originalMin.Value;

        foreach (var note in clipboardNotes)
        {
            float newStart = note.StartTime + offset;
            float newEnd = note.EndTime + offset;
            int track = note.track;

            if (note.type == NoteType.Tap)
            {
                GameObject obj = tapNotePool.Get(Vector3.zero, Quaternion.identity, prefabRoot);

                //信息赋值
                TapInfoPrefab info = obj.GetComponent<TapInfoPrefab>();
                info.hitTime = newStart;
                info.trackId = track;

                Note newNote = info.GetNoteByInfo();
                info.note = newNote;
                main.tracks[track].notes.Add(newNote);
            }
            else
            {
                GameObject obj = holdNotePool.Get(Vector3.zero, Quaternion.identity, prefabRoot);

                //信息赋值
                HoldInfoPrefab info = obj.GetComponent<HoldInfoPrefab>();
                info.startTime = newStart;
                info.endTime = newEnd;
                info.trackId = track;
                SetHoldScaleY(info);//修正长度

                Note newNote = info.GetNoteByInfo();
                info.note = newNote;
                main.tracks[track].notes.Add(newNote);
            }
        }

        foreach (var evt in clipboardEvents)
        {
            int track = event_trackID;
            float newStart = evt.StartTime + offset;
            float newEnd = evt.EndTime + offset;

            GameObject obj = eventPools[track].Get(Vector3.zero, Quaternion.identity, prefabRoot);

            //信息赋值
            EventInfoPrefab info = obj.GetComponent<EventInfoPrefab>();
            info.startTime = newStart;
            info.endTime = newEnd;
            info.trackID = track;
            info.eventType = evt.type;
            info.startValue = evt.startValue;
            info.endValue = evt.endValue;
            info.easID = evt.easID;
            SetEventScaleY(info);

            TrackEvent newEvent = info.GetEventByInfo();
            info.trackEvent = newEvent;
            main.tracks[track].events.Add(newEvent);
            main.tracks[track].SortEvents();
        }

        JudgeTextManager.ShowJudgeText(textRoot, "已粘贴到鼠标位置", Color.green, 1.5f);
    }

    /// <summary>
    /// 镜像粘贴（Note轨道会镜像|事件会取反值）
    /// </summary>
    public void MirrorPasteFromClipboard()
    {
        if (clipboardNotes.Count == 0 && clipboardEvents.Count == 0)
        {
            JudgeTextManager.ShowJudgeText(textRoot, "剪贴板是空的!", Color.red, 1.5f);
            return;
        }

        //获取吸附位置
        var snappedPos = GetSnappedMousePosition(noteMode);
        if (!snappedPos.HasValue) return;
        float pasteTime = YToGameTime(snappedPos.Value.y) - 2f;

        //获取复制内容里最早的时间
        float? originalMin = GetStartTimeInClipboard();
        if (!originalMin.HasValue) return;

        //偏移量=剪贴的时间-最早时间
        float offset = pasteTime - originalMin.Value;

        foreach (var note in clipboardNotes)
        {
            float newStart = note.StartTime + offset;
            float newEnd = note.EndTime + offset;
            int track = note.track switch
            {
                0 => 3,
                1 => 2,
                2 => 1,
                3 => 0,
                _ => 0,
            };

            if (note.type == NoteType.Tap)
            {
                GameObject obj = tapNotePool.Get(Vector3.zero, Quaternion.identity, prefabRoot);

                //信息赋值
                TapInfoPrefab info = obj.GetComponent<TapInfoPrefab>();
                info.hitTime = newStart;
                info.trackId = track;

                Note newNote = info.GetNoteByInfo();
                info.note = newNote;
                main.tracks[track].notes.Add(newNote);
            }
            else
            {
                GameObject obj = holdNotePool.Get(Vector3.zero, Quaternion.identity, prefabRoot);

                //信息赋值
                HoldInfoPrefab info = obj.GetComponent<HoldInfoPrefab>();
                info.startTime = newStart;
                info.endTime = newEnd;
                info.trackId = track;
                SetHoldScaleY(info);//修正长度

                Note newNote = info.GetNoteByInfo();
                info.note = newNote;
                main.tracks[track].notes.Add(newNote);
            }
        }

        foreach (var evt in clipboardEvents)
        {
            int track = event_trackID;
            float newStart = evt.StartTime + offset;
            float newEnd = evt.EndTime + offset;

            GameObject obj = eventPools[track].Get(Vector3.zero, Quaternion.identity, prefabRoot);

            //信息赋值
            EventInfoPrefab info = obj.GetComponent<EventInfoPrefab>();
            info.startTime = newStart;
            info.endTime = newEnd;
            info.trackID = track;
            info.eventType = evt.type;
            if(info.eventType == TrackEventType.Scale_X || info.eventType == TrackEventType.Alpha || info.eventType == TrackEventType.Speed)
            {
                info.startValue = evt.startValue;
                info.endValue = evt.endValue;
            }
            else
            {
                //XY的位移以及旋转会取反
                info.startValue = -evt.startValue;
                info.endValue = -evt.endValue;
            }
            info.easID = evt.easID;
            SetEventScaleY(info);

            TrackEvent newEvent = info.GetEventByInfo();
            info.trackEvent = newEvent;
            main.tracks[track].events.Add(newEvent);
            main.tracks[track].SortEvents();
        }

        JudgeTextManager.ShowJudgeText(textRoot, "已粘贴到鼠标位置", Color.green, 1.5f);
    }
}