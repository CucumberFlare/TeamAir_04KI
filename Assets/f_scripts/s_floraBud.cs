using UnityEngine;

public class s_floraBud : MonoBehaviour
{
    [Header("Ссылки")]
    public Transform player;                 // игрок
    public Transform flora;                  // флора, у которой сидит шишка
    public s_cameraController cameraController; // для сужения FOV
    public GameObject budMessage;            // сообщение дотрагивания до шишки

    [Header("Прыжки")]
    public float detectRadius = 4f;          // радиус, с которого шишка начинает прыгать
    public float jumpHeight = 0.4f;          // высота прыжка
    public float jumpSpeed = 6f;             // скорость прыжка
    public float jumpInterval = 0.7f;        // пауза между прыжками

    [Header("Взаимодействие")]
    public float interactRadius = 2f;        // радиус, с которого можно нажать E
    public KeyCode interactKey = KeyCode.E;

    private Vector3 startPos;
    private float jumpTimer = 0f;
    private bool isJumping = false;
    private bool isBudUsed = false;
    public s_vignetteController vignetteController;

    void Start()
    {
        startPos = transform.position;

        if (player == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }
        budMessage?.gameObject.SetActive(false);
    }

    void Update()
    {
        if (player == null) return;

        float distToPlayer = Vector3.Distance(player.position, transform.position);

        //Прыжки, когда игрок рядом
        if (distToPlayer <= detectRadius && !isJumping)
        {
            jumpTimer -= Time.deltaTime;
            if (jumpTimer <= 0f)
            {
                StartCoroutine(Jump());
                jumpTimer = jumpInterval;
            }
        }

        //Взаимодействие по E
        if (!isBudUsed && distToPlayer <= interactRadius
            && Input.GetKeyDown(interactKey))
        {
            isBudUsed = true;
            budMessage?.gameObject.SetActive(true);
            // Сужение FOV
            if (cameraController != null)
            {
                cameraController.ZoomIn();
            }

            // Включаем затемнение
            if (vignetteController != null)
            {
                vignetteController.EnableVignette();
            }
               
        }
    }

    System.Collections.IEnumerator Jump()
    {
        isJumping = true;

        // Вверх
        float t = 0f;
        while (t < 0.15f)
        {
            t += Time.deltaTime;
            transform.position = startPos + Vector3.up * Mathf.Lerp(0f, jumpHeight, t / 0.15f);
            yield return null;
        }

        // Вниз
        t = 0f;
        while (t < 0.15f)
        {
            t += Time.deltaTime;
            transform.position = startPos + Vector3.up * Mathf.Lerp(jumpHeight, 0f, t / 0.15f);
            yield return null;
        }

        transform.position = startPos;
        isJumping = false;
    }
}