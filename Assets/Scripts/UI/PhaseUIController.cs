using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class PhaseUIController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SessionDirector sessionDirector;
    [SerializeField] private ShotSequenceController shotSequenceController;
    [SerializeField] private PlayerInput playerInput;

    [Header("Countdown Images")]
    [SerializeField] private RectTransform threeImage;
    [SerializeField] private RectTransform twoImage;
    [SerializeField] private RectTransform oneImage;
    [SerializeField] private RectTransform goImage;

    [Header("Announcement Images")]
    [SerializeField] private RectTransform secondWaveImage;
    [SerializeField] private RectTransform goOnImage;
    [SerializeField] private RectTransform incomingImage;
    [SerializeField] private RectTransform finishItImage;

    [Header("Delays")]
    [SerializeField, Min(0f)] private float introDelay = 0f;
    [SerializeField, Min(0f)] private float waveDelay = 0.15f;
    [SerializeField, Min(0f)] private float finishDelay = 0f;

    [Header("Animation")]
    [SerializeField, Min(0.01f)] private float scaleUpDuration = 0.17f;
    [SerializeField, Min(0.01f)] private float scaleDownDuration = 0.14f;
    [SerializeField, Min(0.01f)] private float countdownHoldDuration = 0.34f;
    [SerializeField, Min(0.01f)] private float announcementHoldDuration = 0.70f;
    [SerializeField, Min(0f)] private float rightDrift = 12f;

    private RectTransform _visibleImage;
    private Vector3 _originalScale;
    private Vector2 _originalPosition;

    private Coroutine _announcementRoutine;
    private GameOver _gameOver;
    private bool _normalRunStarted;
    private bool _introPlaying;
    private bool _inputLocked;
    private bool _releaseInputWhenClear;

    private void Awake()
    {
        if (!sessionDirector)
            sessionDirector = FindFirstObjectByType<SessionDirector>();

        if (!shotSequenceController)
            shotSequenceController = FindFirstObjectByType<ShotSequenceController>();

        if (!playerInput)
            playerInput = FindFirstObjectByType<PlayerInput>();

        RectTransform[] images =
        {
            threeImage, twoImage, oneImage, goImage,
            secondWaveImage, goOnImage, incomingImage, finishItImage
        };

        foreach (RectTransform image in images)
        {
            if (image)
                image.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (sessionDirector)
        {
            sessionDirector.OnPhaseChanged += HandlePhaseChanged;
            sessionDirector.OnWaveStarted += HandleWaveStarted;
        }

        if (shotSequenceController)
            shotSequenceController.OnShotSequenceStarting += HandleShotStarting;
    }

    private void OnDisable()
    {
        if (sessionDirector)
        {
            sessionDirector.OnPhaseChanged -= HandlePhaseChanged;
            sessionDirector.OnWaveStarted -= HandleWaveStarted;
        }

        if (shotSequenceController)
            shotSequenceController.OnShotSequenceStarting -= HandleShotStarting;

        if (_gameOver)
            _gameOver.OnGameLost -= HandleGameLost;

        _gameOver = null;
        _normalRunStarted = false;

        StopPresentation();
        ReleaseInput();
    }

    private void LateUpdate()
    {
        if (!_releaseInputWhenClear || Time.timeScale <= 0f)
            return;

        // PlayerInput, parmağın kalktığı frame'i de kilitli geçirir.
        if (Input.touchCount > 0 || Input.GetMouseButton(0) || Input.GetMouseButtonUp(0))
            return;

        ReleaseInput();
    }

    private void HandlePhaseChanged(SessionDirector.Phase phase)
    {
        if (phase != SessionDirector.Phase.Starting)
            return;

        StopPresentation();
        _normalRunStarted = true;
        _introPlaying = true;
        _releaseInputWhenClear = false;

        if (!_gameOver && GameOver.Instance != null)
        {
            _gameOver = GameOver.Instance;
            _gameOver.OnGameLost += HandleGameLost;
        }

        if (playerInput)
        {
            playerInput.SetActionInputEnabled(false);
            _inputLocked = true;
        }

        StartCoroutine(PlayIntro());
    }

    private void HandleWaveStarted(int waveIndex, int totalWaves)
    {
        if (!_normalRunStarted || (waveIndex != 2 && waveIndex != 3))
            return;

        Difficulty difficulty = sessionDirector.Difficulty;
        RectTransform image;

        if (waveIndex == 2)
            image = difficulty == Difficulty.Hard ? incomingImage : secondWaveImage;
        else
            image = difficulty == Difficulty.Medium ? incomingImage : goOnImage;

        if (_announcementRoutine != null)
            StopCoroutine(_announcementRoutine);

        if (!_introPlaying)
            HideVisibleImage();

        _announcementRoutine = StartCoroutine(PlayAnnouncement(image, waveIndex, waveDelay));
    }

    private void HandleShotStarting()
    {
        if (!_normalRunStarted)
            return;

        _normalRunStarted = false;
        _releaseInputWhenClear = false;
        _inputLocked = false;

        StopPresentation();
        _announcementRoutine = StartCoroutine(PlayAnnouncement(finishItImage, 0, finishDelay));
    }

    private void HandleGameLost()
    {
        _normalRunStarted = false;
        _releaseInputWhenClear = false;
        _inputLocked = false;
        StopPresentation();
    }

    private IEnumerator PlayIntro()
    {
        if (introDelay > 0f)
            yield return new WaitForSeconds(introDelay);

        yield return PlayImage(threeImage, countdownHoldDuration, false);
        yield return PlayImage(twoImage, countdownHoldDuration, false);
        yield return PlayImage(oneImage, countdownHoldDuration, false);

        _releaseInputWhenClear = _inputLocked;
        yield return PlayImage(goImage, countdownHoldDuration, false);

        _introPlaying = false;
    }

    private IEnumerator PlayAnnouncement(RectTransform image, int waveIndex, float delay)
    {
        if (!image)
            yield break;

        bool isShotAnnouncement = waveIndex == 0;

        for (float remaining = delay; remaining > 0f; remaining -= GetDeltaTime(isShotAnnouncement))
            yield return null;

        while (_introPlaying)
            yield return null;

        if (!isShotAnnouncement &&
            (sessionDirector.CurrentPhase != SessionDirector.Phase.Wave ||
             sessionDirector.CurrentWaveIndex != waveIndex))
        {
            yield break;
        }

        yield return PlayImage(image, announcementHoldDuration, isShotAnnouncement);
    }

    private IEnumerator PlayImage(RectTransform image, float holdDuration, bool useUnscaledTime)
    {
        if (!image)
            yield break;

        float enter = Mathf.Max(0.01f, scaleUpDuration);
        float hold = Mathf.Max(0.01f, holdDuration);
        float exit = Mathf.Max(0.01f, scaleDownDuration);
        float exitStart = enter + hold;
        float duration = exitStart + exit;

        _visibleImage = image;
        _originalScale = image.localScale;
        _originalPosition = image.anchoredPosition;

        image.localScale = Vector3.zero;
        image.gameObject.SetActive(true);

        for (float elapsed = 0f; elapsed < duration; elapsed += GetDeltaTime(useUnscaledTime))
        {
            float scale = 1f;
            float offset = 0f;

            if (elapsed < enter)
            {
                scale = EaseOutBack(elapsed / enter);
            }
            else if (elapsed < exitStart)
            {
                offset = Mathf.SmoothStep(0f, rightDrift, (elapsed - enter) / hold);
            }
            else
            {
                offset = rightDrift;
                scale = EaseOutBack(1f - (elapsed - exitStart) / exit);
            }

            image.localScale = _originalScale * scale;
            image.anchoredPosition = _originalPosition + Vector2.right * offset;

            yield return null;
        }

        HideVisibleImage();
    }

    private void StopPresentation()
    {
        StopAllCoroutines();
        _announcementRoutine = null;
        _introPlaying = false;
        HideVisibleImage();
    }

    private void HideVisibleImage()
    {
        if (!_visibleImage)
            return;

        _visibleImage.gameObject.SetActive(false);
        _visibleImage.localScale = _originalScale;
        _visibleImage.anchoredPosition = _originalPosition;
        _visibleImage = null;
    }

    private void ReleaseInput()
    {
        if (_inputLocked && playerInput)
            playerInput.SetActionInputEnabled(true);

        _inputLocked = false;
        _releaseInputWhenClear = false;
    }

    private static float GetDeltaTime(bool useUnscaledTime)
    {
        if (Time.timeScale <= 0f)
            return 0f;

        return useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
    }

    private static float EaseOutBack(float progress)
    {
        const float overshoot = 1.70158f;
        float t = progress - 1f;
        return 1f + (overshoot + 1f) * t * t * t + overshoot * t * t;
    }
}