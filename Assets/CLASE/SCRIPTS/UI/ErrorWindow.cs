using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ErrorWindow : MonoBehaviour
{
    [SerializeField] private GameObject errorPanel;
    [SerializeField] private TMP_Text errorMessageText;

    private bool reloadOnClose;

    void Start()
    {
        errorPanel.SetActive(false);
    }

    public void showError(string message, bool reloadScene)
    {
        errorMessageText.text = message;
        reloadOnClose = reloadScene;
        errorPanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void closeError()
    {
        errorPanel.SetActive(false);
        if (reloadOnClose)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
