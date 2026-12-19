using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class EndingScreenUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject endingScreenPanel;
    [SerializeField] private TextMeshProUGUI lossMessageText;
    [SerializeField] private TextMeshProUGUI finalScoreText;

    [Header("Buttons")]
    [SerializeField] private Button restartGameButton;
    [SerializeField] private Button backToMainMenuButton;

    [Header("Display Settings")]
    [SerializeField] private string lossMessage = "You have lost.";
    [SerializeField] private string scorePrefix = "Final Score: ";

    public bool RestartClicked { get; private set; }
    public bool MainMenuClicked { get; private set; }
    public event System.Action OnRestartGameClicked;
    public event System.Action OnBackToMainMenuClicked;

    private void Awake()
    {
        if (endingScreenPanel == null)
        {
            endingScreenPanel = gameObject;
        }

        if (restartGameButton != null)
        {
            restartGameButton.onClick.AddListener(HandleRestartGameClicked);
        }

        if (backToMainMenuButton != null)
        {
            backToMainMenuButton.onClick.AddListener(HandleBackToMainMenuClicked);
        }

        HideEndingScreen();
    }

    private void OnDestroy()
    {
        if (restartGameButton != null)
        {
            restartGameButton.onClick.RemoveListener(HandleRestartGameClicked);
        }

        if (backToMainMenuButton != null)
        {
            backToMainMenuButton.onClick.RemoveListener(HandleBackToMainMenuClicked);
        }
    }

    public void ShowEndingScreen()
    {
        RestartClicked = false;
        MainMenuClicked = false;

        if (endingScreenPanel != null)
        {
            endingScreenPanel.SetActive(true);
        }

        if (lossMessageText != null)
        {
            lossMessageText.text = lossMessage;
        }

        int score = GameManager.Instance != null ? GameManager.Instance.GetScore() : 0;
        if (finalScoreText != null)
        {
            finalScoreText.text = $"{scorePrefix}{score}";
        }
    }

    public void HideEndingScreen()
    {
        if (endingScreenPanel != null)
        {
            endingScreenPanel.SetActive(false);
        }
    }

    private void HandleRestartGameClicked()
    {
        RestartClicked = true;
        OnRestartGameClicked?.Invoke();
        SceneManager.LoadScene("MainScene");
    }

    private void HandleBackToMainMenuClicked()
    {
        MainMenuClicked = true;
        OnBackToMainMenuClicked?.Invoke();
        SceneManager.LoadScene("StartMenuScene");
    }
}