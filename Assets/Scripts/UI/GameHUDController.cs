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

    [Tooltip("Her skor basamağının genişliği. 0.75 = font boyutunun %75'i.")]
    [Range(0.4f, 1.5f)]
    [SerializeField] private float digitWidthEm = 0.55f;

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
            scoreText.richText = true;

            if (useFixedWidthDigits)
            {
                // Skor değişirken font boyutu ve satır sayısı sabit kalsın.
                scoreText.enableAutoSizing = false;
                scoreText.enableWordWrapping = false;

                string width = digitWidthEm.ToString(
                    "0.###", CultureInfo.InvariantCulture
                );

                _scorePrefix = "<mspace=" + width + "em>";
                _scoreSuffix = "</mspace>";

                scoreText.OnPreRenderText += AlignScoreDigits;
            }
        }

        RefreshAll();
    }

    private void OnDestroy()
    {
        if (scoreText)
            scoreText.OnPreRenderText -= AlignScoreDigits;
    }

    private void AlignScoreDigits(TMP_TextInfo textInfo)
    {
        int count = textInfo.characterCount;
        if (count == 0)
            return;

        Rect rect = scoreText.rectTransform.rect;
        Vector4 margin = scoreText.margin;

        float left = rect.xMin + margin.x;
        float right = rect.xMax - margin.z;
        float cellWidth = scoreText.fontSize * digitWidthEm;
        float rowWidth = count * cellWidth;
        float startX = left;

        // Sabit hücre dizisini Inspector'daki hizaya yerleştir.
        switch (scoreText.horizontalAlignment)
        {
            case HorizontalAlignmentOptions.Center:
            case HorizontalAlignmentOptions.Geometry:
                startX = (left + right - rowWidth) * 0.5f;
                break;

            case HorizontalAlignmentOptions.Right:
                startX = right - rowWidth;
                break;

            case HorizontalAlignmentOptions.Flush:
                if (count > 1 && right - left > rowWidth)
                    cellWidth += (right - left - rowWidth) / (count - 1);
                break;
        }

        float firstCenterX = startX + scoreText.fontSize * digitWidthEm * 0.5f;

        for (int i = 0; i < count; i++)
        {
            TMP_CharacterInfo digit = textInfo.characterInfo[i];

            if (!digit.isVisible || digit.character < '0' || digit.character > '9')
                continue;

            Vector3[] vertices =
                textInfo.meshInfo[digit.materialReferenceIndex].vertices;

            int v = digit.vertexIndex;

            // Dört köşenin merkezi, italik/eğik rakamlarda da kullanılabilir.
            float currentCenterX = (
                vertices[v].x +
                vertices[v + 1].x +
                vertices[v + 2].x +
                vertices[v + 3].x
            ) * 0.25f;

            float targetCenterX = firstCenterX + i * cellWidth;
            float offsetX = targetCenterX - currentCenterX;

            for (int corner = 0; corner < 4; corner++)
                vertices[v + corner].x += offsetX;
        }
    }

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

    public void SetScoreFromOwner(int score, RunScoreController owner)
    {
        if (!owner || _scoreOwner != owner)
            return;

        int nextScore = Mathf.Max(0, score);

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
        if (!owner || _scoreOwner != owner)
            return;

        AssignScore(0);
        _warnedLegacyWrite = false;
    }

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

    private void AssignScore(int value)
    {
        if (_score == value && IsScoreDisplayCorrect)
            return;

        _score = value;
        RefreshScoreText();
    }

    private void RefreshScoreText()
    {
        string digits = _score.ToString("D7", CultureInfo.InvariantCulture);
        _expectedScoreText = _scorePrefix + digits + _scoreSuffix;

        if (scoreText)
            scoreText.text = _expectedScoreText;
    }

    public void EnsureOwnedScoreDisplay(RunScoreController owner)
    {
        if (!owner || _scoreOwner != owner)
            return;

        if (scoreText && !IsScoreDisplayCorrect)
            scoreText.text = _expectedScoreText;
    }

    public void SetDifficulty(Difficulty difficulty)
    {
        if (difficultyText)
            difficultyText.text = difficulty.ToString();
    }

    public void SetSprintActive(bool active)
    {
        if (_sprintColorActive == active)
            return;

        _sprintColorActive = active;
        RefreshScoreColor();
    }

    private void RefreshScoreColor()
    {
        if (scoreText)
        {
            scoreText.color = _sprintColorActive
                ? sprintScoreColor
                : _normalScoreColor;
        }
    }

    public void SetGold(int gold)
    {
        _gold = Mathf.Max(0, gold);

        if (goldText)
            goldText.text = _gold.ToString();
    }

    public void RefreshAll()
    {
        RefreshScoreText();
        RefreshScoreColor();

        if (goldText)
            goldText.text = _gold.ToString();
    }
}