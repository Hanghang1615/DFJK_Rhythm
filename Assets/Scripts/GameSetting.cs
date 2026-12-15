using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class GameSetting
{
    static GameSetting()
    {
        LoadAllSettings();
    }

    private static void LoadAllSettings()
    {
        isAutoPlay = PlayerPrefs.GetInt(nameof(isAutoPlay), 0) == 1;
        offset = PlayerPrefs.GetFloat(nameof(offset), 0f);
        speedMult = PlayerPrefs.GetFloat(nameof(speedMult), 2f);
        BgmVolume = PlayerPrefs.GetFloat(nameof(BgmVolume), 1f);
        TapVolume = PlayerPrefs.GetFloat(nameof(TapVolume), 1f);
        _index = PlayerPrefs.GetInt(nameof(Index), 0);
    }

    public static bool isPlaying = false; //游戏是否正在运行
    public static bool isPlayerMode = false;//true：游玩模式|false：制谱器模式
    public static float ChartOffset = 0;//谱面延迟
    public static float Offset => offset + ChartOffset;//对外的延迟接口


    private static bool _isAutoPlay;//是否自动游玩
    public static bool isAutoPlay
    {
        get => _isAutoPlay;
        set
        {
            _isAutoPlay = value;
            PlayerPrefs.SetInt(nameof(isAutoPlay), value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    private static float _offset;//延迟
    public static float offset
    {
        get => _offset;
        set
        {
            _offset = value;
            PlayerPrefs.SetFloat(nameof(offset), value);
            PlayerPrefs.Save();
        }
    }

    private static float _speedMult = 2f;
    public static float speedMult//速度倍率
    {
        get => _speedMult;
        set 
        {
            _speedMult = Mathf.Clamp(value, 0.5f, 3.5f);
            PlayerPrefs.SetFloat(nameof(speedMult), _speedMult);
            PlayerPrefs.Save();
        }

    }

    
    private static float _bgmVolume = 1f;//音乐音量
    public static float BgmVolume
    {
        get => _bgmVolume;
        set
        {
            _bgmVolume = Mathf.Clamp((float)Math.Round(value, 1), 0f, 1f);
            PlayerPrefs.SetFloat(nameof(BgmVolume), _bgmVolume);
            PlayerPrefs.Save();
        }
    }

    
    private static float _tapVolume = 1f;//打击音效音量
    public static float TapVolume
    {
        get => _tapVolume;
        set
        {
            _tapVolume = Mathf.Clamp((float)Math.Round(value, 1), 0f, 1f);
            PlayerPrefs.SetFloat(nameof(TapVolume), _tapVolume);
            PlayerPrefs.Save();
        }
    }

    private static int _index = 0;

    public static int Index => Mathf.Clamp(_index, 0, ChartPath.Count - 1);

    //动态加载的谱面路径、音乐路径
    public static List<string> ChartPath = new() //谱面路径
    {
        Path.Combine(Application.streamingAssetsPath, "Charts", "Flyburg and Endroll", "Flyburg and Endroll.json"),
    };

    public static List<string> MusicPath = new() //音乐路径
    {
        Path.Combine(Application.streamingAssetsPath, "Charts", "Flyburg and Endroll", "Flyburg and Endroll.mp3"),
    };

    //根目录：StreamingAssets/Charts
    private static string ChartsRootPath => Path.Combine(Application.streamingAssetsPath, "Charts");




    /// <summary>
    /// 扫描Charts文件夹下所有谱面
    /// </summary>
    public static void RefreshChartList()
    {
        //清空旧数据
        ChartPath.Clear();
        MusicPath.Clear();

        try
        {
            //如果Charts文件夹不存在，直接返回
            if (!Directory.Exists(ChartsRootPath))
            {
                Directory.CreateDirectory(ChartsRootPath);
                Debug.LogWarning("Charts 文件夹不存在，已自动创建：" + ChartsRootPath);
                return;
            }

            //获取Charts下的所有子文件夹
            string[] chartFolders = Directory.GetDirectories(ChartsRootPath);

            foreach (string folderPath in chartFolders)
            {
                //获取当前文件夹里的json和mp3文件
                string jsonPath = FindFileInFolder(folderPath, "*.json");
                string mp3Path = FindFileInFolder(folderPath, "*.mp3");

                //必须同时有json和mp3才加入列表
                if (!string.IsNullOrEmpty(jsonPath) && !string.IsNullOrEmpty(mp3Path))
                {
                    ChartPath.Add(jsonPath);
                    MusicPath.Add(mp3Path);
                    //Debug.Log($"加载谱面：{Path.GetFileName(folderPath)}");
                }
                else
                {
                    Debug.LogWarning($"谱面文件夹不完整：{folderPath}\n缺少json mp3文件");
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("扫描谱面失败：" + e.Message);
        }
    }

    /// <summary>
    /// 在指定文件夹里查找指定后缀的文件（返回第一个匹配项）
    /// </summary>
    private static string FindFileInFolder(string folderPath, string searchPattern)
    {
        string[] files = Directory.GetFiles(folderPath, searchPattern);
        return files.Length > 0 ? files[0] : null;
    }


    public static void SetIndex(int value)
    {
        _index = value;
        PlayerPrefs.SetInt(nameof(Index), _index);
        PlayerPrefs.Save();
    }


    /// <summary>
    /// 上一首
    /// </summary>
    public static void Previous()
    {
        _index--;
        _index = Index;
        PlayerPrefs.SetInt(nameof(Index), _index);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// 下一首
    /// </summary>

    public static void Next()
    {
        _index++;
        _index = Index;
        PlayerPrefs.SetInt(nameof(Index), _index);
        PlayerPrefs.Save();
    }
}
