using UnityEngine;

public class Explode : MonoBehaviour
{
    [Header("1. 碎片物件設定")]
    [Tooltip("把做好的碎片父物件 Vase_Broken 拖進這裡")]
    public GameObject brokenVasePrefab;

    [Header("2. 爆破力道參數")]
    public float explosionForce = 350f;
    public float explosionRadius = 3f;
    public float upwardsModifier = 0.5f;

    [Header("3. 音效與煙塵粒子特效")]
    [Tooltip("放入花瓶碎裂音效檔 (.wav / .mp3)")]
    public AudioClip smashSound;
    [Range(0f, 1f)]
    public float soundVolume = 1.0f;

    [Tooltip("放入煙塵 ParticleSystem 的 Prefab")]
    public ParticleSystem dustEffectPrefab;

    [Header("4. 自動自爆測試設定")]
    public bool autoExplodeOnStart = true;
    public float delaySeconds = 3.0f;

    private bool hasExploded = false;

    void Start()
    {
        if (autoExplodeOnStart)
        {
            Invoke(nameof(TriggerExplode), delaySeconds);
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            TriggerExplode();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.name == "ball")
        {
            TriggerExplode();
        }
    }

    public void TriggerExplode()
    {
        if (hasExploded) return;
        hasExploded = true;

        // 1. 播放碎裂音效（即使花瓶被 Destroy，聲音仍會在原地完整播完）
        if (smashSound != null)
        {
            AudioSource.PlayClipAtPoint(smashSound, transform.position, soundVolume);
        }

        // 2. 生成煙塵粒子特效並播放
        if (dustEffectPrefab != null)
        {
            ParticleSystem dust = Instantiate(dustEffectPrefab, transform.position, Quaternion.identity);
            dust.Play();
            // 粒子播完後自動清理殘留物件（避免場景累積垃圾物件）
            Destroy(dust.gameObject, dust.main.duration + dust.main.startLifetime.constantMax);
        }

        // 3. 生成碎片群並施加爆炸推力
        if (brokenVasePrefab != null)
        {
            GameObject brokenObj = Instantiate(brokenVasePrefab, transform.position, transform.rotation);
            brokenObj.SetActive(true);

            Rigidbody[] pieces = brokenObj.GetComponentsInChildren<Rigidbody>();
            foreach (Rigidbody rb in pieces)
            {
                rb.AddExplosionForce(explosionForce, transform.position, explosionRadius, upwardsModifier);
            }
        }

        // 4. 刪除原本完好的花瓶
        Destroy(gameObject);
    }
}