using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal; // Важно для URP

public class s_vignetteController : MonoBehaviour
{
    public Volume globalVolume;
    public float maxIntensity = 0.6f; // Максимальная сила затемнения
    public float fadeSpeed = 2f;      // Скорость плавного появления

    private Vignette vignette;
    private float targetIntensity = 0f;

    void Start()
    {
        // Находим Volume, если он не назначен
        if (globalVolume == null)
        {
            globalVolume = FindAnyObjectByType<Volume>();
        }

        if (globalVolume != null && globalVolume.profile != null)
        {
            // Находим эффект Vignette в профиле Volume
            if (globalVolume.profile.TryGet(out vignette))
            {
                // Принудительно включаем переопределение (чтобы галочка точно стояла)
                vignette.active = true;

                // На старте выключаем эффект
                vignette.intensity.value = 0f;
            }
            else
            {
                Debug.LogError("В профиле Volume не найден эффект Vignette! Добавьте его в Profile.");
            }
        }

        // Убеждаемся, что вес Volume равен 1, чтобы он работал
        if (globalVolume != null)
        {
            globalVolume.weight = 1f;
        }
    }

    void Update()
    {
        if (vignette != null)
        {
            // Плавно меняем Intensity внутри Vignette
            vignette.intensity.value = Mathf.Lerp(vignette.intensity.value, targetIntensity, Time.deltaTime * fadeSpeed);
        }
    }

    public void EnableVignette()
    {

        targetIntensity = maxIntensity;
    }

    public void DisableVignette()
    {
        targetIntensity = 0f;
    }
}