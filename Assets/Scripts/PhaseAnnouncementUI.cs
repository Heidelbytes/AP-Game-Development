using System.Collections;
using TMPro;
using UnityEngine;

public class PhaseAnnouncementUI : MonoBehaviour
{
    [Header("UI Reference")]
    [SerializeField] private TextMeshProUGUI announcementText;

    [Header("Single Message Timing")]
    [SerializeField] private float fadeInDuration = 0.25f;
    [SerializeField] private float displayDuration = 1.2f;
    [SerializeField] private float fadeOutDuration = 0.8f;

    [Header("Two-Part Building Phase Timing")]
    [SerializeField] private float betweenMessagesDelay = 0.5f;
    [SerializeField] private float firstPartFadeInDuration = 0.2f;
    [SerializeField] private float firstPartHoldDuration = 1f;
    [SerializeField] private float firstPartFadeOutDuration = 0.4f;
    [SerializeField] private float secondPartFadeInDuration = 0.25f;
    [SerializeField] private float secondPartHoldDuration = 1.3f;
    [SerializeField] private float secondPartFadeOutDuration = 0.8f;

    private Coroutine announcementCoroutine;
    private bool isFirstPhaseEvent = true;

    private void Awake()
    {
        if (announcementText != null)
        {
            SetAlpha(0f);
            announcementText.gameObject.SetActive(false);
        }
    }

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged += HandlePhaseChanged;
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
        }
    }

    private void HandlePhaseChanged(gamePhase newPhase)
    {
        if (isFirstPhaseEvent)
        {
            isFirstPhaseEvent = false;
            if (newPhase == gamePhase.BuildingPhase)
            {
                StartSequence(PlaySingleMessage("Entering Building Phase", fadeInDuration, displayDuration, fadeOutDuration));
                return;
            }
        }

        if (newPhase == gamePhase.DefensivePhase)
        {
            StartSequence(PlaySingleMessage("Enemies are approaching!!", fadeInDuration, displayDuration, fadeOutDuration));
        }
        else if (newPhase == gamePhase.BuildingPhase)
        {
            StartSequence(PlayBuildingPhaseSequence());
        }
    }

    private void StartSequence(IEnumerator routine)
    {
        if (announcementText == null)
            return;

        if (announcementCoroutine != null)
            StopCoroutine(announcementCoroutine);

        announcementCoroutine = StartCoroutine(routine);
    }

    private IEnumerator PlaySingleMessage(string message, float fadeInTime, float holdTime, float fadeOutTime)
    {
        PrepareMessage(message);

        yield return FadeAlphaRoutine(0f, 1f, fadeInTime);

        if (holdTime > 0f)
            yield return new WaitForSeconds(holdTime);

        yield return FadeAlphaRoutine(1f, 0f, fadeOutTime);

        announcementText.gameObject.SetActive(false);
        announcementCoroutine = null;
    }

    private IEnumerator PlayBuildingPhaseSequence()
    {
        PrepareMessage("All enemies have been defeated!");
        yield return FadeAlphaRoutine(0f, 1f, firstPartFadeInDuration);

        if (firstPartHoldDuration > 0f)
            yield return new WaitForSeconds(firstPartHoldDuration);

        yield return FadeAlphaRoutine(1f, 0f, firstPartFadeOutDuration);

        announcementText.gameObject.SetActive(false);

        if (betweenMessagesDelay > 0f)
            yield return new WaitForSeconds(betweenMessagesDelay);

        PrepareMessage("Entering Building Phase");
        yield return FadeAlphaRoutine(0f, 1f, secondPartFadeInDuration);

        if (secondPartHoldDuration > 0f)
            yield return new WaitForSeconds(secondPartHoldDuration);

        yield return FadeAlphaRoutine(1f, 0f, secondPartFadeOutDuration);

        announcementText.gameObject.SetActive(false);
        announcementCoroutine = null;
    }

    private void PrepareMessage(string message)
    {
        announcementText.text = message;
        SetAlpha(0f);
        announcementText.gameObject.SetActive(true);
    }

    private IEnumerator FadeAlphaRoutine(float startAlpha, float endAlpha, float duration)
    {
        if (duration <= 0f)
        {
            SetAlpha(endAlpha);
            yield break;
        }

        SetAlpha(startAlpha);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);
            SetAlpha(Mathf.Lerp(startAlpha, endAlpha, smoothT));
            yield return null;
        }

        SetAlpha(endAlpha);
    }

    private void SetAlpha(float alpha)
    {
        if (announcementText == null)
            return;

        Color color = announcementText.color;
        color.a = alpha;
        announcementText.color = color;
    }
}