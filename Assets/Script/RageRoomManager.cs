
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RageRoomManager : MonoBehaviour
{
    public static RageRoomManager Instance;

    // ==============================
    // 1. 氣球馬達 Arduino：COM5
    // ==============================

    [Header("1. 氣球馬達 Arduino 通訊設定")]
    public SerialSender serialSender;

    // ==============================
    // 2. 幫浦 Arduino：COM6
    // ==============================

    [Header("2. 幫浦 Arduino 通訊設定")]
    public SerialSender pumpSerialSender;

    // ==============================
    // 3. 初始注水設定
    // ==============================

    [Header("3. 初始注水設定（僅限未穿戴桌面測試）")]

    public bool autoFillOnStart = true;

    public bool benchSafetyConfirmed = false;

    private bool pumpSessionReady = false;
    private bool pumpReady = false;

    private bool fillCommandSent = false;

    private bool fillCompleted = false;

    // ==============================
    // 4. ESP32 無線通訊
    // ==============================

    [Header("4. ESP32 通訊設定")]
    public ESP32Sender esp32Sender;

    // ==============================
    // 5. 場景切換設定
    // ==============================

    [Header("5. 場景切換設定")]

    public string beachSceneName = "BeachScene";

    public float sceneTransitionDelay = 1.5f;

    [Header("6. 畫面淡出效果")]
    public CanvasGroup fadeCanvasGroup;

    private bool isTransitioning = false;

    // ==============================
    // 6. 初始化
    // ==============================

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        if (autoFillOnStart)
        {
            Debug.Log(
                "[幫浦] 等待 COM6 Arduino 初始化完成"
            );

            StartCoroutine(
                WaitForPumpReady()
            );
        }
    }

    // ==============================
    // 7. 等待 Arduino 初始化
    // ==============================



private IEnumerator WaitForPumpReady()
{
    // 初始化 Unity 本輪遊戲狀態
    pumpReady = false;
    pumpSessionReady = false;
    fillCommandSent = false;
    fillCompleted = false;

    // 等待 COM6 初始化
    yield return new WaitForSecondsRealtime(2f);

    float startTime = Time.realtimeSinceStartup;
    const float timeout = 15f;

    while (!pumpSessionReady)
    {
        if (Time.realtimeSinceStartup - startTime >= timeout)
        {
            Debug.LogError("[幫浦] 新遊戲初始化逾時");
            yield break;
        }

        SendToPumpArduino("PUMP_NEW_SESSION");

        Debug.Log("[幫浦] 正在初始化新一輪遊戲");

        yield return new WaitForSecondsRealtime(1f);
    }

    pumpReady = true;

    Debug.Log("[幫浦] 新遊戲初始化成功");

    TryStartInitialFilling();
}



    // ==============================
    // 8. 初始注水
    // ==============================

    private void TryStartInitialFilling()
    {
        if (!autoFillOnStart)
        {
            return;
        }

        if (!pumpReady)
        {
            return;
        }

        if (fillCommandSent)
        {
            return;
        }

        if (!benchSafetyConfirmed)
        {
            Debug.LogWarning(
                "[幫浦] 尚未確認桌面測試安全條件"
            );

            return;
        }

        if (pumpSerialSender == null)
        {
            Debug.LogError(
                "[幫浦] 尚未設定 Pump Serial Sender"
            );

            return;
        }

        SerialManager manager =
            pumpSerialSender.GetComponent<SerialManager>();

        if (manager == null ||
            manager.serialPort == null ||
            !manager.serialPort.IsOpen)
        {
            Debug.LogError(
                "[幫浦] COM6 尚未成功連線"
            );

            return;
        }

        if (manager.Port != "COM6")
        {
            Debug.LogError(
                "[幫浦] Pump Serial Sender 並非 COM6"
            );

            return;
        }

        // 每輪 Play Mode 僅傳送一次
        fillCommandSent = true;

        // 消耗本次測試的安全確認
        benchSafetyConfirmed = false;

        SendToPumpArduino("PUMP_FILL");

        Debug.Log(
            "[幫浦] 已發送初始注水指令"
        );
    }

    // ==============================
    // 9. 接收 COM6 Arduino 回傳
    // ==============================

    public void OnPumpMessageReceived(string message)
    {
        message = message.Trim();

        switch (message)
        {
            case "PUMP_SESSION_READY":
            pumpSessionReady = true;
            pumpReady = true;
            fillCompleted = false;
            Debug.Log("[幫浦] Arduino 新遊戲已準備完成");
            break;

            case "PUMP_READY":

                pumpReady = true;

                fillCompleted = false;

                Debug.Log(
                    "[幫浦] Arduino 初始化成功"
                );

                // 若之前已發送過注水指令，
                // 代表可能發生重新啟動
                // 不允許再次自動注水

                if (fillCommandSent)
                {
                    Debug.LogWarning(
                        "[幫浦] Arduino 重新啟動，禁止重複注水"
                    );
                }

                break;

            case "FILL_COMPLETED":

                Debug.Log(
                    "[幫浦] B1、B2 注水已停止"
                );

                break;

            case "WAITING_FOR_UNITY":

                fillCompleted = true;

                Debug.Log(
                    "[幫浦] 已準備完成，可以開始破壞物件"
                );

                break;

            case "PUMP_STOPPED":

                fillCompleted = false;

                Debug.Log(
                    "[幫浦] 所有幫浦已停止"
                );

                break;

            case "PUMP_RESET":
            case "PUMP_LOCKED":

                fillCompleted = false;

                Debug.LogWarning(
                    "[幫浦] 系統已鎖定"
                );

                break;

            case "SESSION_FINISHED":

                fillCompleted = false;

                Debug.Log(
                    "[幫浦] 本輪排水體驗結束"
                );

                break;
        }
    }

    // ==============================
    // 10. 接收物件破壞事件
    // ==============================


