/*
using UnityEngine;
using System;

public class PlayerLateralMovement : MonoBehaviour, IMover
{
    [Header("Adım Ayarları")]
    [SerializeField] private float stepSize = 5f;
    [SerializeField] private float roadWidth = 10f;

    [Header("Hız Ayarları")]
    public float MovementSmoothTime = 0.2f;
    private float _maxSpeed = 30f;

    [Header("Görsel Efektler")]
    [Tooltip("Sağa/Sola giderken maksimum dönüş açısı.")]
    [SerializeField] private float turnAngle = 90f;

    public float TargetX { get; private set; }
    public float StepSize => Mathf.Max(0.01f, stepSize);
    public float RoadWidth => Mathf.Max(0f, roadWidth);
    public float LaneOriginX { get; private set; }

    private float _currentVelocity;
    private bool _movementLocked;
    private bool _autoRotationEnabled = true;

    public event Action<int> OnLaneChangeRequested;

    private void Awake()
    {
        LaneOriginX = transform.position.x;
        TargetX = LaneOriginX;
    }

    public void MoveStep(int direction)
    {
        if (_movementLocked)
            return;

        TargetX += direction * stepSize;
        TargetX = Mathf.Clamp(TargetX, -roadWidth, roadWidth);

        OnLaneChangeRequested?.Invoke(direction);
    }

    private void Update()
    {
        if (!_movementLocked)
        {
            float newX = Mathf.SmoothDamp(
                transform.position.x,
                TargetX,
                ref _currentVelocity,
                MovementSmoothTime,
                _maxSpeed);

            transform.position = new Vector3(newX, transform.position.y, transform.position.z);
        }

        HandleRotation();
    }

    private void HandleRotation()
    {
        if (!_autoRotationEnabled)
            return;

        float velocityRatio = Mathf.Clamp(_currentVelocity / _maxSpeed, -1f, 1f);
        Quaternion targetRot = Quaternion.Euler(0f, velocityRatio * turnAngle, 0f);

        transform.rotation = Quaternion.Lerp(transform.rotation, targetRot, Time.deltaTime * 10f);
    }

    public void SetSpeed(float newSmoothTime)
    {
        MovementSmoothTime = Mathf.Clamp(newSmoothTime, 0.05f, 0.5f);
    }

    public void LockMovement()
    {
        _movementLocked = true;
        _autoRotationEnabled = false;

        TargetX = transform.position.x;
        _currentVelocity = 0f;
    }

    public void UnlockMovement()
    {
        _movementLocked = false;
        _autoRotationEnabled = true;

        TargetX = transform.position.x;
        _currentVelocity = 0f;
    }

    public void LockForShot()
    {
        LockMovement();
    }

    public void UnlockAfterShot()
    {
        UnlockMovement();
    }
}*/

using UnityEngine;
using System;

public class PlayerLateralMovement : MonoBehaviour, IMover
{
    [Header("Adım Ayarları")]
    [SerializeField] private float stepSize = 5f;
    [SerializeField] private float roadWidth = 10f;


    [Header("Hız Ayarları")]
    [Tooltip("Düşük değer = daha hızlı ve keskin lane değişimi.")]
    public float MovementSmoothTime = 0.10f;

    [SerializeField] private float maxSpeed = 50f;


    [Header("Görsel Efektler")]
    [Tooltip("Sağa/Sola giderken maksimum dönüş açısı.")]
    [SerializeField] private float turnAngle = 90f;


    public float TargetX { get; private set; }

    public float StepSize =>
        Mathf.Max(0.01f, stepSize);

    public float RoadWidth =>
        Mathf.Max(0f, roadWidth);

    public float LaneOriginX { get; private set; }


    private float _currentVelocity;

    private bool _movementLocked;

    private bool _autoRotationEnabled = true;


    public event Action<int> OnLaneChangeRequested;


    private void Awake()
    {
        LaneOriginX =
            transform.position.x;

        TargetX =
            LaneOriginX;
    }


    public void MoveStep(int direction)
    {
        if (_movementLocked)
            return;


        if (direction == 0)
            return;


        TargetX +=
            direction *
            stepSize;


        TargetX =
            Mathf.Clamp(
                TargetX,
                -roadWidth,
                roadWidth
            );


        OnLaneChangeRequested?.Invoke(
            direction
        );
    }


    private void Update()
    {
        if (!_movementLocked)
        {
            float newX =
                Mathf.SmoothDamp(
                    transform.position.x,
                    TargetX,
                    ref _currentVelocity,
                    MovementSmoothTime,
                    maxSpeed
                );


            Vector3 position =
                transform.position;


            position.x =
                newX;


            transform.position =
                position;
        }


        HandleRotation();
    }


    private void HandleRotation()
    {
        if (!_autoRotationEnabled)
            return;


        float velocityRatio =
            Mathf.Clamp(
                _currentVelocity /
                maxSpeed,
                -1f,
                1f
            );


        Quaternion targetRot =
            Quaternion.Euler(
                0f,
                velocityRatio *
                turnAngle,
                0f
            );


        transform.rotation =
            Quaternion.Lerp(
                transform.rotation,
                targetRot,
                Time.deltaTime *
                10f
            );
    }


    public void SetSpeed(float newSmoothTime)
    {
        MovementSmoothTime =
            Mathf.Clamp(
                newSmoothTime,
                0.04f,
                0.5f
            );
    }


    public void LockMovement()
    {
        _movementLocked = true;

        _autoRotationEnabled = false;


        TargetX =
            transform.position.x;


        _currentVelocity = 0f;
    }


    public void UnlockMovement()
    {
        _movementLocked = false;

        _autoRotationEnabled = true;


        TargetX =
            transform.position.x;


        _currentVelocity = 0f;
    }


    public void LockForShot()
    {
        LockMovement();
    }


    public void UnlockAfterShot()
    {
        UnlockMovement();
    }
}