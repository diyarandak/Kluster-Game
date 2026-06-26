using UnityEngine;

// Bu betik, karadelik shader'larını ve animasyonunu kontrol eder.
// Unity 6 / URP 6000.x için optimize edilmiştir.
public class BlackHoleController : MonoBehaviour
{
    [Header("Shader Malzemeleri")]
    [Tooltip("Girdap (Vortex) Shader'ını kullanan malzeme.")]
    public Material blackHoleVortexMaterial;
    [Tooltip("Neon Ring Shader'ını kullanan malzeme.")]
    public Material neonRingMaterial;

    [Header("Animasyon Parametreleri")]
    [Tooltip("Karadelik girdabının temel dönüş hızı.")]
    public float rotationSpeed = 1f;
    [Tooltip("Neon halkanın parlamasının nabız atış hızı.")]
    public float ringPulsationSpeed = 2f;
    [Tooltip("Nabız atışının ne kadar güçlü olacağı.")]
    public float ringPulsationStrength = 0.2f;

    // Performans için Shader Property ID'lerini önbelleğe alıyoruz.
    private int rotSpeedID;
    private int emissionID;

    private void Awake()
    {
        // Malzeme property isimlerini ID'lere çevirip saklıyoruz.
        // Update içinde string kullanmaktan çok daha hızlıdır.
        rotSpeedID = Shader.PropertyToID("_RotSpeed");
        emissionID = Shader.PropertyToID("_Emission");
    }

    private void Update()
    {
        // Karadelik girdabı malzemesinin parametrelerini güncelle (Dönüş Hızı)
        if (blackHoleVortexMaterial != null)
        {
            blackHoleVortexMaterial.SetFloat(rotSpeedID, rotationSpeed);
        }

        // Neon halka malzemesinin parametrelerini güncelle (Nabız Atışı / Emission)
        if (neonRingMaterial != null)
        {
            // Sinüs dalgası ile nabız oluştur (Her zaman pozitif olması için Abs kullanıyoruz)
            float pulse = Mathf.Abs(Mathf.Sin(Time.time * ringPulsationSpeed));
            // Işıma gücünü nabız gibi artırıp azaltın (Bloom efekti için)
            // Temel emisyon 2.0f + nabız gücü
            neonRingMaterial.SetFloat(emissionID, 2.0f + pulse * ringPulsationStrength);
        }
    }
}
