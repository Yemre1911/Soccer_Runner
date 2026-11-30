
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class GamePauseUI : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button quitButton;

    [Header("UI Panels")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject countdownPanel;
    [SerializeField] private TMP_Text countdownText;

    [Header("Collected UI")]
    [SerializeField] private TMP_Text collectedGoldText;
    [SerializeField] private TMP_Text collectedGemText;

    [Header("Gameplay Input")]
    [SerializeField] private Behaviour[] gameplayInputScripts;

    [Header("Countdown Settings")]
    [SerializeField, Min(1)] private int countdownStart = 4;

    [Header("Pause Open Animation")]
    [SerializeField] private bool enableOpenAnimation = true;

    [SerializeField, Min(0.01f)]
    private float openAnimationDuration = 0.38f;

    [SerializeField, Range(0.1f, 1f)]
    private float startScale = 0.65f;

    [SerializeField, Range(1f, 1.5f)]
    private float overshootScale = 1.12f;

    [SerializeField, Range(0.5f, 1f)]
    private float bounceScale = 0.96f;

    [Header("Settings")]
    [SerializeField] private bool pauseGameAudio = true;
    [SerializeField] private string homeSceneName = "testHome";

    public static bool IsGameplayInputBlocked
    {
        get;
        private set;
    }

    private bool isPaused;
    private bool isResuming;

    private float previousTimeScale = 1f;
    private bool previousAudioPause;
    private bool audioPausedByThisScript;

    private bool[] previousInputStates;

    private Coroutine countdownCoroutine;
    private Coroutine openAnimationCoroutine;

    private Vector3 originalPauseScale = Vector3.one;

    private void Awake()
    {
        IsGameplayInputBlocked = false;

        if (pausePanel != null)
        {
            originalPauseScale =
                pausePanel.transform.localScale;

            pausePanel.SetActive(false);
        }

        if (countdownPanel != null)
            countdownPanel.SetActive(false);

        if (pauseButton != null)
            pauseButton.onClick.AddListener(PauseGame);

        if (continueButton != null)
            continueButton.onClick.AddListener(ResumeGame);

        if (closeButton != null)
            closeButton.onClick.AddListener(ResumeGame);

        if (quitButton != null)
            quitButton.onClick.AddListener(QuitGame);
    }

    // -------------------------
    // PAUSE
    // -------------------------

    public void PauseGame()
    {
        if (isPaused || isResuming)
            return;

        previousTimeScale = Time.timeScale;

        isPaused = true;
        IsGameplayInputBlocked = true;

        DisableGameplayInputs();

        Time.timeScale = 0f;

        if (pausePanel != null)
        {
            pausePanel.SetActive(true);

            PlayPauseOpenAnimation();
        }

        if (countdownPanel != null)
            countdownPanel.SetActive(false);

        if (pauseGameAudio)
        {
            previousAudioPause = AudioListener.pause;
            AudioListener.pause = true;
            audioPausedByThisScript = true;
        }
    }

    // -------------------------
    // PAUSE OPEN ANIMATION
    // -------------------------

    private void PlayPauseOpenAnimation()
    {
        StopPauseOpenAnimation();

        if (pausePanel == null)
            return;

        if (!enableOpenAnimation)
        {
            pausePanel.transform.localScale =
                originalPauseScale;

            return;
        }

        pausePanel.transform.localScale =
            originalPauseScale * startScale;

        openAnimationCoroutine =
            StartCoroutine(PauseOpenAnimationRoutine());
    }

    private IEnumerator PauseOpenAnimationRoutine()
    {
        Transform target = pausePanel.transform;

        float elapsed = 0f;
        float duration = Mathf.Max(
            0.01f,
            openAnimationDuration
        );

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            float scaleMultiplier;

            if (t < 0.60f)
            {
                // İlk büyüme: hızlı başlangıç.
                float p = t / 0.60f;

                p = EaseOutCubic(p);

                scaleMultiplier = Mathf.LerpUnclamped(
                    startScale,
                    overshootScale,
                    p
                );
            }
            else if (t < 0.82f)
            {
                // Hafif küçülme.
                float p = (t - 0.60f) / 0.22f;

                p = SmoothEase(p);

                scaleMultiplier = Mathf.LerpUnclamped(
                    overshootScale,
                    bounceScale,
                    p
                );
            }
            else
            {
                // Son toparlanma.
                float p = (t - 0.82f) / 0.18f;

                p = SmoothEase(p);

                scaleMultiplier = Mathf.LerpUnclamped(
                    bounceScale,
                    1f,
                    p
                );
            }

            target.localScale =
                originalPauseScale * scaleMultiplier;

            yield return null;
        }

        // Animasyon kesin olarak orijinal
        // scale değerinde biter.
        target.localScale = originalPauseScale;

        openAnimationCoroutine = null;
    }

    private float EaseOutCubic(float t)
    {
        t = Mathf.Clamp01(t);

        float inverse = 1f - t;

        return 1f - inverse * inverse * inverse;
    }

    private float SmoothEase(float t)
    {
        t = Mathf.Clamp01(t);

        return t * t * (3f - 2f * t);
    }

    private void StopPauseOpenAnimation()
    {
        if (openAnimationCoroutine != null)
        {
            StopCoroutine(openAnimationCoroutine);
            openAnimationCoroutine = null;
        }

        if (pausePanel != null)
        {
            pausePanel.transform.localScale =
                originalPauseScale;
        }
    }

    // -------------------------
    // RESUME
    // -------------------------

    public void ResumeGame()
    {
        if (!isPaused || isResuming)
            return;

        isResuming = true;

        StopPauseOpenAnimation();

        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (countdownText != null)
            countdownText.text =
                countdownStart.ToString();

        if (countdownPanel != null)
            countdownPanel.SetActive(true);

        countdownCoroutine =
            StartCoroutine(ResumeCountdownRoutine());
    }

    private IEnumerator ResumeCountdownRoutine()
    {
        for (int i = countdownStart; i >= 1; i--)
        {
            if (countdownText != null)
                countdownText.text = i.ToString();

            yield return new WaitForSecondsRealtime(1f);
        }

        // Dokunmaların tamamen bırakılmasını bekle.
        int cleanFrames = 0;

        while (cleanFrames < 2)
        {
            if (IsAnyInputHeld())
                cleanFrames = 0;
            else
                cleanFrames++;

            yield return null;
        }

        countdownCoroutine = null;

        FinishResume();
    }

    private void FinishResume()
    {
        if (countdownPanel != null)
            countdownPanel.SetActive(false);

        RestoreGameplayInputs();

        Time.timeScale = previousTimeScale;

        RestoreAudio();

        isPaused = false;
        isResuming = false;

        IsGameplayInputBlocked = false;
    }

    // -------------------------
    // INPUT DETECTION
    // -------------------------

    private bool IsAnyInputHeld()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.touchCount > 0)
            return true;

        if (Input.anyKey)
            return true;
