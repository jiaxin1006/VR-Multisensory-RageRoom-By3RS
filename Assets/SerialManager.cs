
using System;
using UnityEngine;
using System.IO.Ports;

public class SerialManager : MonoBehaviour
{
    [Header("Port Settings")]

    public string Port = "COM3";
    public int BaudRate = 9600;

    public SerialPort serialPort;

    // ==============================
    // 初始化
    // ==============================

    void Awake()
    {
        serialInitialize();
    }

    private void serialInitialize()
    {
        try
        {
            serialPort = new SerialPort(
                Port,
                BaudRate
            );

            serialPort.ReadTimeout = 20;
            serialPort.WriteTimeout = 100;

            serialPort.Open();

            Debug.Log(
                "[SerialManager][" + gameObject.name + "] "
                + "Arduino 連線成功：" + Port
            );
        }
        catch (Exception e)
        {
            Debug.LogError(
                "[SerialManager][" + Port + "] "
                + "連線失敗：" + e.Message
            );
        }
    }

    // ==============================
    // 關閉序列埠
    // ==============================

    private void OnDestroy()
    {
        if (serialPort != null)
        {
            try
            {
                if (serialPort.IsOpen)
                {
                    serialPort.Close();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning(
                    "[" + Port + "] 關閉失敗：" + e.Message
                );
            }
            finally
            {
                serialPort.Dispose();
                serialPort = null;
            }

            Debug.Log(
                "[SerialManager][" + Port + "] 序列埠已關閉"
            );
        }
    }
}
