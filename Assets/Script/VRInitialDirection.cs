using System.Collections;
using UnityEngine;

public class VRInitialDirection : MonoBehaviour
{
    [Header("VR 頭盔攝影機")]
    public Transform centerEyeAnchor;

    [Header("指定初始面向")]
    public Transform spawnPoint;

    [Header("等待 VR 初始化的時間")]
    public float waitTime = 2.0f;

    private IEnumerator Start()
    {
        // 等待 VR 頭盔初始化
        yield return new WaitForSecondsRealtime(waitTime);

        ResetDirection();
    }

    public void ResetDirection()
    {
        if (centerEyeAnchor == null || spawnPoint == null)
        {
            Debug.LogError("尚未設定 VR 攝影機或 Spawn Point");
            return;
        }

        // 取得玩家目前的水平朝向
        Vector3 currentForward = Vector3.ProjectOnPlane(
            centerEyeAnchor.forward, Vector3.up);

        // 取得希望玩家面向的方向
        Vector3 targetForward = Vector3.ProjectOnPlane(
            spawnPoint.forward, Vector3.up);

        // 避免玩家垂直向上或向下看時校正失敗
        if (currentForward.sqrMagnitude < 0.0001f ||
            targetForward.sqrMagnitude < 0.0001f)
        {
            Debug.LogWarning("請讓玩家保持平視後再校正");
            return;
        }

        // 計算需要修正的水平旋轉角度
        float angle = Vector3.SignedAngle(
            currentForward,
            targetForward,
            Vector3.up
        );

        // 以頭盔位置為中心旋轉整個 Camera Rig
        transform.RotateAround(
            centerEyeAnchor.position,
            Vector3.up,
            angle
        );

        Debug.Log("VR 初始朝向校正完成：" + angle);
    }
}