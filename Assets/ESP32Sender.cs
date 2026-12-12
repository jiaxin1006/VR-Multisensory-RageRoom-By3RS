
using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

public class ESP32Sender : MonoBehaviour
{
    [Header("1. ESP32 網路設定")]

    public string esp32IP = "172.20.10.2";

    public int esp32Port = 4210;

    private UdpClient udpClient;

    // ==============================
    // 2. 初始化 UDP
    // ==============================

    void Awake()
    {
        udpClient = new UdpClient();

        Debug.Log("[ESP32] UDP Sender Ready");
    }

    // ==============================
    // 3. 傳送指令給 ESP32
    // ==============================

    public void SendData(string command)
    {
        try
        {
            if (udpClient == null)
            {
                Debug.LogError("[ESP32] UDP 尚未初始化");
                return;
            }

            Debug.Log("[ESP32] 目前設定的 IP：[" + esp32IP + "]");

            if (!IPAddress.TryParse(esp32IP.Trim(), out IPAddress ip))
            {
                Debug.LogError("[ESP32] IP 格式錯誤：[" + esp32IP + "]");
                return;
            }

            IPEndPoint endpoint =
                new IPEndPoint(ip, esp32Port);

            byte[] data =
                Encoding.ASCII.GetBytes(command);

            udpClient.Send(
                data,
                data.Length,
                endpoint
            );

            Debug.Log(
                "[Unity -> ESP32] " + command
            );
        }
        catch (Exception e)
        {
            Debug.LogError(
                "[ESP32] 傳送失敗：" + e.Message
            );
        }
    }

    // ==============================
    // 4. 測試霧化器
    // ==============================

    [ContextMenu("Test Mist")]
    public void TestMist()
    {
        SendData("VASE_MIST");
    }

    // ==============================
    // 5. 測試風扇
    // ==============================

    [ContextMenu("Test Fan")]
    public void TestFan()
    {
        SendData("DOOR_WIND");
    }

    // ==============================
    // 6. 停止所有裝置
    // ==============================

    [ContextMenu("Stop All")]
    public void StopAll()
    {
        SendData("STOP_ALL");
    }

    // ==============================
    // 7. 關閉 UDP
    // ==============================

    private void OnDestroy()
    {
        if (udpClient != null)
        {
            udpClient.Close();
            udpClient = null;
        }
    }
}
