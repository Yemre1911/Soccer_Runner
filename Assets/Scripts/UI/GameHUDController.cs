/*using TMPro;
using UnityEngine;

public class GameHUDController : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text difficultyText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text goldText;

    [Header("Score Appearance")]
    [SerializeField] private Color sprintScoreColor =
        new Color(0.65f, 1f, 0.55f, 1f);

    private int _score;
    private int _gold;

    private Color _normalScoreColor;
    private bool _sprintColorActive;

    private void Awake()
    {
        if (scoreText)
            _normalScoreColor = scoreText.color;

        RefreshAll();
    }

    public void SetDifficulty(Difficulty difficulty)
    {
        if (difficultyText)
            difficultyText.text = $"{difficulty}";
    }

    // ===========================================
    // SCORE
    // ===========================================

    public void SetScore(int score)
    {
        _score = Mathf.Max(0, score);
        RefreshScoreText();
    }

    private void RefreshScoreText()
    {
        if (!scoreText)
            return;

        // En az 7 basamak:
        // 0000000, 0000001, 0000125...
        // 7 basamagi asarsa sayi kesilmez.
        scoreText.text = _score.ToString("D7");
    }

    public void SetSprintActive(bool active)
    {
        if (_sprintColorActive == active)
            return;

        _sprintColorActive = active;

        if (scoreText)
        {
            scoreText.color = active
                ? sprintScoreColor
                : _normalScoreColor;
        }
    }

    // ===========================================
    // GOLD
    // ===========================================

    public void SetGold(int gold)
    {
        _gold = Mathf.Max(0, gold);

        if (goldText)
            goldText.text = _gold.ToString();
    }

    // ===========================================
    // REFRESH
    // ===========================================

    public void RefreshAll()
    {
        RefreshScoreText();

        if (goldText)
            goldText.text = _gold.ToString();

        if (scoreText)
        {
            scoreText.color = _sprintColorActive
                ? sprintScoreColor
                : _normalScoreColor;
        }
    }
}
*/


using System.Globalization;
using TMPro;
using UnityEngine;

