/*
using UnityEngine;

public class SwipeDetection : MonoBehaviour
{
    [Header("Swipe")]
    [Tooltip("Swipe'ın algılanması için gereken minimum hareket (pixel).")]
    [SerializeField] private float swipeThreshold = 35f;


    [Header("Long Press / Sprint")]
    [Tooltip("Sprint başlamadan önce parmağın tutulması gereken süre.")]
    [SerializeField] private float longPressDuration = 0.30f;

    [Tooltip(
        "Long press sırasında parmak bundan fazla hareket ederse " +
        "long press iptal edilir."
    )]
    [SerializeField] private float longPressMoveTolerance = 20f;


    private Vector2 _startPosition;
    private float _startTime;

    private bool _touchActive;
    private bool _gestureConsumed;

    private bool _longPressTriggered;
    private bool _longPressCancelled;


    public System.Action<Vector2> OnSwipe;
    public System.Action<bool> OnLongPress;
    public System.Action OnAnyTouchBegan;


    private void Update()
    {
        if (Input.touchCount <= 0)
            return;


        Touch touch = Input.GetTouch(0);


        switch (touch.phase)
        {
            case TouchPhase.Began:
                BeginTouch(touch);
                break;


            case TouchPhase.Moved:
            case TouchPhase.Stationary:
                UpdateTouch(touch);
                break;


            case TouchPhase.Ended:
            case TouchPhase.Canceled:
                EndTouch(touch);
                break;
        }
    }


    private void BeginTouch(Touch touch)
    {
        _touchActive = true;

        _startPosition = touch.position;
        _startTime = Time.unscaledTime;

        _gestureConsumed = false;

        _longPressTriggered = false;
        _longPressCancelled = false;


        OnAnyTouchBegan?.Invoke();
    }


    private void UpdateTouch(Touch touch)
    {
        if (!_touchActive)
            return;


        Vector2 delta =
            touch.position -
            _startPosition;


        float distance =
            delta.magnitude;


        // =========================================================
        // SWIPE
        //
        // ESKİ SİSTEMDE TouchPhase.Ended BEKLENİYORDU.
        //
        // ARTIK threshold geçildiği frame'de direkt gönderiyoruz.
        // =========================================================

        if (!_gestureConsumed &&
            distance >= swipeThreshold)
        {
            _gestureConsumed = true;

            // Swipe algılandıysa artık long press olmasın.
            _longPressCancelled = true;


            OnSwipe?.Invoke(
                delta.normalized
            );


            return;
        }


        // =========================================================
        // LONG PRESS
        // =========================================================

        if (_gestureConsumed ||
            _longPressTriggered ||
            _longPressCancelled)
        {
            return;
        }


        // Parmağı sürüklemeye başladıysa yanlışlıkla sprint açma.
        if (distance > longPressMoveTolerance)
        {
            _longPressCancelled = true;
            return;
        }


        float heldTime =
            Time.unscaledTime -
            _startTime;


        if (heldTime >= longPressDuration)
        {
            _longPressTriggered = true;
            _gestureConsumed = true;


            // SADECE BİR KEZ gönderilir.
            OnLongPress?.Invoke(true);
        }
    }


    private void EndTouch(Touch touch)
    {
        if (!_touchActive)
            return;


        // ---------------------------------------------------------
        // Çok hızlı flick durumunda Moved frame'i gelmemiş olabilir.
        // Ended sırasında son kez kontrol ediyoruz.
        // ---------------------------------------------------------

        if (!_gestureConsumed)
        {
            Vector2 delta =
                touch.position -
                _startPosition;


            if (delta.magnitude >= swipeThreshold)
            {
                OnSwipe?.Invoke(
                    delta.normalized
                );

                _gestureConsumed = true;
            }
        }


        // ---------------------------------------------------------
        // Sprint aktifse bırak.
        // ---------------------------------------------------------

        if (_longPressTriggered)
        {
            OnLongPress?.Invoke(false);
        }


        ResetTouch();
    }


    private void ResetTouch()
    {
        _touchActive = false;

        _gestureConsumed = false;

        _longPressTriggered = false;
        _longPressCancelled = false;
    }


    private void OnDisable()
    {
        // Component sprint sırasında disable edilirse
        // sprint state açık kalmasın.
        if (_longPressTriggered)
        {
            OnLongPress?.Invoke(false);
        }


        ResetTouch();
    }
}*/

using UnityEngine;

public class SwipeDetection : MonoBehaviour
{
    [Header("Normal Swipe")]
    [Tooltip("Normal swipe'ın algılanması için gereken minimum hareket (pixel).")]
    [SerializeField] private float swipeThreshold = 35f;


    [Header("Long Press / Sprint")]
    [Tooltip("Sprint başlamadan önce parmağın tutulması gereken süre.")]
    [SerializeField] private float longPressDuration = 0.30f;

    [Tooltip(
        "Sprint başlamadan önce parmak bundan fazla hareket ederse " +
        "long press iptal edilir."
    )]
    [SerializeField] private float longPressMoveTolerance = 20f;


    [Header("Sprint Sırasında Swipe")]
    [Tooltip(
        "Sprint açıkken parmağı kaldırmadan yeni bir hareket algılanması " +
        "için gereken mesafe."
    )]
    [SerializeField] private float sprintSwipeThreshold = 45f;


    private Vector2 _startPosition;

    // Sprint başladıktan sonra yapılan swipe'ların
    // başlangıç noktası.
    private Vector2 _sprintSwipeOrigin;

    private float _startTime;

    private bool _touchActive;

    // Normal swipe'ın zaten kullanılıp kullanılmadığı.
    private bool _normalSwipeConsumed;

    private bool _longPressTriggered;
    private bool _longPressCancelled;


