using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameObjectPool
{
    //对象池中存的什么预制体
    private readonly GameObject prefab;
    //所有空闲对象的根节点
    private readonly Transform poolRoot;
    //空闲对象栈（频繁添加删除元素用栈比列表性能更高）
    private readonly Stack<GameObject> idleStack = new();
    //所有已创建的对象
    private readonly List<GameObject> allObjectList = new();

    /// <summary>
    /// 创建GameObject对象池
    /// </summary>
    /// <param name="prefab">要批量生产的GameObject预制体</param>
    /// <param name="poolRoot">池对象父节点</param>
    public GameObjectPool(GameObject prefab, Transform poolRoot = null)
    {
        this.prefab = prefab;
        this.poolRoot = poolRoot;
    }

    /// <summary>
    /// 从对象池中获取GameObject
    /// <param name="parent">根节点</paramref>
    /// </summary>
    public GameObject Get(Vector3 position, Quaternion rotation, Transform parent)
    {
        parent ??= poolRoot;

        GameObject obj;
        //优先从栈中获取
        if (idleStack.Count > 0)
        {
            obj = idleStack.Pop();
            obj.transform.SetParent(parent);
            obj.transform.SetPositionAndRotation(position, rotation);
            if (obj.TryGetComponent<SpriteRenderer>(out var sr))
                sr.enabled = true;
            if (obj.TryGetComponent<BoxCollider2D>(out var col))
                col.enabled = true;
            obj.SetActive(true);
        }
        else
        {
            //栈空则新建
            obj = Object.Instantiate(prefab, position, rotation, parent);
            allObjectList.Add(obj);
        }
        return obj;
    }

    /// <summary>
    /// 回收GameObject到对象池
    /// </summary>
    public void Recycle(GameObject obj)
    {
        if (obj == null || !allObjectList.Contains(obj))
            return;

        obj.SetActive(false);
        obj.transform.localScale = new(1, 1);
        obj.transform.SetParent(poolRoot);
        if (obj.TryGetComponent<BoxCollider2D>(out var col))
        {
            if (obj.TryGetComponent<SpriteRenderer>(out var sr))
            {
                sr.enabled = false;
                sr.color = Color.white;
                obj.transform.localScale = new(0.55f, 0.5f);
            }
            col.enabled = false;
        }

        idleStack.Push(obj);
    }

    /// <summary>
    /// 清空对象池
    /// </summary>
    public void AllClear()
    {
        foreach (GameObject obj in allObjectList)
        {
            Object.Destroy(obj);
        }
        idleStack.Clear();
        allObjectList.Clear();
    }

    /// <summary>
    /// 预创建指定数量的对象
    /// </summary>
    public void PreCreat(int count)
    {
        for (int i = 0; i < count; i++)
        {
            GameObject obj = Object.Instantiate(prefab, poolRoot);
            obj.SetActive(false);
            idleStack.Push(obj);
            allObjectList.Add(obj);
        }
    }

    // 给外部遍历所有已创建对象用
    public List<GameObject> AllCreatedObjects()
    {
        return allObjectList;
    }

    /// <summary>
    /// 回收所有正在使用的对象
    /// </summary>
    public void RecycleAll()
    {
        var tempList = new List<GameObject>(allObjectList);

        foreach (var obj in tempList)
        {
            if (obj != null && obj.activeSelf)
            {
                Recycle(obj);
            }
        }
    }
}
