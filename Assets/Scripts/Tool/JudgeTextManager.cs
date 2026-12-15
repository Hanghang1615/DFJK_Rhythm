using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class JudgeTextManager : MonoBehaviour
{
    //静态对象池
    public static GameObjectPool textPool;
    //判定文字预制体
    [SerializeField] public GameObject judgeTextPrefab;
    [Header("对象池根节点")]
    public Transform poolRoot;
    public static Transform PoolRoot;
    //单例实例
    public static JudgeTextManager Instance;

    private void Awake()
    {
        //单例初始化
        if (Instance == null)
        {
            Instance = this;
            //初始化对象池
            if (judgeTextPrefab == null) return;
            //创建对象池
            PoolRoot = poolRoot;
            textPool = new GameObjectPool(judgeTextPrefab, PoolRoot);
            textPool.PreCreat(5);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 生成判定文字
    /// </summary>
    /// <param name="parent">noteGameObj的Transform</param>
    public static void ShowJudgeText(Transform parent, JudgeTextType judge)
    {
        if (Instance == null || textPool == null) return;

        //从对象池获取文字对象
        GameObject textObj = textPool.Get(parent.position, parent.rotation, PoolRoot);
        TextMesh tmpText = textObj.GetComponent<TextMesh>();
        tmpText.text = judge switch
        {
            JudgeTextType.Perfect => "Perfect!",
            JudgeTextType.Good => "Good",
            JudgeTextType.Bad => "Bad",
            JudgeTextType.Miss => "Miss",
            _ => "",
        };
        tmpText.color = judge switch
        {
            JudgeTextType.Perfect => new Color(253f / 255f, 254f / 255f, 167f / 255f),
            JudgeTextType.Good => new Color(173f / 255f, 216f / 255f, 230f / 255f),
            JudgeTextType.Bad => new Color(178f / 255f, 34f / 255f, 34f / 255f),
            JudgeTextType.Miss => new Color(178f / 255f, 34f / 255f, 34f / 255f),
            _ => new Color(178f / 255f, 34f / 255f, 34f / 255f),
        };
        Instance.StartCoroutine(Instance.FadeOutAndRecycle(textObj, tmpText));
    }

    /// <summary>
    /// 生成任意文字
    /// </summary>
    /// <param name="parent">显示在哪里</param>
    /// <param name="textContent">显示的文本内容</param>
    /// <param name="textColor">文本颜色</param>
    /// <param name="fadeDuration">渐变总时长</param>
    public static void ShowJudgeText(Transform parent, string textContent, Color textColor, float fadeDuration = 0.5f)
    {
        if (Instance == null || textPool == null) return;

        GameObject textObj = textPool.Get(parent.position, parent.rotation, PoolRoot);
        TextMesh tmpText = textObj.GetComponent<TextMesh>();

        tmpText.text = textContent;
        tmpText.color = textColor;

        Instance.StartCoroutine(Instance.FadeOutAndRecycle(textObj, tmpText, fadeDuration));
    }

    /// <summary>
    /// 协程：文字渐变透明并回收
    /// </summary>
    /// <param name="fadeDuration">渐变总时长</param>
    private IEnumerator FadeOutAndRecycle(GameObject textObj, TextMesh tmpText, float fadeDuration = 0.5f)
    {
        float elapsedTime = 0f;
        Color originalColor = tmpText.color;

        //0.5秒内从原透明度降到0
        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            //修改透明度
            float alpha = Mathf.Lerp(originalColor.a, 0, elapsedTime / fadeDuration);
            tmpText.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);

            yield return null; // 等待下一帧
        }
        //最终透明度为0
        tmpText.color = new Color(originalColor.r, originalColor.g, originalColor.b, 0);
        textPool.Recycle(textObj);//回收
    }
}

public enum JudgeTextType
{
    Perfect,
    Good,
    Miss,
    Bad
}