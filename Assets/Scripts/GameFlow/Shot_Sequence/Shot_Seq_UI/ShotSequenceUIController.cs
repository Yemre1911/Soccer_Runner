using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Attach to an always-active GameObject, not to a UI root that this script hides.
public class ShotSequenceUIController : MonoBehaviour
{
    [Header("Controllers")]
    [SerializeField] private ShotTimeController shotTimeController;
    [SerializeField] private ShotSequenceController shotSequenceController;

    [Header("UI References")]
    [SerializeField] private RectTransform countdownUI;
    [SerializeField] private TMP_Text countdownText;
    [SerializeField] private Image countdownFill;
    [SerializeField] private Image countdownExtraImage;
    [SerializeField] private Image countdownThirdImage;
    [SerializeField] private GameObject swipeHintUI;
    [SerializeField] private CanvasGroup vignetteGroup;

    [Header("Animation")]
    [Min(0f)] [SerializeField] private float countdownSlideSeconds = 0.25f;
    [Min(0f)] [SerializeField] private float vignetteFadeSeconds = 0.35f;
    [Min(0f)] [SerializeField] private float offscreenMargin = 40f;
    [SerializeField] private Color fullTimeColor = new Color(0.65f, 1f, 0.55f, 1f);
    [SerializeField] private Color noTimeColor = new Color(1f, 0.26f, 0.28f, 1f);

    [Header("Countdown Text")]
    [Range(0.4f, 1.2f)]
    [SerializeField] private float characterSpacingEm = 0.7f;

    private Vector2 _countdownFinalPosition;
    private Coroutine _introRoutine;
    private bool _hintVisible;
    private bool _uiVisible;
    private float _countdownDuration;

    private void Awake()
    {
        if (!shotTimeController)
            shotTimeController = FindFirstObjectByType<ShotTimeController>();

        if (!shotSequenceController)
            shotSequenceController = FindFirstObjectByType<ShotSequenceController>();

        if (countdownUI)
            _countdownFinalPosition = countdownUI.anchoredPosition;

        if (vignetteGroup)
        {
            vignetteGroup.interactable = false;
            vignetteGroup.blocksRaycasts = false;
        }

        // Prevent TMP Auto Size from changing the text size as digits change.
        if (countdownText)
        {
            countdownText.enableAutoSizing = false;
            countdownText.richText = true;
        }

        HideAll();
    }

    private void OnEnable()
    {
        if (shotTimeController)
        {
            // NOT OnSlowmoStarted: that event fires at the START of the slowdown transition.
            shotTimeController.OnReachedStableSlowmo += ShowAll;
            shotTimeController.OnCountdownValueChanged += UpdateCountdown;
        }

        if (shotSequenceController)
        {
            shotSequenceController.OnShotCommitted += HideAll;
            shotSequenceController.OnRetryRequested += HideAll;
        }
    }

    private void OnDisable()
    {
        if (shotTimeController)
        {
            shotTimeController.OnReachedStableSlowmo -= ShowAll;
            shotTimeController.OnCountdownValueChanged -= UpdateCountdown;
        }

        if (shotSequenceController)
        {
            shotSequenceController.OnShotCommitted -= HideAll;
            shotSequenceController.OnRetryRequested -= HideAll;
        }

        HideAll();
    }

    private void Update()
    {
        if (!_hintVisible)
            return;

        // Hide when the user FIRST touches the screen, not when the swipe ends.
        bool pressed = Input.GetMouseButtonDown(0);

        for (int i = 0; i < Input.touchCount && !pressed; i++)
            pressed = Input.GetTouch(i).phase == TouchPhase.Began;

        if (pressed)
        {
            _hintVisible = false;
            if (swipeHintUI)
                swipeHintUI.SetActive(false);
        }
    }

    private void ShowAll()
    {
        HideAll();

        _uiVisible = true;
        _countdownDuration = shotTimeController
            ? Mathf.Max(0f, shotTimeController.CountdownDuration)
            : 0f;

        // Show the starting value (e.g., 3.00), never an initial 0.00.
        UpdateCountdown(_countdownDuration);

        if (swipeHintUI)
        {
            swipeHintUI.SetActive(true);
            _hintVisible = true;
        }

        if (countdownUI)
            countdownUI.gameObject.SetActive(true);

        if (vignetteGroup)
        {
            vignetteGroup.gameObject.SetActive(true);
            vignetteGroup.alpha = 0f;
        }

        Canvas.ForceUpdateCanvases();
        Vector2 startPosition = GetCountdownOffscreenPosition();

        if (countdownUI)
            countdownUI.anchoredPosition = startPosition;

        _introRoutine = StartCoroutine(PlayIntro(startPosition));
    }

