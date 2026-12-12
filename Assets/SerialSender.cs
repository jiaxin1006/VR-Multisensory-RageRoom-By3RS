
using System;
using System.Text;
using UnityEngine;
using System.IO.Ports;

public class SerialSender : MonoBehaviour
{
    private SerialManager serialmanager;

    // ==============================
    // 1. 初始化
    // ==============================

    void Awake()
    {
        serialmanager = GetComponent<SerialManager>();
    }

    // ==============================
    // 2. 傳送指令給 Arduino
    // ==============================

    public void SendData(string command)
    {
        if (serialmanager == null ||
            serialmanager.serialPort == null ||
            !serialmanager.serialPort.IsOpen)
        {
            Debug.LogWarning(
                "[" + gameObject.name + "] Arduino 尚未連線"
            );

            return;
        }

        try
        {
            byte[] data =
                Encoding.ASCII.GetBytes(command + "\n");

            serialmanager.serialPort.Write(
                data,
                0,
                data.Length
            );

            Debug.Log(
                "[Unity -> " + serialmanager.Port + "] "
                + command
            );
        }
        catch (Exception e)
        {
            Debug.LogError(
                "[" + serialmanager.Port + "] "
                + "傳送失敗：" + e.Message
            );
        }
    }

    // ==============================
    // 3. 確認是否為幫浦 Arduino
    // ==============================

    private bool IsPumpArduino()
    {
        if (serialmanager == null ||
            serialmanager.Port != "COM6")
        {
            Debug.LogWarning(
                "[幫浦] 請在 COM6 Pump Serial Manager 操作"
            );

            return false;
        }

        return true;
    }
    
    //測試發送指令給幫浦 Arduino
    [ContextMenu("Test Pump Connection")]
    public void TestPumpConnection()
    {
        if (!IsPumpArduino()) return;

        SendData("PING");
    }

    // ==============================
    // 4. 初始注水測試
    // ==============================

    [ContextMenu("Start Initial Filling")]
    public void StartInitialFilling()
    {
        if (!IsPumpArduino()) return;

        if (RageRoomManager.Instance == null)
        {
            Debug.LogWarning("[幫浦] 找不到 RageRoomManager");
            return;
        }

        if (!RageRoomManager.Instance.benchSafetyConfirmed)
        {
            Debug.LogWarning("[幫浦] 尚未確認桌面測試安全條件");
            return;
        }

        RageRoomManager.Instance.benchSafetyConfirmed = false;

        SendData("PUMP_FILL");
    }

    // ==============================
    // 5. 測試排水速度增加
    // ==============================

    [ContextMenu("Test Pump Speed Up")]
    public void TestPumpSpeedUp()
    {
        if (!IsPumpArduino()) return;

        SendData("PUMP_SPEED_UP");
    }

    // ==============================
    // 6. 停止所有幫浦
    // ==============================

    [ContextMenu("Stop Pumps")]
    public void StopPumps()
    {
        if (!IsPumpArduino()) return;

        SendData("PUMP_STOP");
    }

    // ==============================
    // 7. 重設幫浦速度並停止
    // ==============================

    [ContextMenu("Reset Pumps")]
    public void ResetPumps()
    {
        if (!IsPumpArduino()) return;

        SendData("PUMP_RESET");
    }
}
