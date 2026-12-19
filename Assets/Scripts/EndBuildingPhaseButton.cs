using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
[RequireComponent(typeof(CanvasGroup))]
public class EndBuildingPhaseButton : MonoBehaviour
{
    [SerializeField] private float showDelay = 2f;

    private Button button;
    private CanvasGroup canvasGroup;
    private Coroutine showCoroutine;

    private void Awake()
    {
        button = GetComponent<Button>();
        canvasGroup = GetComponent<CanvasGroup>();
        button.onClick.AddListener(OnEndPhaseButtonClicked);
    }

    private void OnEnable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged += HandlePhaseChanged;
            HandlePhaseChanged(GameManager.Instance.getGameState() == gameState.Running
                ? GameManager.Instance.getGamePhase()
                : gamePhase.BuildingPhase);
        }
    }

    private void OnDisable()
    {
        StopShowCoroutine();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
        }
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(OnEndPhaseButtonClicked);
        }
    }

    private void OnEndPhaseButtonClicked()
    {
        if (GameManager.Instance == null)
            return;

        if (GameManager.Instance.getGameState() != gameState.Running)
            return;

        GameManager.Instance.StartDefensivePhase();
    }

    private void HandlePhaseChanged(gamePhase currentPhase)
    {
        bool isBuilding = currentPhase == gamePhase.BuildingPhase;
        StopShowCoroutine();

        if (isBuilding)
        {
            SetVisible(false);
            showCoroutine = StartCoroutine(ShowAfterDelay(showDelay));
        }
        else
        {
            SetVisible(false);
        }
    }

    private IEnumerator ShowAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        SetVisible(true);
        showCoroutine = null;
    }

    private void SetVisible(bool visible)
    {
        button.interactable = visible;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.interactable = visible;
            canvasGroup.blocksRaycasts = visible;
        }
    }

    private void StopShowCoroutine()
    {
        if (showCoroutine != null)
        {
            StopCoroutine(showCoroutine);
            showCoroutine = null;
        }
    }
}