    private void UpdateCountdown(float remaining)
    {
        if (!_uiVisible)
            return;

        remaining = Mathf.Clamp(remaining, 0f, _countdownDuration);
        float progress = _countdownDuration > 0f
            ? remaining / _countdownDuration
            : 0f;

        SetProgress(progress);

        if (countdownText)
        {
            // Constant 4 visible characters (3.00, 2.99 ... 0.00), no leading zero.
            // Rounding UP avoids skipping a displayed 3.00 due to a small frame delta.
            float displaySeconds = Mathf.Ceil(remaining * 100f) / 100f;
            string digits = displaySeconds.ToString("0.00", CultureInfo.InvariantCulture);
            string spacing = characterSpacingEm.ToString("0.##", CultureInfo.InvariantCulture);
            countdownText.text = "<mspace=" + spacing + "em>" + digits + "</mspace>";
        }
    }

    private void SetProgress(float progress)
    {
        Color color = Color.Lerp(noTimeColor, fullTimeColor, Mathf.Clamp01(progress));

        if (countdownFill)
        {
            countdownFill.fillAmount = progress;
            countdownFill.color = color;
        }

        if (countdownExtraImage)
            countdownExtraImage.color = color;

        if (countdownThirdImage)
            countdownThirdImage.color = color;
    }

    private Vector2 GetCountdownOffscreenPosition()
    {
        if (!countdownUI)
            return Vector2.zero;

        Canvas canvas = countdownUI.GetComponentInParent<Canvas>();
        RectTransform parent = countdownUI.parent as RectTransform;
        RectTransform canvasRect = canvas
            ? canvas.rootCanvas.transform as RectTransform
            : null;

        if (!parent || !canvasRect)
            return _countdownFinalPosition + Vector2.up * 1200f;

        Vector3[] canvasCorners = new Vector3[4];
        Vector3[] uiCorners = new Vector3[4];
        canvasRect.GetWorldCorners(canvasCorners);
        countdownUI.GetWorldCorners(uiCorners);

        float top = float.NegativeInfinity;
        float bottom = float.PositiveInfinity;

        foreach (Vector3 corner in canvasCorners)
            top = Mathf.Max(top, parent.InverseTransformPoint(corner).y);

        foreach (Vector3 corner in uiCorners)
            bottom = Mathf.Min(bottom, parent.InverseTransformPoint(corner).y);

        return _countdownFinalPosition +
               Vector2.up * Mathf.Max(0f, top - bottom + offscreenMargin);
    }

    private IEnumerator PlayIntro(Vector2 startPosition)
    {
        float elapsed = 0f;
        float duration = Mathf.Max(countdownSlideSeconds, vignetteFadeSeconds);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float slide = countdownSlideSeconds <= 0f
                ? 1f
                : Mathf.Clamp01(elapsed / countdownSlideSeconds);

            float fade = vignetteFadeSeconds <= 0f
                ? 1f
                : Mathf.Clamp01(elapsed / vignetteFadeSeconds);

            slide = slide * slide * (3f - 2f * slide);
            fade = fade * fade * (3f - 2f * fade);

            if (countdownUI)
                countdownUI.anchoredPosition = Vector2.LerpUnclamped(
                    startPosition, _countdownFinalPosition, slide);

            if (vignetteGroup)
                vignetteGroup.alpha = fade;

            yield return null;
        }

        if (countdownUI)
            countdownUI.anchoredPosition = _countdownFinalPosition;

        if (vignetteGroup)
            vignetteGroup.alpha = 1f;

        _introRoutine = null;
    }

    private void HideAll()
    {
        if (_introRoutine != null)
        {
            StopCoroutine(_introRoutine);
            _introRoutine = null;
        }

        _uiVisible = false;
        _hintVisible = false;

        if (swipeHintUI)
            swipeHintUI.SetActive(false);

        if (countdownUI)
        {
            countdownUI.anchoredPosition = _countdownFinalPosition;
            countdownUI.gameObject.SetActive(false);
        }

        if (vignetteGroup)
        {
            vignetteGroup.alpha = 0f;
            vignetteGroup.gameObject.SetActive(false);
        }
    }
}