public class GameHUDController : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text difficultyText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text goldText;

    [Header("Score Appearance")]
    [SerializeField] private Color sprintScoreColor =
        new Color(0.65f, 1f, 0.55f, 1f);

    [Header("Score Digits")]
    [SerializeField] private bool useFixedWidthDigits = true;

    [Tooltip("Rakamlarin sabit genisligi. 0.75 = font boyutunun %75'i.")]
    [Range(0.4f, 1.5f)]
    [SerializeField] private float digitWidthEm = 0.75f;

    [Header("Diagnostics")]
    [SerializeField] private bool logScoreDecreases = true;
    [SerializeField] private bool logIgnoredScoreWrites = true;

    private int _score;
    private int _gold;

    private Color _normalScoreColor;
    private bool _sprintColorActive;

    private string _scorePrefix = "";
    private string _scoreSuffix = "";
    private string _expectedScoreText = "0000000";

    private RunScoreController _scoreOwner;
    private bool _warnedLegacyWrite;

    public int CurrentScore => _score;

    public string DisplayedScoreText =>
        scoreText ? scoreText.text : string.Empty;

    public bool IsScoreDisplayCorrect =>
        !scoreText || scoreText.text == _expectedScoreText;

    private void Awake()
    {
        if (scoreText)
        {
            _normalScoreColor = scoreText.color;

            // mspace etiketinin calismasi icin gerekli.
            scoreText.richText = true;
        }

        BuildScoreFormatting();
        RefreshAll();
    }

    private void BuildScoreFormatting()
    {
        if (useFixedWidthDigits)
        {
            string width = digitWidthEm.ToString(
                "0.###",
                CultureInfo.InvariantCulture
            );

            _scorePrefix = "<mspace=" + width + "em>";
            _scoreSuffix = "</mspace>";
        }
        else
        {
            _scorePrefix = "";
            _scoreSuffix = "";
        }
    }

    // =====================================================
    // SCORE OWNERSHIP
    // =====================================================

    public bool RegisterScoreOwner(RunScoreController owner)
    {
        if (!owner)
            return false;

        if (_scoreOwner && _scoreOwner != owner)
        {
            Debug.LogError(
                "[GameHUDController] Multiple score controllers!",
                this
            );

            return false;
        }

        _scoreOwner = owner;
        return true;
    }

    public void UnregisterScoreOwner(RunScoreController owner)
    {
        if (_scoreOwner == owner)
            _scoreOwner = null;
    }

    // =====================================================
    // MANAGED SCORE
    // =====================================================

    public void SetScoreFromOwner(
        int score,
        RunScoreController owner)
    {
        if (_scoreOwner != owner || !owner)
            return;

        int nextScore = Mathf.Max(0, score);

        // Normal kosuda skor geriye gitmez.
        if (nextScore < _score)
        {
            if (logScoreDecreases)
            {
                Debug.LogWarning(
                    "[GameHUDController] Score decrease rejected. " +
                    $"Current={_score}, Incoming={nextScore}",
                    this
                );
            }

            return;
        }

        AssignScore(nextScore);
    }

    public void ResetScoreFromOwner(RunScoreController owner)
    {
        if (_scoreOwner != owner || !owner)
            return;

        AssignScore(0);
        _warnedLegacyWrite = false;
    }

    // =====================================================
    // LEGACY API
    // =====================================================

    // Eski scriptlerle API uyumlulugu korunuyor.
    // Aktif RunScoreController varsa ikinci bir
    // script skorun gorunumunu bozamaz.
    public void SetScore(int score)
    {
        if (_scoreOwner)
        {
            if (logIgnoredScoreWrites && !_warnedLegacyWrite)
            {
                _warnedLegacyWrite = true;

                Debug.LogWarning(
                    "[GameHUDController] External SetScore ignored.\n" +
                    StackTraceUtility.ExtractStackTrace(),
                    this
                );
            }

            return;
        }

        int nextScore = Mathf.Max(0, score);

        if (nextScore < _score)
        {
            if (logScoreDecreases)
            {
                Debug.LogWarning(
                    "[GameHUDController] Legacy score decrease rejected.",
                    this
                );
            }

            return;
        }

        AssignScore(nextScore);
    }

    // =====================================================
    // SCORE RENDERING
    // =====================================================

    private void AssignScore(int value)
    {
        if (_score == value && IsScoreDisplayCorrect)
            return;

        _score = value;
        RefreshScoreText();
    }

    private void RefreshScoreText()
    {
        string digits = _score.ToString("D7");

        // Ornek:
        // <mspace=0.75em>0000954</mspace>
        //
        // TMP her rakami ayni genislikte yerlestirir.
        _expectedScoreText =
            _scorePrefix + digits + _scoreSuffix;

        if (scoreText)
            scoreText.text = _expectedScoreText;
    }

    // Baska bir script TMP.text'i dogrudan
    // degistirirse, mevcut skoru geri yazar.
    public void EnsureOwnedScoreDisplay(RunScoreController owner)
    {
        if (!owner || _scoreOwner != owner)
            return;

        if (scoreText && !IsScoreDisplayCorrect)
            scoreText.text = _expectedScoreText;
    }

    // =====================================================
    // DIFFICULTY
    // =====================================================

    public void SetDifficulty(Difficulty difficulty)
    {
        if (difficultyText)
            difficultyText.text = $"{difficulty}";
    }

    // =====================================================
    // SPRINT
    // =====================================================

    public void SetSprintActive(bool active)
    {
        if (_sprintColorActive == active)
            return;

        _sprintColorActive = active;

        if (scoreText)
        {
            scoreText.color = active
                ? sprintScoreColor
                : _normalScoreColor;
        }
    }

    // =====================================================
    // GOLD
    // =====================================================

    public void SetGold(int gold)
    {
        _gold = Mathf.Max(0, gold);

        if (goldText)
            goldText.text = _gold.ToString();
    }

    // =====================================================
    // REFRESH
    // =====================================================

    public void RefreshAll()
    {
        RefreshScoreText();

        if (goldText)
            goldText.text = _gold.ToString();

        if (scoreText)
        {
            scoreText.color = _sprintColorActive
                ? sprintScoreColor
                : _normalScoreColor;
        }
    }
}
