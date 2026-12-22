
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RageRoomManager : MonoBehaviour
{
    public static RageRoomManager Instance;

    // ==============================
    // 1. 氣球馬達及電磁鐵 Arduino：COM4
    // ==============================

    [Header("1. 氣球馬達及電磁鐵 Arduino 通訊設定")]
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

    // ==============================
    // 6. 畫面淡出效果
    // ==============================

    [Header("6. 畫面淡出效果")]
    public CanvasGroup fadeCanvasGroup;

    private bool isTransitioning = false;

    // ==============================
    // 7. 場景燈光控制（新增）
    // ==============================

    [Header("7. 場景燈光控制")]
    public Light sceneLight;

    [Header("初始燈光")]

    public Color initialLightColor =
        new Color32(139, 166, 199, 255);

    public float initialLightIntensity = 0.5f;

    [Header("第一次破壞燈光")]

    public Color firstBreakLightColor =
        new Color32(217, 230, 255, 255);

    public float firstBreakLightIntensity = 0.8f;

    [Header("第二次破壞燈光")]

    public Color secondBreakLightColor =
        new Color32(255, 217, 166, 255);

    public float secondBreakLightIntensity = 1.2f;

    [Header("門板破壞燈光")]

    public Color finalLightColor = Color.white;

    public float finalLightIntensity = 1.5f;

    [Header("燈光漸變時間")]

    public float lightTransitionDuration = 2f;

    private Coroutine lightCoroutine;

    private int brokenObjectCount = 0;

    private bool vaseLightingTriggered = false;
    private bool sofaLightingTriggered = false;
    private bool doorLightingTriggered = false;

    // ==============================
    // 8. 初始化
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
        // ==============================
        // 初始化場景燈光（新增）
        // ==============================

        brokenObjectCount = 0;

        vaseLightingTriggered = false;
        sofaLightingTriggered = false;
        doorLightingTriggered = false;

        if (sceneLight != null)
        {
            sceneLight.color = initialLightColor;

            sceneLight.intensity =
                initialLightIntensity;

            Debug.Log(
                "[燈光] 初始場景燈光設定完成"
            );
        }
        else
        {
            Debug.LogWarning(
                "[燈光] 尚未綁定 Scene Light"
            );
        }

        // ==============================
        // 原本 COM6 幫浦初始化
        // ==============================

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
    // 9. 等待 Arduino 初始化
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
                Debug.LogError(
                    "[幫浦] 新遊戲初始化逾時"
                );

                yield break;
            }

            SendToPumpArduino("PUMP_NEW_SESSION");

            Debug.Log(
                "[幫浦] 正在初始化新一輪遊戲"
            );

            yield return new WaitForSecondsRealtime(1f);
        }

        pumpReady = true;

        Debug.Log(
            "[幫浦] 新遊戲初始化成功"
        );

        TryStartInitialFilling();
    }

    // ==============================
    // 10. 初始注水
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
    // 11. 接收 COM6 Arduino 回傳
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

                Debug.Log(
                    "[幫浦] Arduino 新遊戲已準備完成"
                );

                break;

            case "PUMP_READY":

                pumpReady = true;
                fillCompleted = false;

                Debug.Log(
                    "[幫浦] Arduino 初始化成功"
                );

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
    // 12. 接收物件破壞事件
    // ==============================

    public void OnObjectBroken(
        BreakableObject.ObjectType type)
    {
        Debug.Log("[破壞事件] " + type);

        // ==============================
        // 0. 更新場景燈光（新增）
        // ==============================

        UpdateLightingProgress(type);

        // ==============================
        // 1. 所有物件破壞：COM4 電磁鐵
        // ==============================

        SendToArduino("MAGNET_HIT");

        Debug.Log(
            "[電磁鐵] 已呼叫觸發指令傳送"
        );

        // ==============================
        // 2. 所有物件破壞：COM6 排水
        // ==============================

        Debug.Log(
            "[幫浦] fillCompleted = " + fillCompleted
        );

        if (fillCompleted)
        {
            SendToPumpArduino("PUMP_SPEED_UP");

            Debug.Log(
                "[幫浦] 已呼叫排水指令傳送"
            );
        }
        else
        {
            Debug.LogWarning(
                "[幫浦] 尚未確認初始注水完成，無法排水"
            );
        }

        // ==============================
        // 3. 個別物件的實體互動
        // ==============================

        switch (type)
        {
            // ==========================
            // 花瓶：霧化器
            // ==========================

            case BreakableObject.ObjectType.Vase:

                Debug.Log(
                    "[花瓶破碎] 啟動霧化器"
                );

                SendToESP32("VASE_MIST");

                break;

            // ==========================
            // 沙發：氣球伺服馬達
            // ==========================

            case BreakableObject.ObjectType.Sofa:

                Debug.Log(
                    "[沙發破碎] 啟動伺服馬達"
                );

                SendToArduino("SOFA_COTTON");

                break;

            // ==========================
            // 門板：風扇及場景切換
            // ==========================

            case BreakableObject.ObjectType.Door:

                Debug.Log(
                    "[門板破碎] 啟動風扇"
                );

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
    // 13. 傳送給 COM4
    // 氣球馬達及電磁鐵
    // ==============================

    private void SendToArduino(string command)
    {
        if (serialSender == null)
        {
            Debug.LogError(
                "[COM4] 尚未設定 SerialSender！"
            );

            return;
        }

        if (!serialSender.isActiveAndEnabled)
        {
            Debug.LogWarning(
                "[COM4] SerialSender 尚未啟用！"
            );

            return;
        }

        SerialManager manager =
            serialSender.GetComponent<SerialManager>();

        if (manager == null)
        {
            Debug.LogError(
                "[COM4] 找不到 SerialManager！"
            );

            return;
        }

        if (manager.Port != "COM4")
        {
            Debug.LogError(
                "[COM4] Port 設定錯誤，目前為：" +
                manager.Port
            );

            return;
        }

        try
        {
            if (manager.serialPort == null ||
                !manager.serialPort.IsOpen)
            {
                Debug.LogError(
                    "[COM4] Arduino 尚未成功連線！"
                );

                return;
            }

            Debug.Log(
                "[COM4] 準備傳送指令：" + command
            );

            serialSender.SendData(command);
        }
        catch (System.Exception e)
        {
            Debug.LogError(
                "[COM4] 傳送指令失敗：" + e.Message
            );
        }
    }

    // ==============================
    // 14. 傳送給 COM6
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
    // 15. 傳送給 ESP32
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
    // 16. 手動停止幫浦
    // ==============================

    [ContextMenu("Stop All Pumps")]
    public void StopAllPumps()
    {
        fillCompleted = false;

        SendToPumpArduino("PUMP_STOP");
    }

    // ==============================
    // 17. 更新場景燈光進度（新增）
    // ==============================

    private void UpdateLightingProgress(
        BreakableObject.ObjectType type)
    {
        // 門板破壞後，不再改變其他階段燈光

        if (doorLightingTriggered)
        {
            return;
        }

        switch (type)
        {
            case BreakableObject.ObjectType.Vase:

                // 避免同一物件重複計算燈光進度

                if (vaseLightingTriggered)
                {
                    return;
                }

                vaseLightingTriggered = true;

                brokenObjectCount++;

                break;

            case BreakableObject.ObjectType.Sofa:

                // 避免同一物件重複計算燈光進度

                if (sofaLightingTriggered)
                {
                    return;
                }

                sofaLightingTriggered = true;

                brokenObjectCount++;

                break;

            case BreakableObject.ObjectType.Door:

                doorLightingTriggered = true;

                ChangeLighting(
                    finalLightColor,
                    finalLightIntensity,
                    Mathf.Min(
                        lightTransitionDuration,
                        sceneTransitionDelay
                    )
                );

                Debug.Log(
                    "[燈光] 最終階段：準備進入海邊"
                );

                return;

            default:

                return;
        }

        // ==============================
        // 第一次破壞：淺藍白色
        // ==============================

        if (brokenObjectCount == 1)
        {
            ChangeLighting(
                firstBreakLightColor,
                firstBreakLightIntensity,
                lightTransitionDuration
            );

            Debug.Log(
                "[燈光] 第一階段：初步釋放"
            );
        }

        // ==============================
        // 第二次破壞：暖黃色
        // ==============================

        else if (brokenObjectCount >= 2)
        {
            ChangeLighting(
                secondBreakLightColor,
                secondBreakLightIntensity,
                lightTransitionDuration
            );

            Debug.Log(
                "[燈光] 第二階段：情緒釋放"
            );
        }
    }

    // ==============================
    // 18. 啟動燈光漸變（新增）
    // ==============================

    private void ChangeLighting(
        Color targetColor,
        float targetIntensity,
        float duration)
    {
        if (sceneLight == null)
        {
            Debug.LogWarning(
                "[燈光] Scene Light 尚未設定"
            );

            return;
        }

        // 停止上一個燈光漸變

        if (lightCoroutine != null)
        {
            StopCoroutine(lightCoroutine);

            lightCoroutine = null;
        }

        // 若漸變時間為 0，直接切換燈光

        if (duration <= 0f)
        {
            sceneLight.color = targetColor;

            sceneLight.intensity = targetIntensity;

            return;
        }

        // 開始新的燈光漸變

        lightCoroutine = StartCoroutine(
            TransitionLighting(
                targetColor,
                targetIntensity,
                duration
            )
        );
    }

    // ==============================
    // 19. 燈光漸變 Coroutine（新增）
    // ==============================

    private IEnumerator TransitionLighting(
        Color targetColor,
        float targetIntensity,
        float duration)
    {
        Color startColor = sceneLight.color;

        float startIntensity =
            sceneLight.intensity;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (sceneLight == null)
            {
                lightCoroutine = null;

                yield break;
            }

            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            // 讓燈光變化更加自然

            t = Mathf.SmoothStep(0f, 1f, t);

            sceneLight.color = Color.Lerp(
                startColor,
                targetColor,
                t
            );

            sceneLight.intensity = Mathf.Lerp(
                startIntensity,
                targetIntensity,
                t
            );

            yield return null;
        }

        // 確保最終燈光設定正確

        if (sceneLight != null)
        {
            sceneLight.color = targetColor;

            sceneLight.intensity = targetIntensity;
        }

        lightCoroutine = null;

        Debug.Log(
            "[燈光] 漸變完成"
        );
    }

    // ==============================
    // 20. 切換至海邊場景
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
    // 21. 結束程式
    // ==============================

    private void OnApplicationQuit()
    {
        // COM4：停止電磁鐵及伺服馬達歸位

        SendToArduino("STOP_ALL");

        // COM6：原本的幫浦停止功能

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
