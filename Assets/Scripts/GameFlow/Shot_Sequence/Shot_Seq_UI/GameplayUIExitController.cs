/*using System;
using System.Collections;
using UnityEngine;

// Attach to an always-active GameObject, not to one of the panels it hides.
public class GameplayUIExitController : MonoBehaviour
{
    public enum ExitDirection
    {
        Up,
        Right,
        Left,
        Down
    }

    [Serializable]
    private class ExitItem
    {
        public RectTransform uiRoot;
        public ExitDirection direction = ExitDirection.Up;
        [Min(0f)] public float duration = 0.35f;
        [Min(0f)] public float delay = 0f;

        // Runtime-only state (not serialized into scene / prefab).
        [NonSerialized] public Vector2 startPosition;
        [NonSerialized] public Vector2 endPosition;
        [NonSerialized] public bool shouldAnimate;
        [NonSerialized] public bool wasIncluded;
    }

    [Header("Shot Sequence")]
    [SerializeField] private ShotSequenceController shotSequenceController;

    [Header("Gameplay UI To Hide")]
    [SerializeField] private ExitItem[] items = new ExitItem[0];

    [Header("Screen Exit")]
    [Min(0f)] [SerializeField] private float offscreenMargin = 40f;

    private Coroutine _exitRoutine;
    private bool _hasCapturedState;

    private void Awake()
    {
        if (!shotSequenceController)
            shotSequenceController = FindFirstObjectByType<ShotSequenceController>();
    }

    private void OnEnable()
    {
        if (!shotSequenceController)
            return;

        shotSequenceController.OnShotSequenceStarting += HideGameplayUI;
        shotSequenceController.OnRetryRequested += RestoreGameplayUI;
    }

    private void OnDisable()
    {
        if (shotSequenceController)
        {
            shotSequenceController.OnShotSequenceStarting -= HideGameplayUI;
            shotSequenceController.OnRetryRequested -= RestoreGameplayUI;
        }

        RestoreGameplayUI();
    }

    private void HideGameplayUI()
    {
        if (_hasCapturedState)
            return;

        Canvas.ForceUpdateCanvases();

        _hasCapturedState = true;
        float totalDuration = 0f;

        foreach (ExitItem item in items)
        {
            if (item == null || !item.uiRoot)
                continue;

            RectTransform rect = item.uiRoot;
            item.shouldAnimate = rect.gameObject.activeInHierarchy;
            item.wasIncluded = item.shouldAnimate;
            if (!item.shouldAnimate)
                continue;

            item.startPosition = rect.anchoredPosition;
            item.endPosition = CalculateOffscreenPosition(rect, item.direction);
            totalDuration = Mathf.Max(totalDuration, item.delay + item.duration);
        }

        _exitRoutine = StartCoroutine(AnimateExit(totalDuration));
    }

    private IEnumerator AnimateExit(float totalDuration)
    {
        float elapsed = 0f;

        while (elapsed < totalDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            UpdateItems(elapsed);
            yield return null;
        }

        UpdateItems(totalDuration);
        _exitRoutine = null;
    }

    private void UpdateItems(float elapsed)
    {
        foreach (ExitItem item in items)
        {
            if (item == null || !item.uiRoot || !item.shouldAnimate)
                continue;

            if (elapsed < item.delay)
                continue;

            float t = item.duration <= 0f
                ? 1f
                : Mathf.Clamp01((elapsed - item.delay) / item.duration);

            // Smooth start and finish. Uses unscaled time to ignore slow motion.
            float easedT = t * t * (3f - 2f * t);
            item.uiRoot.anchoredPosition = Vector2.LerpUnclamped(
                item.startPosition, item.endPosition, easedT);

            if (t >= 1f)
            {
                // Put the RectTransform back before disabling it. Re-enabled UI
                // will be in the exact position it had in the Inspector.
                item.uiRoot.anchoredPosition = item.startPosition;
                item.uiRoot.gameObject.SetActive(false);
                item.shouldAnimate = false;
            }
        }
    }

    private Vector2 CalculateOffscreenPosition(RectTransform rect, ExitDirection direction)
    {
        RectTransform parent = rect.parent as RectTransform;
        Canvas canvas = rect.GetComponentInParent<Canvas>();
        RectTransform canvasRect = canvas
            ? canvas.rootCanvas.transform as RectTransform
            : null;

        if (!parent || !canvasRect)
        {
            // Fallback when the Canvas is not a normal screen-space Canvas.
            Vector2 directionVector = GetDirectionVector(direction);
            return rect.anchoredPosition + directionVector * 1500f;
        }

        Vector3[] screenCorners = new Vector3[4];
        Vector3[] uiCorners = new Vector3[4];
        canvasRect.GetWorldCorners(screenCorners);
        rect.GetWorldCorners(uiCorners);

        float screenMinX = float.PositiveInfinity;
        float screenMaxX = float.NegativeInfinity;
        float screenMinY = float.PositiveInfinity;
        float screenMaxY = float.NegativeInfinity;
        float uiMinX = float.PositiveInfinity;
        float uiMaxX = float.NegativeInfinity;
        float uiMinY = float.PositiveInfinity;
        float uiMaxY = float.NegativeInfinity;

        for (int i = 0; i < 4; i++)
        {
            Vector3 screenPoint = parent.InverseTransformPoint(screenCorners[i]);
            Vector3 uiPoint = parent.InverseTransformPoint(uiCorners[i]);

            screenMinX = Mathf.Min(screenMinX, screenPoint.x);
            screenMaxX = Mathf.Max(screenMaxX, screenPoint.x);
            screenMinY = Mathf.Min(screenMinY, screenPoint.y);
            screenMaxY = Mathf.Max(screenMaxY, screenPoint.y);

            uiMinX = Mathf.Min(uiMinX, uiPoint.x);
            uiMaxX = Mathf.Max(uiMaxX, uiPoint.x);
            uiMinY = Mathf.Min(uiMinY, uiPoint.y);
            uiMaxY = Mathf.Max(uiMaxY, uiPoint.y);
        }

        Vector2 offset;
        switch (direction)
        {
            case ExitDirection.Up:
                offset = Vector2.up * Mathf.Max(0f, screenMaxY - uiMinY + offscreenMargin);
                break;
            case ExitDirection.Right:
                offset = Vector2.right * Mathf.Max(0f, screenMaxX - uiMinX + offscreenMargin);
                break;
            case ExitDirection.Left:
                offset = Vector2.left * Mathf.Max(0f, uiMaxX - screenMinX + offscreenMargin);
                break;
            default:
                offset = Vector2.down * Mathf.Max(0f, uiMaxY - screenMinY + offscreenMargin);
                break;
        }

        return rect.anchoredPosition + offset;
    }

    private static Vector2 GetDirectionVector(ExitDirection direction)
    {
        switch (direction)
        {
            case ExitDirection.Up: return Vector2.up;
            case ExitDirection.Right: return Vector2.right;
            case ExitDirection.Left: return Vector2.left;
            default: return Vector2.down;
        }
    }

    private void RestoreGameplayUI()
    {
        if (_exitRoutine != null)
        {
            StopCoroutine(_exitRoutine);
            _exitRoutine = null;
        }

        if (!_hasCapturedState)
            return;

        foreach (ExitItem item in items)
        {
            if (item == null || !item.uiRoot)
                continue;

            if (item.wasIncluded)
            {
                item.uiRoot.anchoredPosition = item.startPosition;
                item.uiRoot.gameObject.SetActive(true);
            }
            item.shouldAnimate = false;
            item.wasIncluded = false;
        }

        _hasCapturedState = false;
    }
}
*/