public void OnObjectBroken(
    BreakableObject.ObjectType type)
{
    // ==============================
    // 所有物件破壞事件：COM6 排水
    // ==============================

    Debug.Log("[破壞事件] " + type);
    Debug.Log("[幫浦] fillCompleted = " + fillCompleted);

    if (fillCompleted)
    {
        SendToPumpArduino("PUMP_SPEED_UP");

        Debug.Log("[幫浦] 已呼叫排水指令傳送");
    }
    else
    {
        Debug.LogWarning(
            "[幫浦] 尚未確認初始注水完成，無法排水"
        );
    }

    switch (type)
    {
        // ==========================
        // 花瓶：霧化器
        // ==========================

        case BreakableObject.ObjectType.Vase:

            Debug.Log("[花瓶破碎] 啟動霧化器");

            SendToESP32("VASE_MIST");

            break;

        // ==========================
        // 沙發：伺服馬達
        // ==========================

        case BreakableObject.ObjectType.Sofa:

            Debug.Log("[沙發破碎] 啟動伺服馬達");

            SendToArduino("SOFA_COTTON");

            break;

        // ==========================
        // 門板：風扇及場景切換
        // ==========================

        case BreakableObject.ObjectType.Door:

            Debug.Log("[門板破碎] 啟動風扇");

            SendToESP32("DOOR_WIND");

            if (!isTransitioning)
            {
                isTransitioning = true;

                StartCoroutine(
                    TransitionToBeachScene()
                );
            }

            break;
    }
}


    // ==============================
    // 11. 傳送給 COM5
    // ==============================

    private void SendToArduino(string command)
    {
        if (serialSender != null)
        {
            serialSender.SendData(command);
        }
        else
        {
            Debug.LogError(
                "尚未設定 COM5 SerialSender！"
            );
        }
    }

    // ==============================
    // 12. 傳送給 COM6
    // ==============================

    private void SendToPumpArduino(string command)
    {
        if (pumpSerialSender != null)
        {
            pumpSerialSender.SendData(command);
        }
        else
        {
            Debug.LogError(
                "尚未設定 COM6 Pump SerialSender！"
            );
        }
    }

    // ==============================
    // 13. 傳送給 ESP32
    // ==============================

    private void SendToESP32(string command)
    {
        if (esp32Sender != null)
        {
            esp32Sender.SendData(command);
        }
        else
        {
            Debug.LogError(
                "尚未設定 ESP32Sender！"
            );
        }
    }

    // ==============================
    // 14. 手動停止幫浦
    // ==============================

    [ContextMenu("Stop All Pumps")]
    public void StopAllPumps()
    {
        fillCompleted = false;

        SendToPumpArduino("PUMP_STOP");
    }

    // ==============================
    // 15. 切換至海邊場景
    // ==============================

    private IEnumerator TransitionToBeachScene()
    {
        float timer = 0f;

        while (timer < sceneTransitionDelay)
        {
            timer += Time.deltaTime;

            if (fadeCanvasGroup != null)
            {
                fadeCanvasGroup.alpha =
                    Mathf.Clamp01(
                        timer / sceneTransitionDelay
                    );
            }

            yield return null;
        }

        SceneManager.LoadScene(beachSceneName);
    }

    // ==============================
    // 16. 結束程式
    // ==============================

    private void OnApplicationQuit()
    {
        StopAllPumps();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
