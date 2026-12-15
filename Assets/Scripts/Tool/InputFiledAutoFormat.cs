using System;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

[RequireComponent(typeof(TMP_InputField))]
public class InputFiledAutoFormat : MonoBehaviour
{
    public bool isFloat = true;
    public int int_min = 0;
    public int int_max = 30;
    public TMP_InputField inputField;

    void Awake()
    {
        inputField.onDeselect.AddListener(OnDeselect);

        // 初始值
        if (string.IsNullOrEmpty(inputField.text))
            inputField.text = "0";
    }

    void OnDeselect(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            inputField.text = "0";
            return;
        }
        if(isFloat)
        {
            // 自动格式化为 3 位小数
            if (float.TryParse(value, out float num))
            {
                inputField.text = num.ToString("0.000");
            }
        }
        else
        {
            if (int.TryParse(value, out int num))
            {
                num = Math.Clamp(num, int_min, int_max);
                inputField.text = $"{num}";
            }
        }
    }
}