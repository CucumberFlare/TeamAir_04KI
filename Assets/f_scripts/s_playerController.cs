using System;
using System.Collections;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class s_playerController : MonoBehaviour
{
    public int score = 0;
    public int floraReward = 10; //сколько очков даёт одна флора
    public int florsCollected = 0; //сколько флор сдано
    private int totalFlors = 0; //сколько всего флор на сцене
    public int GetTotalFlors() => totalFlors;
    public int currentSceneIndex;

    public float speed = 7f;
    public float jumpVelocity = 5f; //Скорость прыжка
    private float runMultiplate = 1f; //Мультипликатор для бега
    private float florsBoost = 1f;
    private float submitHoldTime = 1f; //сколько держать Q
    private float submitTimer = 0f;
    public float maxDistance = 3.5f;
    public float groundCheckDistance = 1.1f;
    private float jumpBoost = 1f;  // Мультипликатор высоты прыжка

    private bool isSubmitting = false;
    public bool isFloraCollected = false;
    private bool isProggresing = false;

    public GameObject submitMessage; //Сообщение-подсказка для клавиши E при сдаче
    public GameObject collectMessage; //Сообщение-подсказка для клавиши E при сборе
    public GameObject currentBase;
    public GameObject currentFlora;
    public GameObject messageFromBase;

    public Slider submitProgressBar; //прогресс сдачи
    public Slider progressBar;
    public TMP_Text scoreText; //UI для отображения очков
    public TMP_Text floraScoreText; //UI для отображения числа флоры

    private Rigidbody rb;
    private Renderer renderer;
    private Coroutine Symbiosis;
    public Animator animator;
    public LayerMask groundMask = 0;

    [Header("Звук шагов")]
    public AudioSource footstepSource;
    public AudioClip[] footstepClips;
    public float stepInterval = 0.5f;
    public float stepIntervalRun = 0.32f;
    private float stepTimer = 0f;
    [Header("Звуки флоры")]
    public AudioSource floraAudioSource; // Отдельный источник (или можно использовать footstepSource)
    public AudioClip floraPickupClip;    // Звук сбора (например, срыв растения)
    public AudioClip floraSubmitClip;    // Звук сдачи (например, приятный звон)



    void Start()
    {
        rb = GetComponent<Rigidbody>();
        renderer = GetComponent<Renderer>();

        progressBar?.gameObject.SetActive(false);
        collectMessage?.gameObject.SetActive(false);
        submitMessage?.gameObject.SetActive(false);
        submitProgressBar?.gameObject.SetActive(false);
        messageFromBase?.gameObject.SetActive(false);

        currentBase = GameObject.FindWithTag("Base");

        GameObject[] flors = GameObject.FindGameObjectsWithTag("SwampFlora");
        GameObject[] jumpFlors = GameObject.FindGameObjectsWithTag("JumpFlora");
        totalFlors = (flors != null ? flors.Length : 0) + (jumpFlors != null ? jumpFlors.Length : 0);

        UpdateScoreUI();
        currentSceneIndex = SceneManager.GetActiveScene().buildIndex;

        string currentScene = SceneManager.GetActiveScene().name;

        // Проверяем, что это действительно уровень, а не меню
        if (currentScene.StartsWith("Level"))
        {
            PlayerPrefs.SetString("LastLevel", currentScene);
            PlayerPrefs.Save();
            Debug.Log("Текущий уровень сохранен в память: " + currentScene);
        }
    }

    void FixedUpdate()
    {
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        Vector3 moveInput = (transform.forward * z + transform.right * x).normalized;

        // фактическое смещение за текущий кадр
        Vector3 delta = moveInput * speed * Time.fixedDeltaTime * runMultiplate * florsBoost;
        rb.MovePosition(rb.position + delta);

        // передаём в Animator фактическую скорость в секунду
        float currentSpeed = delta.magnitude / Time.fixedDeltaTime;
        if (animator != null)
        {
            animator.SetFloat("Speed", currentSpeed);
        }
    }

    void Update()
    {

        Vector3 rayDirection = transform.forward;
        rayDirection.y = 0;
        rayDirection.Normalize();

        Ray ray = new Ray(transform.position, rayDirection);
        RaycastHit hit;

        bool hitSomething = Physics.Raycast(ray, out hit, maxDistance);

        //Флора 
        if (hitSomething && (hit.collider.CompareTag("SwampFlora") || hit.collider.CompareTag("JumpFlora")) && !isFloraCollected)
        {
            currentFlora = hit.collider.gameObject;
            collectMessage?.gameObject.SetActive(true);

            if (Input.GetKeyDown(KeyCode.E) && !isProggresing)
            {
                Symbiosis = StartCoroutine(StartSymbiosis());
            }
        }
        //База
        if (hitSomething && hit.collider.CompareTag("Base"))
        {
            currentBase = hit.collider.gameObject;

            if (isFloraCollected && !isProggresing && !isSubmitting)
            {
                submitMessage?.gameObject.SetActive(true);

                if (Input.GetKey(KeyCode.E))
                {
                    if (!isSubmitting) StartSubmit();
                }
            }
            else
            {
                submitMessage?.gameObject.SetActive(false);
            }
        }
        else
        {
            //ушли от базы — сбрасываем
            if (currentBase != null)
            {
                submitMessage?.gameObject.SetActive(false);
                if (isSubmitting) CancelSubmit();
                currentBase = null;
            }
        }
        //обновление удержания E на базе
        if (isSubmitting)
        {
            if (!Input.GetKey(KeyCode.E))
            {
                CancelSubmit();
            }
            else
            {
                submitTimer += Time.deltaTime;
                if (submitProgressBar != null)
                    submitProgressBar.value = Mathf.Clamp01(submitTimer / submitHoldTime);

                if (submitTimer >= submitHoldTime)
                {
                    CompleteSubmit();
                }
            }
        }

        if (!hitSomething) { CheckRayDinstance(); }

        if (Input.GetKeyUp(KeyCode.E) && isProggresing) { StopSymbiosis(); }

        //Механика прыжка
        if (Input.GetKeyDown(KeyCode.Space) && IsGrounded())
        {
            rb.AddForce(Vector3.up * jumpVelocity * jumpBoost, ForceMode.Impulse);
        }

        //Механика бега
        if (Input.GetKey(KeyCode.LeftShift)) { runMultiplate = 2f; }
        else { runMultiplate = 1f; }

        //Прячем подсказку при зажатии E, отходе от currentFlora, уничтожении currentFlora
        if (isProggresing ||
            (currentFlora != null &&
            Vector3.Distance(transform.position, currentFlora.transform.position) > maxDistance))
        {
            collectMessage?.gameObject.SetActive(false);
        }
        HandleFootsteps();
        if (totalFlors > 0 && florsCollected >= totalFlors)
        {
            Cursor.lockState = CursorLockMode.Confined;
            SceneManager.LoadScene(currentSceneIndex + 1);
        }
    }

    IEnumerator StartSymbiosis()
    {
        isProggresing = true;
        if (progressBar != null)
        {
            progressBar.gameObject.SetActive(true);
            progressBar.value = 0;
        }

        float symTime = 3f;
        float symPlayerTime = 0f;

        while (symPlayerTime < symTime)
        {
            symPlayerTime += Time.deltaTime;

            if (progressBar != null)
            {
                progressBar.value = symPlayerTime / symTime;
            }

            if (currentFlora == null || Vector3.Distance(transform.position, currentFlora.transform.position) > maxDistance)
            {
                StopSymbiosis();
                yield break;
            }

            yield return null;
        }
        SymbiosisCleared();
    }

    void CheckRayDinstance()
    {
        if (isProggresing && currentFlora != null)
        {
            if (Vector3.Distance(transform.position, currentFlora.transform.position) > maxDistance)
            {
                StopSymbiosis();
            }
        }
    }
    void StopSymbiosis()
    {
        if (Symbiosis != null)
        {
            StopCoroutine(Symbiosis);
            Symbiosis = null;
        }

        isProggresing = false;
        if (progressBar != null)
        {
            progressBar.value = 0;
            progressBar.gameObject.SetActive(false);
        }
    }

    void SymbiosisCleared()
    {
        isProggresing = false;
        Symbiosis = null;
        progressBar?.gameObject.SetActive(false);
        isFloraCollected = true;
        if (floraAudioSource != null && floraPickupClip != null)
        {
            floraAudioSource.PlayOneShot(floraPickupClip);
        }

        // Проверяем, что флора всё ещё существует (не уничтожена и не убежала)
        if (currentFlora != null)
        {
            if (currentFlora.CompareTag("JumpFlora"))
            {
                // Если это прыжковая флора
                jumpBoost = 1.5f; // Увеличиваем высоту прыжка в 1.5 раза
                florsBoost = 1f;  // Скорость оставляем обычной
            }
            // Если это SwampFlora
            else 
            {
                // Если это обычная флора
                florsBoost = 1.5f; // Увеличиваем скорость в 1.5 раза
                jumpBoost = 1f;    // Прыжок оставляем обычным
            }
            // Включаем подсказку, что флору можно сдавать на базе
            messageFromBase?.gameObject.SetActive(true);
            // Ищем все источники света в дочерних объектах флоры (даже выключенные)
            Light[] lights = currentFlora.GetComponentsInChildren<Light>(true);
            foreach (var l in lights)
            {
                l.enabled = false;
            }
            currentFlora.tag = "CollectedFlora";

            // Очищаем ссылку, так как флора уже "в руках" игрока
            currentFlora = null;
        }
    }
    /// <summary>
    /// Сдача флоры на базе
    /// </summary>
    void StartSubmit()
    {
        isSubmitting = true;
        submitTimer = 0f;
        if (submitProgressBar != null)
        {
            messageFromBase?.gameObject?.SetActive(false);
            submitProgressBar.gameObject.SetActive(true);
            submitProgressBar.value = 0f;
        }
    }
    /// <summary>
    /// Если игрок нарушил условия сдачи флоры на базе
    /// </summary>
    void CancelSubmit()
    {
        isSubmitting = false;
        submitTimer = 0f;
        if (submitProgressBar != null)
        {
            submitProgressBar.value = 0f;
            submitProgressBar.gameObject.SetActive(false);
            messageFromBase?.gameObject?.SetActive(true);
        }
    }

    /// <summary>
    /// Завершение сдачи флоры
    /// </summary>
    void CompleteSubmit()
    {
        isSubmitting = false;
        submitTimer = 0f;
        submitProgressBar?.gameObject.SetActive(false);
        submitMessage?.gameObject.SetActive(false);

        if (!isFloraCollected) return; //страховка

        isFloraCollected = false;
        score += floraReward;
        florsBoost = 1f;
        jumpBoost = 1f;
        florsCollected++; //увеличиваем счётчик
        Invoke(nameof(UpdateScoreUI), 0.01f); //обновляем UI
        if (floraAudioSource != null && floraSubmitClip != null)
        {
            floraAudioSource.PlayOneShot(floraSubmitClip);
        }
    }

    /// <summary>
    /// Обновляем очки флоры в UI
    /// </summary>
    void UpdateScoreUI()
    {
        if (scoreText != null)
            scoreText.text = $"{score}";

        if (floraScoreText != null)
            floraScoreText.text = $"{florsCollected} / {totalFlors}";
    }

    ///<summary>
    ///Проверка на столкновение с зоной смерти
    ///</summary>
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Death"))
        {
            Cursor.lockState = CursorLockMode.Confined;
            SceneManager.LoadScene("DeathScreen");
        }
    }
    /// <summary>
    /// Звуки шагов
    /// </summary>
    void HandleFootsteps()
    {
        if (footstepSource == null || footstepClips == null || footstepClips.Length == 0)
            return;

        float moveX = Input.GetAxis("Horizontal");
        float moveZ = Input.GetAxis("Vertical");
        bool isMoving = (Mathf.Abs(moveX) > 0.1f || Mathf.Abs(moveZ) > 0.1f);
        bool isGrounded = Physics.Raycast(transform.position, Vector3.down, 1.1f);

        if (!isMoving || !isGrounded || isProggresing || isSubmitting)
        {
            stepTimer = 0f;
            return;
        }

        stepTimer -= Time.deltaTime;
        if (stepTimer <= 0f)
        {
            stepTimer = (runMultiplate > 1f) ? stepIntervalRun : stepInterval;
            AudioClip clip = footstepClips[UnityEngine.Random.Range(0, footstepClips.Length)];
            footstepSource.pitch = UnityEngine.Random.Range(0.9f, 1.1f);
            footstepSource.PlayOneShot(clip);
        }
    }
    bool IsGrounded()
    {
        // луч из центра вниз, игнорируем триггеры и себя
        return Physics.Raycast(transform.position, Vector3.down, groundCheckDistance,
                               groundMask, QueryTriggerInteraction.Ignore);
    }
    /// <summary>
    /// Вызывается спавнером при старте новой волны флор.
    /// </summary>
    public void StartNewFloraWave(int newTotal)
    {
        totalFlors = newTotal;
        florsCollected = 0;
        isFloraCollected = false;
        florsBoost = 1f;
        UpdateScoreUI();
    }
}