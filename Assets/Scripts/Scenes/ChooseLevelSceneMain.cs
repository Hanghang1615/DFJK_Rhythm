using SFB;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ChooseLevelSceneMain : MonoBehaviour
{
    public TMP_Text chartName;
    public TMP_Text chartLevel;
    public TMP_Text chartScore;
    public TMP_Text nextButtonText;
    public TMP_Text previousButtonText;

    public Button previousButton;
    public Button nextButton;

    public GameObject newLevelView;
    public GameObject newLevelButton;
    public GameObject chartScoreGameObject;

    public TMP_InputField chartNameInput;
    public TMP_InputField chartLevelInput;
    public TMP_InputField bpmInput;
    public TMP_InputField LevelCreatorInput;

    private AudioSource audioSource;
    private string currentPlayingAudioPath = "";

    private void Start()
    {
        GameSetting.RefreshChartList();
        if (GameSetting.isPlayerMode)
        {
            newLevelButton.SetActive(false);
        }
        else
        {
            chartScoreGameObject.SetActive(false);
        }

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.loop = true;
        audioSource.volume = GameSetting.BgmVolume;

        UpdateData();
    }

    private void UpdateData()
    {
        string json = File.ReadAllText(GameSetting.ChartPath[GameSetting.Index]);
        Chart chart = JsonUtility.FromJson<Chart>(json);
        chartName.text = chart.chartName;
        chartLevel.text = chart.LevelText;
        chartScore.text = chart.score;
        if (GameSetting.Index == 0)//第一首
        {
            previousButton.interactable = false;
            previousButtonText.color = Color.black;
        }
        else
        {
            previousButton.interactable = true;
            previousButtonText.color = Color.white;
        }
        if (GameSetting.Index == GameSetting.ChartPath.Count - 1)//最后一首
        {
            nextButton.interactable = false;
            nextButtonText.color = Color.black;
        }
        else
        {
            nextButton.interactable = true;
            nextButtonText.color = Color.white;
        }

        PlayCurrentChartAudio();
    }

    public void PreviousButtonOnClick()
    {
        GameSetting.Previous();
        UpdateData();
    }

    public void NextButtonOnClick()
    {
        GameSetting.Next();
        UpdateData();
    }

    public void StartGameButtonOnClick()
    {
        if(GameSetting.isPlayerMode)
        {
            SceneManager.LoadScene("GamePlayScene");
        }
        else
        {
            SceneManager.LoadScene("ChartEditorScene");
        }
    }

    public void BackButtonOnClick()
    {
        SceneManager.LoadScene("StartScene");
    }

    public void OpenCreatView()
    {
        newLevelView.SetActive(true);
        chartNameInput.text = "";
        chartLevelInput.text = "0";
        bpmInput.text = "60";
        LevelCreatorInput.text = "Null";

    }

    public void CloseCreatView()
    {
        newLevelView.SetActive(false);
    }

    public void OnSelectMP3()
    {
        if (bpmInput.text == "0" || bpmInput.text == "") 
        {
            return;
        }
        if (chartLevelInput.text == "") 
        {
            chartLevelInput.text = "Null";
        }
        if (LevelCreatorInput.text == "")
        {
            LevelCreatorInput.text = "Null";
        }
        if (chartLevelInput.text == "")
        {
            chartLevelInput.text = "1";
        }

        //只允许选择mp3文件
        var extensions = new[] 
        {
            new ExtensionFilter("MP3 Audio", "mp3")
        };

        // 打开系统文件选择框
        string[] paths = StandaloneFileBrowser.OpenFilePanel
            (
            "选择 MP3 文件", //对话框标题
            "",              //默认打开路径（空=用户文档）
            extensions,      //文件类型过滤
            false            //是否允许多选
        );

        //用户没选文件就直接返回
        if (paths == null || paths.Length == 0) return;

        string sourcePath = paths[0];
        string fileName = Path.GetFileNameWithoutExtension(sourcePath);

        //目标路径:StreamingAssets/Charts/[文件名]/[文件名].mp3
        string targetDir = Path.Combine(UnityEngine.Application.streamingAssetsPath, "Charts", fileName);
        string targetPath = Path.Combine(targetDir, $"{fileName}.mp3");

        try
        {
            //自动创建目录
            if (!Directory.Exists(targetDir))
                Directory.CreateDirectory(targetDir);

            //复制文件
            File.Copy(sourcePath, targetPath, true);//（true=覆盖已存在的文件）
            Debug.Log("MP3 保存成功：" + targetPath);
        }
        catch (System.Exception e)
        {
            Debug.LogError("保存失败：" + e.Message);
        }

        try
        {
            //创建空Chart
            Chart newChart = new Chart();
            newChart.chartName = chartNameInput.text;
            if (int.TryParse(bpmInput.text, out int bpm))
            {
                newChart.bpm = bpm;
            }
            else
            {
                newChart.bpm = 60;
            }
            if (int.TryParse(chartLevelInput.text, out int level))
            {
                newChart.chartLevel = level;
            }
            else
            {
                newChart.chartLevel = 1;
            }
            newChart.levelCreator = LevelCreatorInput.text;
            newChart.offset = 0;
            newChart.score = "0000000";
            newChart.datas = new List<TrackData>();

            //初始化4个轨道
            for (int i = 0; i < 4; i++)
            {
                newChart.datas.Add(new TrackData(new List<NoteInfo>(), new List<TrackEventInfo>()));
            }

            //保存JSON
            string jsonPath = Path.Combine(UnityEngine.Application.streamingAssetsPath, "Charts", fileName, $"{fileName}.json");
            string json = JsonUtility.ToJson(newChart, true);
            File.WriteAllText(jsonPath, json);

            //刷新谱面
            GameSetting.RefreshChartList();

            //切换到新谱面
            GameSetting.SetIndex(GameSetting.ChartPath.Count - 1);

            //Debug.Log($"<color=green>新谱面创建成功：{jsonPath}</color>");
            UpdateData();
            CloseCreatView();
        }
        catch (System.Exception e)
        {
            Debug.LogError("创建失败：" + e.Message);
        }
    }

    /// <summary>
    /// 播放当前选中谱面的MP3
    /// </summary>
    public void PlayCurrentChartAudio()
    {
        if (audioSource == null) return;

        // 先停止正在播放的音乐
        audioSource.Stop();
        StartCoroutine(LoadAndPlayCurrentAudio());
    }

    /// <summary>
    /// 异步加载并播放音乐
    /// </summary>
    private IEnumerator LoadAndPlayCurrentAudio()
    {
        string chartFolder = Path.GetDirectoryName(GameSetting.ChartPath[GameSetting.Index]);
        string chartFileName = Path.GetFileNameWithoutExtension(GameSetting.ChartPath[GameSetting.Index]);
        string audioPath = Path.Combine(chartFolder, $"{chartFileName}.mp3");

        if (audioPath == currentPlayingAudioPath && audioSource.isPlaying)
            yield break;

        currentPlayingAudioPath = audioPath;

        using (UnityEngine.Networking.UnityWebRequest www = UnityEngine.Networking.UnityWebRequestMultimedia.GetAudioClip("file://" + audioPath, UnityEngine.AudioType.MPEG))
        {
            yield return www.SendWebRequest();

            if (www.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                AudioClip clip = UnityEngine.Networking.DownloadHandlerAudioClip.GetContent(www);
                audioSource.clip = clip;
                audioSource.Play();
            }
        }
    }

    /// <summary>
    /// 停止播放
    /// </summary>
    public void StopCurrentAudio()
    {
        if (audioSource != null)
            audioSource.Stop();
        currentPlayingAudioPath = "";
    }

}
