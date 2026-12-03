using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class RunFollowerRewards : MonoBehaviour
{
    [SerializeField] private PlayerComboController comboController;
    [SerializeField, Min(1)] private int comboStep = 7;
    [SerializeField, Min(1)] private int baseReward = 5000;

    public long TotalEarned { get; private set; }
    public event Action<long> TotalChanged;

    private int _previousTier;

    private void OnEnable()
    {
        if (!comboController)
        {
            Debug.LogError("RunFollowerRewards: Combo Controller atanmalı.", this);
            return;
        }

        _previousTier = comboController.ComboCount / Mathf.Max(1, comboStep);
        comboController.OnComboCountChanged += HandleComboChanged;
    }

    private void OnDisable()
    {
        if (comboController)
            comboController.OnComboCountChanged -= HandleComboChanged;
    }

    private void HandleComboChanged(int comboCount)
    {
        int tier = comboCount / Mathf.Max(1, comboStep);
        int previousTier = _previousTier;
        _previousTier = tier;

        for (int crossedTier = previousTier; crossedTier < tier; crossedTier++)
        {
            TotalEarned += (crossedTier + 1L) * Mathf.Max(1, baseReward);
            TotalChanged?.Invoke(TotalEarned);
        }
    }
}