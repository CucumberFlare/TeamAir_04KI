using UnityEngine;

public class s_cameraController : MonoBehaviour
{
    public Transform cameraTransform; //Позиция камера
    public float sensitivity = 150f; //Чувствительность мыши
    private float xRotation = 0f;

    // FOV
    public Camera cam;                 // камера (если пусто — возьмём Camera.main)
    public float defaultFOV = 60f;     // обычный FOV (запомним при старте)
    public float zoomedFOV = 35f;      // суженный FOV
    public float zoomSpeed = 4f;       // скорость зума
    private float targetFOV;           // к какому FOV плавно стремимся

    void Start()
    {
        //Фиксируем мышь в центре экрана
        Cursor.lockState = CursorLockMode.Locked;

        // инициализация FOV 
        if (cam == null) cam = GetComponent<Camera>();
        if (cam == null) cam = Camera.main;

        if (cam != null)
        {
            defaultFOV = cam.fieldOfView; // запоминаем текущий
            targetFOV = defaultFOV;
        }
    }

    void Update()
    {
        //Получаем движение мыши
        float mouseX = Input.GetAxis("Mouse X") * sensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * sensitivity * Time.deltaTime;

        //Поворот игрока влево/вправо
        transform.Rotate(Vector3.up * mouseX);

        //Наклон камеры вверх/вниз
        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);
        cameraTransform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        //плавный зум FOV
        if (cam != null)
        {
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFOV, zoomSpeed * Time.deltaTime);
        }
        
    }

    // методы для шишки

    ///<summary>
    ///Сузить FOV (вызывается шишкой при взаимодействии)
    ///</summary>
    public void ZoomIn()
    {
        targetFOV = zoomedFOV;
    }

    ///<summary>
    ///Вернуть обычный FOV (если понадобится)
    ///</summary>
    public void ZoomOut()
    {
        targetFOV = defaultFOV;
    }
    
}