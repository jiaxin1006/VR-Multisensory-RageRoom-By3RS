using UnityEngine;

public class BreakableObject : MonoBehaviour
{
    // 定義三種破壞物件類型
    public enum ObjectType
    {
        Vase,  // 花瓶（觸發香氛霧化＋肩膀洩壓）
        Sofa,  // 沙發（觸發頭頂氣球炸棉花＋肩膀洩壓）
        Door   // 門（觸發海風風扇＋肩膀洩壓＋切換海邊場景）
    }

    [Header("1. 物件類型設定")]
    public ObjectType objectType = ObjectType.Vase;

    [Header("2. 碎片與爆破力道")]
    public GameObject brokenPrefab;      // 對應的碎片群 Prefab
    public float explosionForce = 350f;
    public float explosionRadius = 3f;
    public float upwardsModifier = 0.5f;

    [Header("3. 音效與視覺特效")]
    public AudioClip smashSound;         // 碎裂音效（陶瓷聲 / 布料撕裂聲 / 木門爆裂聲）
    [Range(0f, 1f)]
    public float soundVolume = 1.0f;
    public ParticleSystem particlePrefab; // 特效（花瓶煙塵 / 沙發棉花飛散粒子 / 門木屑）

    [Header("4. 測試控制")]
    public bool enableSpaceKeyTest = false; // 勾選後按空白鍵可直接測試此物件
    public KeyCode testKey = KeyCode.Space; // 可為不同物件指定不同測試鍵（如 1, 2, 3）

    private bool isBroken = false;

    void Update()
    {
        if (enableSpaceKeyTest && Input.GetKeyDown(testKey))
        {
            TriggerBreak();
        }
    }

    // 實體碰撞觸發
    private void OnCollisionEnter(Collision collision)
    {
        CheckHit(collision.gameObject);
    }

    // Trigger 穿透觸發（VR 揮槌推薦用這個，最穩定不會漏判）
    private void OnTriggerEnter(Collider other)
    {
        CheckHit(other.gameObject);
    }

    private void CheckHit(GameObject hitObj)
    {
    // 防止重複觸發
        if (isBroken) return;

        // 判斷是否為槌子擊中物件
        if (hitObj.name == "HammerHead" ||
            hitObj.name == "SM_SuperHammer" ||
            hitObj.CompareTag("PlayerWeapon"))
        {
            // 根據被擊中的物件類型印出訊息
            switch (objectType)
            {
                case ObjectType.Vase:
                    Debug.Log("有打到花瓶");
                    break;

                case ObjectType.Sofa:
                    Debug.Log("有打到沙發");
                    break;

                case ObjectType.Door:
                    Debug.Log("有打到門");
                    break;
            }

            // 執行爆破
            TriggerBreak();
        }
    }

    // 公開破壞函式（碰撞、按鍵、或外部紅外線訊號都能直接呼叫）
    public void TriggerBreak()
    {
        if (isBroken) return;
        isBroken = true;

        // 1. 播放該物件專屬的碎裂音效
        if (smashSound != null)
        {
            AudioSource.PlayClipAtPoint(smashSound, transform.position, soundVolume);
        }

        // 2. 生成該物件專屬的視覺粒子（如沙發可放白色棉花粒子特效）
        if (particlePrefab != null)
        {
            ParticleSystem fx = Instantiate(particlePrefab, transform.position, Quaternion.identity);
            fx.Play();
            Destroy(fx.gameObject, fx.main.duration + fx.main.startLifetime.constantMax);
        }
// 3. 生成碎片群並施加爆破推力
        if (brokenPrefab != null)
        {
            GameObject brokenObj = Instantiate(brokenPrefab, transform.position, transform.rotation);
            brokenObj.SetActive(true);

            Rigidbody[] pieces = brokenObj.GetComponentsInChildren<Rigidbody>();
            foreach (Rigidbody rb in pieces)
            {
                rb.AddExplosionForce(explosionForce, transform.position, explosionRadius, upwardsModifier);
            }
        }


        // 4. 通知場景總管
        if (RageRoomManager.Instance != null)
        {
            Debug.Log("[Debug] 成功取得 RageRoomManager");

            RageRoomManager.Instance.OnObjectBroken(objectType);
        }
        else
        {
            Debug.LogError("[Debug] 找不到 RageRoomManager！");
        }

        // 5. 移除完好模型
        Destroy(gameObject);
    }
}