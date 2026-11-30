using System;
using System.Collections;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class s_playerController : MonoBehaviour
{
    public Animator playerAnimator;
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
    public Material playerMaterial;
    public LayerMask groundMask = ~0;

    [Header("Звук шагов")]
    public AudioSource footstepSource;
    public AudioClip[] footstepClips;
    public float stepInterval = 0.5f;
    public float stepIntervalRun = 0.32f;
    private float stepTimer = 0f;



    void Start()
    {
        rb = GetComponent<Rigidbody>();
        playerAnimator = GetComponentInChildren<Animator>();
        renderer = GetComponent<Renderer>();

        progressBar?.gameObject.SetActive(false);
        collectMessage?.gameObject.SetActive(false);
        submitMessage?.gameObject.SetActive(false);
        submitProgressBar?.gameObject.SetActive(false);
        messageFromBase?.gameObject.SetActive(false);

        currentBase = GameObject.FindWithTag("Base");

        GameObject[] flors = GameObject.FindGameObjectsWithTag("SwampFlora");
        totalFlors = flors != null ? flors.Length : 0;

        UpdateScoreUI();
        currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
    }

    void FixedUpdate()
    {
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        Vector3 moveInput = (transform.forward * z + transform.right * x).normalized;
        rb.MovePosition(rb.position + moveInput *
            speed * Time.fixedDeltaTime *
            runMultiplate * florsBoost);
        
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
        if (hitSomething && hit.collider.CompareTag("SwampFlora") && !isFloraCollected)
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
            rb.AddForce(Vector3.up * jumpVelocity, ForceMode.Impulse);
            if (playerAnimator != null)
            {
                playerAnimator.SetTrigger("Jump");
            }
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
        if (playerAnimator != null)
        {
            bool isMoving = (Input.GetAxisRaw("Horizontal") != 0f || Input.GetAxisRaw("Vertical") != 0f);
            playerAnimator.SetBool("isRunning", isMoving && IsGrounded());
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
        florsBoost = 1.5f;
        messageFromBase?.gameObject.SetActive(true);

        if (renderer != null)
            renderer.material.color = Color.white;

        if (currentFlora != null)
        {
            //отключаем свет у флоры
            Light[] lights = currentFlora.GetComponentsInChildren<Light>(true);
            foreach (var l in lights)
                l.enabled = false;

            //меняем тег, чтобы луч её больше не ловил
            currentFlora.tag = "CollectedFlora";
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
        if (renderer != null && playerMaterial != null)
        {
            renderer.material = playerMaterial;
        }
        florsCollected++; //увеличиваем счётчик
        Invoke(nameof(UpdateScoreUI), 0.01f); //обновляем UI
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