using System;
using System.Collections;
using UnityEngine;

public class GameplayUIExitController : MonoBehaviour
{
    public enum ExitDirection
    {
        Up,
        Right,
        Left,
        Down
    }

    [Serializable]
    private class ExitItem
    {
        public RectTransform uiRoot;
        public ExitDirection direction = ExitDirection.Up;
        [Min(0f)] public float duration = 0.35f;
        [Min(0f)] public float delay;

        [NonSerialized] public Vector2 startPosition;
        [NonSerialized] public Vector2 endPosition;
        [NonSerialized] public bool shouldAnimate;
        [NonSerialized] public bool wasIncluded;
    }

    [Header("Shot Sequence")]
    [SerializeField] private ShotSequenceController shotSequenceController;

    [Header("Gameplay UI To Hide")]
    [SerializeField] private ExitItem[] items = Array.Empty<ExitItem>();

    [Header("Screen Exit")]
    [SerializeField, Min(0f)] private float offscreenMargin = 40f;

    private Coroutine _exitRoutine;
    private bool _hasCapturedState;

    private void Awake()
    {
        if (!shotSequenceController)
            shotSequenceController = FindFirstObjectByType<ShotSequenceController>();
    }

    private void OnEnable()
    {
        if (!shotSequenceController)
            return;

        shotSequenceController.OnShotSequenceStarting += HideGameplayUI;
        shotSequenceController.OnRetryRequested += RestoreGameplayUI;
    }

