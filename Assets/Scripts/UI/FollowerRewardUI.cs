using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class FollowerRewardUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RunFollowerRewards rewards;
    [SerializeField] private RectMask2D numberMask;
    [SerializeField] private RectTransform currentRow;
    [SerializeField] private RectTransform nextRow;

    [Header("Timing")]
    [SerializeField, Min(0.01f)] private float slideInDuration = 0.28f;
    [SerializeField, Min(0.01f)] private float rollDuration = 0.50f;
    [SerializeField, Min(0.01f)] private float pulseDuration = 0.20f;
    [SerializeField, Min(0f)] private float holdDuration = 0.65f;
    [SerializeField, Min(0.01f)] private float slideOutDuration = 0.24f;

    [Header("Motion")]
    [SerializeField, Range(1, 30)] private int maxRollSteps = 10;
    [SerializeField, Min(1f)] private float pulseScale = 1.10f;
    [SerializeField, Min(0f)] private float offscreenPadding = 24f;

    private readonly Queue<long> _pendingTotals = new();
    private readonly Vector3[] _corners = new Vector3[4];

    private RectTransform _panel;
    private RectTransform _canvasRect;
    private TMP_Text[] _currentTexts;
    private TMP_Text[] _nextTexts;
    private Vector2 _visiblePosition;
    private Vector2 _hiddenPosition;
    private Vector3 _originalScale;
    private long _displayedTotal;
    private Coroutine _sequence;
    private bool _ready;

    private void Awake()
    {
        _panel = transform as RectTransform;
        Canvas canvas = GetComponentInParent<Canvas>();

        if (!_panel || !canvas || !rewards || !numberMask ||
            !currentRow || !nextRow)
        {
            Debug.LogError("FollowerRewardUI: Inspector bağlantılarını kontrol et.", this);
            return;
        }

        _canvasRect = (RectTransform)canvas.rootCanvas.transform;
        _visiblePosition = _panel.anchoredPosition;
        _originalScale = _panel.localScale;
        _currentTexts = currentRow.GetComponentsInChildren<TMP_Text>(true);
        _nextTexts = nextRow.GetComponentsInChildren<TMP_Text>(true);

        if (_currentTexts.Length == 0 || _nextTexts.Length == 0)
        {
            Debug.LogError("FollowerRewardUI: Her sayı grubunda TMP yazısı olmalı.", this);
            return;
        }

        _ready = true;
    }

    private void OnEnable()
    {
        if (!_ready)
            return;

        Canvas.ForceUpdateCanvases();
        _displayedTotal = rewards.TotalEarned;
        SetNumber(_currentTexts, _displayedTotal);
        SetRowPositions(0f, RowHeight);
        MoveOffscreen();

        rewards.TotalChanged += QueueReward;
    }

    private void OnDisable()
    {
        if (!_ready)
            return;

        if (rewards)
            rewards.TotalChanged -= QueueReward;

        StopAllCoroutines();
        _sequence = null;
        _pendingTotals.Clear();
        _panel.localScale = _originalScale;
        _panel.anchoredPosition = _hiddenPosition;
    }

    private float RowHeight => Mathf.Max(1f, numberMask.rectTransform.rect.height);

    private void QueueReward(long total)
    {
        _pendingTotals.Enqueue(total);

        if (_sequence == null)
            _sequence = StartCoroutine(PlayRewards());
    }

    private IEnumerator PlayRewards()
    {
        while (_pendingTotals.Count > 0)
        {
            long target = _pendingTotals.Dequeue();
            MoveOffscreen();

            yield return Animate(slideInDuration, t =>
            {
                float remaining = 1f - t;
                float eased = 1f - remaining * remaining * remaining;
                _panel.anchoredPosition =
                    Vector2.Lerp(_hiddenPosition, _visiblePosition, eased);
            });

            yield return RollTo(target);

            yield return Animate(pulseDuration, t =>
            {
                float pulse = Mathf.Sin(t * Mathf.PI);
                _panel.localScale =
                    _originalScale * Mathf.Lerp(1f, pulseScale, pulse);
            });

            _panel.localScale = _originalScale;

            if (holdDuration > 0f)
                yield return new WaitForSecondsRealtime(holdDuration);

            yield return Animate(slideOutDuration, t =>
            {
                _panel.anchoredPosition =
                    Vector2.Lerp(_visiblePosition, _hiddenPosition, t * t * t);
            });
        }

        _sequence = null;
    }

    private IEnumerator RollTo(long target)
    {
        long start = _displayedTotal;
        long unit = start % 1000 == 0 && target % 1000 == 0 ? 1000 : 1;
        long unitsToGain = (target - start) / unit;
        int steps = (int)Math.Min(maxRollSteps, unitsToGain);
        float height = RowHeight;
        int previousStep = -1;

        yield return Animate(rollDuration, t =>
        {
            float position = t * steps;
            int step = Mathf.Min(Mathf.FloorToInt(position), steps - 1);

            if (step != previousStep)
            {
                long current = start + (long)((decimal)unitsToGain * step / steps) * unit;
                long next = start + (long)((decimal)unitsToGain * (step + 1) / steps) * unit;

                SetNumber(_currentTexts, current);
                SetNumber(_nextTexts, next);
                previousStep = step;
            }

            float offset = (position - step) * height;
            SetRowPositions(offset, offset - height);
        });

        _displayedTotal = target;
        SetNumber(_currentTexts, target);
        SetRowPositions(0f, height);
    }

    private void SetRowPositions(float currentY, float nextY)
    {
        currentRow.anchoredPosition = Vector2.up * currentY;
        nextRow.anchoredPosition = Vector2.up * nextY;
    }

    private static void SetNumber(TMP_Text[] texts, long value)
    {
        string label = value == 0 || value >= 1000
            ? (value / 1000m).ToString("0.###", CultureInfo.InvariantCulture) + "K"
            : value.ToString(CultureInfo.InvariantCulture);

        foreach (TMP_Text text in texts)
            text.text = label;
    }

    private void MoveOffscreen()
    {
        _panel.anchoredPosition = _visiblePosition;
        Transform parent = _panel.parent;

        _canvasRect.GetWorldCorners(_corners);
        float canvasLeft = float.PositiveInfinity;

        foreach (Vector3 corner in _corners)
            canvasLeft = Mathf.Min(canvasLeft, parent.InverseTransformPoint(corner).x);

        _panel.GetWorldCorners(_corners);
        float panelRight = float.NegativeInfinity;

        foreach (Vector3 corner in _corners)
            panelRight = Mathf.Max(panelRight, parent.InverseTransformPoint(corner).x);

        float offsetX = Mathf.Min(0f, canvasLeft - panelRight - offscreenPadding);
        _hiddenPosition = _visiblePosition + Vector2.right * offsetX;
        _panel.anchoredPosition = _hiddenPosition;
    }

    private static IEnumerator Animate(float duration, Action<float> apply)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            apply(elapsed / duration);
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        apply(1f);
    }
}