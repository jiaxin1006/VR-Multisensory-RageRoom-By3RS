
using System;
using System.IO.Ports;
using System.Text;
using UnityEngine;

public class SerialReceiver : MonoBehaviour
{
    private SerialManager serialmanager;

    // ==============================
    // 1. 接收設定
    // ==============================

    private const int MAX_BYTES_PER_FRAME = 128;
    private const int MAX_MESSAGE_LENGTH = 256;
    private const int READ_TIMEOUT = 5;

    private const float ERROR_LOG_INTERVAL = 2f;

    private float nextErrorLogTime = 0f;
    private float nextReadTime = 0f;

    private bool discardLine = false;

    private SerialPort configuredPort;

    private readonly byte[] readBuffer =
        new byte[MAX_BYTES_PER_FRAME];

    private readonly StringBuilder buffer =
        new StringBuilder(MAX_MESSAGE_LENGTH);

    // ==============================
    // 2. 初始化
    // ==============================

    void Awake()
    {
        serialmanager =
            GetComponent<SerialManager>();
    }

    void OnDisable()
    {
        buffer.Clear();

        discardLine = false;
        configuredPort = null;

        nextErrorLogTime = 0f;
        nextReadTime = 0f;
    }

    // ==============================
    // 3. 持續接收 Arduino 訊號
    // ==============================

    void Update()
    {
        if (serialmanager == null)
        {
            return;
        }

        SerialPort port =
            serialmanager.serialPort;

        if (port == null || !port.IsOpen)
        {
            configuredPort = null;
            buffer.Clear();
            discardLine = false;

            return;
        }

        if (Time.realtimeSinceStartup < nextReadTime)
        {
            return;
        }

        try
        {
            // 每次建立新連線時設定一次
            if (configuredPort != port)
            {
                port.ReadTimeout = READ_TIMEOUT;

                configuredPort = port;

                buffer.Clear();
                discardLine = false;
            }

            int availableBytes =
                port.BytesToRead;

            // 沒有資料就直接結束本幀
            if (availableBytes <= 0)
            {
                return;
            }

            // 限制每一幀的接收資料量
            int bytesToRead = Math.Min(
                availableBytes,
                MAX_BYTES_PER_FRAME
            );

            // 批次讀取資料
            int bytesRead = port.Read(
                readBuffer,
                0,
                bytesToRead
            );

            // 處理本次收到的資料
            for (int i = 0; i < bytesRead; i++)
            {
                ProcessCharacter(
                    (char)readBuffer[i]
                );
            }
        }

        // 接收逾時，不阻塞後續遊戲流程
        catch (TimeoutException)
        {
            nextReadTime =
                Time.realtimeSinceStartup + 0.05f;
        }

        // 其他序列埠錯誤
        catch (Exception e)
        {
            nextReadTime =
                Time.realtimeSinceStartup + 0.5f;

            if (Time.realtimeSinceStartup >=
                nextErrorLogTime)
            {
                Debug.LogWarning(
                    "[" + serialmanager.Port + "] " +
                    "接收失敗：" + e.Message
                );

                nextErrorLogTime =
                    Time.realtimeSinceStartup +
                    ERROR_LOG_INTERVAL;
            }
        }
    }

    // ==============================
    // 4. 處理接收到的字元
    // ==============================

    private void ProcessCharacter(char c)
    {
        // 忽略 Windows 的 CR
        if (c == '\r')
        {
            return;
        }

        // 收到換行符號
        if (c == '\n')
        {
            if (!discardLine)
            {
                string message =
                    buffer.ToString().Trim();

                if (message.Length > 0)
                {
                    HandleMessage(message);
                }
            }

            buffer.Clear();
            discardLine = false;

            return;
        }

        // 丟棄過長的異常訊息
        if (discardLine)
        {
            return;
        }

        if (buffer.Length >= MAX_MESSAGE_LENGTH)
        {
            buffer.Clear();
            discardLine = true;

            return;
        }

        buffer.Append(c);
    }

    // ==============================
    // 5. 處理 Arduino 回傳訊息
    // ==============================

    private void HandleMessage(string message)
    {
        Debug.Log(
            "[" + serialmanager.Port +
            " -> Unity] " + message
        );

        // ==========================
        // COM6：幫浦 Arduino
        // ==========================

        if (serialmanager.Port == "COM6")
        {
            if (RageRoomManager.Instance != null)
            {
                RageRoomManager.Instance
                    .OnPumpMessageReceived(message);
            }
        }

        // ==========================
        // COM5：氣球馬達 Arduino
        // ==========================

        else if (serialmanager.Port == "COM5")
        {
            // 保留原本 Console 顯示功能
            // 不觸發幫浦的注水流程
        }
    }
}