    private void OnDisable()
    {
        if (shotSequenceController)
        {
            shotSequenceController.OnShotSequenceStarting -= HideGameplayUI;
            shotSequenceController.OnRetryRequested -= RestoreGameplayUI;
        }

        RestoreGameplayUI();
    }

    public void HideGameplayUI()
    {
        if (!isActiveAndEnabled || _hasCapturedState)
            return;

        Canvas.ForceUpdateCanvases();

        _hasCapturedState = true;
        float totalDuration = 0f;

        foreach (ExitItem item in items)
        {
            if (item == null || !item.uiRoot)
                continue;

            RectTransform rect = item.uiRoot;
            item.shouldAnimate = rect.gameObject.activeInHierarchy;
            item.wasIncluded = item.shouldAnimate;

            if (!item.shouldAnimate)
                continue;

            item.startPosition = rect.anchoredPosition;
            item.endPosition = CalculateOffscreenPosition(rect, item.direction);
            totalDuration = Mathf.Max(totalDuration, item.delay + item.duration);
        }

        if (totalDuration <= 0f)
        {
            UpdateItems(0f);
            return;
        }

        _exitRoutine = StartCoroutine(AnimateExit(totalDuration));
    }

    private IEnumerator AnimateExit(float totalDuration)
    {
        float elapsed = 0f;

        while (elapsed < totalDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            UpdateItems(elapsed);
            yield return null;
        }

        UpdateItems(totalDuration);
        _exitRoutine = null;
    }

    private void UpdateItems(float elapsed)
    {
        foreach (ExitItem item in items)
        {
            if (item == null || !item.uiRoot || !item.shouldAnimate || elapsed < item.delay)
                continue;

            float t = item.duration <= 0f
                ? 1f
                : Mathf.Clamp01((elapsed - item.delay) / item.duration);

            float eased = t * t * (3f - 2f * t);
            item.uiRoot.anchoredPosition = Vector2.LerpUnclamped(
                item.startPosition, item.endPosition, eased
            );

            if (t >= 1f)
            {
                item.uiRoot.anchoredPosition = item.startPosition;
                item.uiRoot.gameObject.SetActive(false);
                item.shouldAnimate = false;
            }
        }
    }

    private Vector2 CalculateOffscreenPosition(RectTransform rect, ExitDirection direction)
    {
        RectTransform parent = rect.parent as RectTransform;
        Canvas canvas = rect.GetComponentInParent<Canvas>();
        RectTransform canvasRect = canvas ? canvas.rootCanvas.transform as RectTransform : null;

        Vector2 axis = direction switch
        {
            ExitDirection.Up => Vector2.up,
            ExitDirection.Right => Vector2.right,
            ExitDirection.Left => Vector2.left,
            _ => Vector2.down
        };

        if (!parent || !canvasRect)
            return rect.anchoredPosition + axis * 1500f;

        Vector3[] screenCorners = new Vector3[4];
        Vector3[] uiCorners = new Vector3[4];
        canvasRect.GetWorldCorners(screenCorners);
        rect.GetWorldCorners(uiCorners);

        float screenEdge = float.NegativeInfinity;
        float uiEdge = float.PositiveInfinity;

        for (int i = 0; i < 4; i++)
        {
            Vector2 screenPoint = parent.InverseTransformPoint(screenCorners[i]);
            Vector2 uiPoint = parent.InverseTransformPoint(uiCorners[i]);

            screenEdge = Mathf.Max(screenEdge, Vector2.Dot(screenPoint, axis));
            uiEdge = Mathf.Min(uiEdge, Vector2.Dot(uiPoint, axis));
        }

        float distance = Mathf.Max(0f, screenEdge - uiEdge + offscreenMargin);
        return rect.anchoredPosition + axis * distance;
    }

    private void RestoreGameplayUI()
    {
        if (_exitRoutine != null)
        {
            StopCoroutine(_exitRoutine);
            _exitRoutine = null;
        }

        if (!_hasCapturedState)
            return;

        foreach (ExitItem item in items)
        {
            if (item == null || !item.uiRoot)
                continue;

            if (item.wasIncluded)
            {
                item.uiRoot.anchoredPosition = item.startPosition;
                item.uiRoot.gameObject.SetActive(true);
            }

            item.shouldAnimate = false;
            item.wasIncluded = false;
        }

        _hasCapturedState = false;
    }
}