    public System.Action<Vector2> OnSwipe;
    public System.Action<bool> OnLongPress;
    public System.Action OnAnyTouchBegan;


    private void Update()
    {
        if (Input.touchCount <= 0)
            return;


        Touch touch = Input.GetTouch(0);


        switch (touch.phase)
        {
            case TouchPhase.Began:
                BeginTouch(touch);
                break;


            case TouchPhase.Moved:
            case TouchPhase.Stationary:
                UpdateTouch(touch);
                break;


            case TouchPhase.Ended:
            case TouchPhase.Canceled:
                EndTouch(touch);
                break;
        }
    }


    // =============================================================
    // TOUCH START
    // =============================================================

    private void BeginTouch(Touch touch)
    {
        _touchActive = true;

        _startPosition = touch.position;
        _sprintSwipeOrigin = touch.position;

        _startTime = Time.unscaledTime;

        _normalSwipeConsumed = false;

        _longPressTriggered = false;
        _longPressCancelled = false;


        OnAnyTouchBegan?.Invoke();
    }


    // =============================================================
    // TOUCH UPDATE
    // =============================================================

    private void UpdateTouch(Touch touch)
    {
        if (!_touchActive)
            return;


        // =========================================================
        // SPRINT ZATEN AÇIKSA
        //
        // Artık normal gesture sistemine bakmıyoruz.
        // Parmağın mevcut sprint origin'inden ne kadar uzaklaştığını
        // kontrol ediyoruz.
        // =========================================================

        if (_longPressTriggered)
        {
            HandleSprintSwipe(touch);
            return;
        }


        Vector2 delta =
            touch.position -
            _startPosition;


        float distance =
            delta.magnitude;


        // =========================================================
        // NORMAL SWIPE
        //
        // Parmağı kaldırmayı beklemeden çalışır.
        // =========================================================

        if (!_normalSwipeConsumed &&
            distance >= swipeThreshold)
        {
            _normalSwipeConsumed = true;

            // Normal swipe yapıldıysa artık bu dokunuş
            // sprint olarak değerlendirilmez.
            _longPressCancelled = true;


            OnSwipe?.Invoke(
                delta.normalized
            );


            return;
        }


        // =========================================================
        // LONG PRESS / SPRINT
        // =========================================================

        if (_normalSwipeConsumed ||
            _longPressCancelled)
        {
            return;
        }


        // Sprint başlamadan önce fazla hareket varsa
        // sprint niyeti değildir.
        if (distance > longPressMoveTolerance)
        {
            _longPressCancelled = true;
            return;
        }


        float heldTime =
            Time.unscaledTime -
            _startTime;


        if (heldTime >= longPressDuration)
        {
            _longPressTriggered = true;


            // Sprint başlıyor.
            OnLongPress?.Invoke(true);


            // ÖNEMLİ:
            // Sprint başladıktan sonraki swipe hareketlerini
            // bu noktadan itibaren ölçeceğiz.
            _sprintSwipeOrigin =
                touch.position;
        }
    }


    // =============================================================
    // SPRINT SIRASINDA SWIPE
    // =============================================================

    private void HandleSprintSwipe(Touch touch)
    {
        Vector2 delta =
            touch.position -
            _sprintSwipeOrigin;


        // Henüz yeterince hareket etmediyse hiçbir şey yapma.
        if (delta.magnitude <
            sprintSwipeThreshold)
        {
            return;
        }


        // ---------------------------------------------------------
        // Swipe'ı gönder.
        //
        // PlayerInput zaten yönün:
        // sağ / sol / yukarı / aşağı
        // olduğunu çözüyor.
        // ---------------------------------------------------------

        OnSwipe?.Invoke(
            delta.normalized
        );


        // ---------------------------------------------------------
        // ÇOK ÖNEMLİ:
        //
        // Hareket gerçekleştikten sonra mevcut parmak konumunu
        // yeni origin yapıyoruz.
        //
        // Böylece:
        //
        // basılı tut
        // -> sağ
        // -> yukarı
        // -> sol
        //
        // gibi birden fazla hareket aynı sprint boyunca yapılabilir.
        // ---------------------------------------------------------

        _sprintSwipeOrigin =
            touch.position;
    }


    // =============================================================
    // TOUCH END
    // =============================================================

    private void EndTouch(Touch touch)
    {
        if (!_touchActive)
            return;


        // ---------------------------------------------------------
        // Çok hızlı normal swipe durumunda Moved frame'i
        // kaçmış olabilir.
        //
        // Sprint açık DEĞİLSE son kez kontrol ediyoruz.
        // ---------------------------------------------------------

        if (!_longPressTriggered &&
            !_normalSwipeConsumed)
        {
            Vector2 delta =
                touch.position -
                _startPosition;


            if (delta.magnitude >=
                swipeThreshold)
            {
                OnSwipe?.Invoke(
                    delta.normalized
                );
            }
        }


        // ---------------------------------------------------------
        // Sprint aktifse parmak kalktığı anda kapat.
        // ---------------------------------------------------------

        if (_longPressTriggered)
        {
            OnLongPress?.Invoke(false);
        }


        ResetTouch();
    }


    // =============================================================
    // RESET
    // =============================================================

    private void ResetTouch()
    {
        _touchActive = false;

        _normalSwipeConsumed = false;

        _longPressTriggered = false;
        _longPressCancelled = false;
    }


    // =============================================================
    // DISABLE SAFETY
    // =============================================================

    private void OnDisable()
    {
        // Component sprint sırasında disable edilirse
        // sprint açık kalmasın.
        if (_longPressTriggered)
        {
            OnLongPress?.Invoke(false);
        }


        ResetTouch();
    }
}