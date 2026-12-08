using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public class s_buttons : MonoBehaviour
{
    public string last;
    public float timeToDeath = 10f;
    public TextMeshProUGUI value;
    private GameObject findPlayer;

    public void GoToLevelOneButton() => LoadLevel("LevelOne");
    public void GoToLevelTwoButton() => LoadLevel("LevelTwo");
    public void GoToLevelThreeButton() => LoadLevel("LevelThree");
    public void GoToMainMenuButton() => SceneManager.LoadScene("MainMenu");
    public void GoToLevelMenu() => SceneManager.LoadScene("LevelMenu");
    public void OnApplicationQuit() => Application.Quit();

    private void LoadLevel(string sceneName)
    {
        PlayerPrefs.SetString("LastLevel", sceneName); // Сохраняем!
        PlayerPrefs.Save(); // Записываем на диск
        SceneManager.LoadScene(sceneName);
    }

    public void RestartButton()
    {
        last = PlayerPrefs.GetString("LastLevel", "LevelOne");
        SceneManager.LoadScene(last);
    }

    void Start()
    {
        
        findPlayer = GameObject.FindWithTag("Player");
        if (value != null)
            value.text = Mathf.CeilToInt(timeToDeath).ToString();
    }

    void Update()
    {
        Debug.Log(last);
        if (findPlayer == null) return;

        if (timeToDeath > 0f)
        {
            timeToDeath -= Time.deltaTime;
            if (value != null)
                value.text = Mathf.Max(0, Mathf.CeilToInt(timeToDeath)).ToString();
        }

        if (timeToDeath <= 0f)
        {
            Cursor.lockState = CursorLockMode.Confined;
            SceneManager.LoadScene("DeathScreen");
        }
    }
}