#endif

#if ENABLE_INPUT_SYSTEM
        if (Touchscreen.current != null)
        {
            var touches = Touchscreen.current.touches;

            for (int i = 0; i < touches.Count; i++)
            {
                if (touches[i].press.isPressed)
                    return true;
            }
        }

        if (Mouse.current != null)
        {
            if (Mouse.current.leftButton.isPressed ||
                Mouse.current.rightButton.isPressed ||
                Mouse.current.middleButton.isPressed)
                return true;
        }

        if (Keyboard.current != null &&
            Keyboard.current.anyKey.isPressed)
        {
            return true;
        }
#endif

        return false;
    }

    private void DisableGameplayInputs()
    {
        if (gameplayInputScripts == null)
            return;

        previousInputStates =
            new bool[gameplayInputScripts.Length];

        for (int i = 0; i < gameplayInputScripts.Length; i++)
        {
            Behaviour component = gameplayInputScripts[i];

            if (component == null || component == this)
                continue;

            previousInputStates[i] = component.enabled;
            component.enabled = false;
        }
    }

    private void RestoreGameplayInputs()
    {
        if (gameplayInputScripts == null ||
            previousInputStates == null)
            return;

        int count = Mathf.Min(
            gameplayInputScripts.Length,
            previousInputStates.Length
        );

        for (int i = 0; i < count; i++)
        {
            Behaviour component = gameplayInputScripts[i];

            if (component == null || component == this)
                continue;

            component.enabled = previousInputStates[i];
        }

        previousInputStates = null;
    }

    // -------------------------
    // QUIT
    // -------------------------

    public void QuitGame()
    {
        if (string.IsNullOrWhiteSpace(homeSceneName))
        {
            Debug.LogError("Home scene name is empty!");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(homeSceneName))
        {
            Debug.LogError(
                "Scene not found: " + homeSceneName
            );
            return;
        }

        if (countdownCoroutine != null)
        {
            StopCoroutine(countdownCoroutine);
            countdownCoroutine = null;
        }

        StopPauseOpenAnimation();

        RestoreAudio();
        RestoreGameplayInputs();

        isPaused = false;
        isResuming = false;

        IsGameplayInputBlocked = false;

        Time.timeScale = 1f;

        SceneManager.LoadScene(
            homeSceneName,
            LoadSceneMode.Single
        );
    }

    // -------------------------
    // AUDIO
    // -------------------------

    private void RestoreAudio()
    {
        if (!audioPausedByThisScript)
            return;

        AudioListener.pause = previousAudioPause;
        audioPausedByThisScript = false;
    }

    // -------------------------
    // COLLECTED UI
    // -------------------------

    public void SetCollectedGold(int amount)
    {
        if (collectedGoldText != null)
        {
            collectedGoldText.text =
                Mathf.Max(0, amount).ToString();
        }
    }

    public void SetCollectedGem(int amount)
    {
        if (collectedGemText != null)
        {
            collectedGemText.text =
                Mathf.Max(0, amount).ToString();
        }
    }

    // -------------------------
    // CLEANUP
    // -------------------------

    private void OnDestroy()
    {
        if (pauseButton != null)
            pauseButton.onClick.RemoveListener(PauseGame);

        if (continueButton != null)
            continueButton.onClick.RemoveListener(ResumeGame);

        if (closeButton != null)
            closeButton.onClick.RemoveListener(ResumeGame);

        if (quitButton != null)
            quitButton.onClick.RemoveListener(QuitGame);

        StopPauseOpenAnimation();

        if (isPaused)
        {
            Time.timeScale = previousTimeScale;

            RestoreAudio();
            RestoreGameplayInputs();
        }

        IsGameplayInputBlocked = false;
    }
}
