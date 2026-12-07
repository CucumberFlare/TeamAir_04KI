using UnityEngine;

public class s_effectResetter : MonoBehaviour
{
    // Сюда перетащите объект, на котором висит s_vignetteController (обычно это игрок или сам Global Volume)
    public s_vignetteController vignetteController;
    public s_cameraController cameraController;
    public GameObject budMessage;
    void Start()
    {
        if (vignetteController == null)
        {
            // Если забыли перетащить, ищем на сцене
            vignetteController = FindAnyObjectByType<s_vignetteController>();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Проверяем, что в триггер вошел именно Игрок
        if (other.CompareTag("Player"))
        {
            budMessage?.gameObject.SetActive(false);
            vignetteController?.DisableVignette(); // Вызываем сброс!
            cameraController?.ZoomOut();
        }
    }
}