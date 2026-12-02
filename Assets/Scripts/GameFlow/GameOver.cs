/*using UnityEngine;
using System;

public class GameOver : MonoBehaviour
{
    public static GameOver Instance { get; private set; }

    [Header("Yönetilen Objeler")]
    [SerializeField] private BallController activeBall; // Sahnedeki topu buraya sürükle

    [Header("Gecikme")]
    [SerializeField] private float stopWorldDelay = 1.5f; // 1 saniye

    public event Action OnGameLost;


    public bool IsGameOver { get; private set; }

    private Coroutine _gameOverRoutine;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void TriggerGameOver()
    {
        if (IsGameOver) return;
        IsGameOver = true;

        Debug.Log("Game Over State Started");
        Debug.Log("timeScale: " + Time.timeScale);
        // 3. Abonelere Haber Ver
        OnGameLost?.Invoke();
        // Tek sefer çalışsın diye
        if (_gameOverRoutine != null) StopCoroutine(_gameOverRoutine);
        _gameOverRoutine = StartCoroutine(GameOverFlow());
    }

    private System.Collections.IEnumerator GameOverFlow()
    {
        // 1 saniye bekle (Time.timeScale 0 değilse normal akar)
        yield return new WaitForSeconds(stopWorldDelay);

        // 1. Dünya Hızını Durdur
        if (GameManager.Instance != null)
            GameManager.Instance.SetSpeedMultiplier(0f);

        // 2. Topu Yok Et
        if (activeBall != null)
            Destroy(activeBall.gameObject);


    }
}
*/
using System;
using System.Collections;
using UnityEngine;

public class GameOver : MonoBehaviour
{
    public static GameOver Instance { get; private set; }

    [Header("Yönetilen Objeler")]
    [SerializeField] private BallController activeBall;
    [SerializeField] private BoosterController boosterController;
    [SerializeField] private GameplayUIExitController gameplayUIExitController;
    [SerializeField] private Camera gameplayCamera;

    [Header("Gecikme")]
    [SerializeField, Min(0f)] private float stopWorldDelay = 1.5f;

    public event Action OnGameLost;

    public bool IsGameOver { get; private set; }
    public float OpponentExitWorldSpeed { get; private set; }
    public Camera GameplayCamera => gameplayCamera;

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public void TriggerGameOver()
    {
        if (IsGameOver)
            return;

        IsGameOver = true;

        GameManager manager = GameManager.Instance;
        if (manager)
            OpponentExitWorldSpeed = manager.CurrentSpeed;

        if (!gameplayCamera)
            gameplayCamera = Camera.main;

        if (ItemPooler.Instance)
            ItemPooler.Instance.ClearForShot();

        if (boosterController)
            boosterController.EndAllBoostersForShot();

        if (gameplayUIExitController)
            gameplayUIExitController.HideGameplayUI();

        OnGameLost?.Invoke();
        StartCoroutine(StopWorldAfterDelay());
    }

    private IEnumerator StopWorldAfterDelay()
    {
        if (stopWorldDelay > 0f)
            yield return new WaitForSeconds(stopWorldDelay);

        if (GameManager.Instance)
            GameManager.Instance.SetSpeedMultiplier(0f);

        if (activeBall)
            Destroy(activeBall.gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}