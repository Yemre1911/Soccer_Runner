/*using UnityEngine;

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
}*/


using UnityEngine;

public class SwipeDetection : MonoBehaviour
{
    // =============================================================
    // NORMAL SWIPE
    // =============================================================

    [Header("Normal Swipe")]

    [Tooltip("Normal swipe icin minimum hareket mesafesi (pixel).")]
    [SerializeField] private float swipeThreshold = 35f;


    // =============================================================
    // LONG PRESS / SPRINT
    // =============================================================

    [Header("Long Press / Sprint")]

    [Tooltip("Sprint baslamadan once gereken basili tutma suresi.")]
    [SerializeField] private float longPressDuration = 0.30f;

    [Tooltip("Sprint baslamadan once izin verilen parmak hareketi.")]
    [SerializeField] private float longPressMoveTolerance = 20f;


    // =============================================================
    // SPRINT SWIPE SETTINGS
    // =============================================================

    [Header("Sprint Swipe Ayarlari")]

    [Tooltip(
        "Sprint sirasinda dikey hareketler icin gereken " +
        "minimum mesafe (pixel)."
    )]
    [Min(1f)]
    [SerializeField] private float sprintSwipeThreshold = 45f;


    [Header("Sprint Yatay Kontrol")]

    [Tooltip(
        "Yatay swipe mesafe carpani. " +
        "1 = normal sprint mesafesi. " +
        "3 = uc kat daha fazla hareket gerekir."
    )]
    [Range(1f, 6f)]
    [SerializeField]
    private float sprintHorizontalDistanceMultiplier = 3f;


    [Tooltip(
        "Sprint sirasinda iki yatay hareket arasindaki " +
        "minimum bekleme suresi (saniye)."
    )]
    [Range(0f, 0.6f)]
    [SerializeField]
    private float sprintHorizontalSwipeCooldown = 0.22f;


    // =============================================================
    // RUNTIME DATA
    // =============================================================

    private Vector2 _startPosition;
    private Vector2 _sprintSwipeOrigin;

    private float _startTime;

    private float _lastSprintHorizontalSwipeTime;

    private bool _touchActive;
    private bool _normalSwipeConsumed;

    private bool _longPressTriggered;
    private bool _longPressCancelled;


    // =============================================================
    // EVENTS
    // =============================================================

    public System.Action<Vector2> OnSwipe;
    public System.Action<bool> OnLongPress;
    public System.Action OnAnyTouchBegan;


    // =============================================================
    // UPDATE
    // =============================================================

    private void Update()
    {
        if (Input.touchCount <= 0)
        {
            // Beklenmedik touch kaybi durumunda
            // sprintin acik kalmasini engelle.
            if (_touchActive)
            {
                if (_longPressTriggered)
                {
                    OnLongPress?.Invoke(false);
                }

                ResetTouch();
            }

            return;
        }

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

        _lastSprintHorizontalSwipeTime =
            float.NegativeInfinity;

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


        // Sprint gesture zaten baslamissa
        // kontrollu sprint swipe sistemine gec.
        if (_longPressTriggered)
        {
            HandleSprintSwipe(touch);
            return;
        }


        Vector2 delta =
            touch.position - _startPosition;

        float distance = delta.magnitude;


        // ---------------------------------------------------------
        // NORMAL SWIPE
        // ---------------------------------------------------------

        if (!_normalSwipeConsumed &&
            distance >= swipeThreshold)
        {
            _normalSwipeConsumed = true;

            // Normal swipe sprint baslangicini iptal eder.
            _longPressCancelled = true;

            OnSwipe?.Invoke(delta.normalized);

            return;
        }


        // ---------------------------------------------------------
        // LONG PRESS
        // ---------------------------------------------------------

        if (_normalSwipeConsumed || _longPressCancelled)
            return;


        if (distance > longPressMoveTolerance)
        {
            _longPressCancelled = true;
            return;
        }


        float heldTime =
            Time.unscaledTime - _startTime;


        if (heldTime >= longPressDuration)
        {
            _longPressTriggered = true;

            // Sprint baslat.
            OnLongPress?.Invoke(true);

            // Sprint swipe hareketlerini yeni noktadan olc.
            _sprintSwipeOrigin = touch.position;

            _lastSprintHorizontalSwipeTime =
                float.NegativeInfinity;
        }
    }


    // =============================================================
    // SPRINT SWIPE
    // =============================================================

    private void HandleSprintSwipe(Touch touch)
    {
        Vector2 delta =
            touch.position - _sprintSwipeOrigin;

        float absX = Mathf.Abs(delta.x);
        float absY = Mathf.Abs(delta.y);


        // Hangi eksenin baskin oldugunu belirle.
        bool isHorizontal = absX > absY;


        // =========================================================
        // HORIZONTAL SPRINT SWIPE
        // =========================================================

        if (isHorizontal)
        {
            float requiredDistance =
                Mathf.Max(1f, sprintSwipeThreshold) *
                sprintHorizontalDistanceMultiplier;


            // Parmak yeterince hareket etmedi.
            if (absX < requiredDistance)
                return;


            float elapsed =
                Time.unscaledTime -
                _lastSprintHorizontalSwipeTime;


            // Arka arkaya cok hizli hareketi engelle.
            if (elapsed < sprintHorizontalSwipeCooldown)
                return;


            int direction = delta.x > 0f ? 1 : -1;


            // Hareket zamanini kaydet.
            _lastSprintHorizontalSwipeTime =
                Time.unscaledTime;


            // Hareketin gerceklestigi konumu yeni
            // baslangic noktasi yap.
            //
            // Boylece parmak sabit tutuldugunda
            // otomatik olarak tekrar hareket edilmez.
            _sprintSwipeOrigin = touch.position;


            // PlayerInput'a yatay hareket gonder.
            OnSwipe?.Invoke(
                new Vector2(direction, 0f)
            );

            return;
        }


        // =========================================================
        // VERTICAL SPRINT SWIPE
        // =========================================================

        // Dikey hareketlerde yatay hassasiyet carpani
        // veya yatay cooldown kullanilmaz.

        if (absY < sprintSwipeThreshold)
            return;


        int verticalDirection =
            delta.y > 0f ? 1 : -1;


        // Yeni dikey hareket icin referans noktasini guncelle.
        _sprintSwipeOrigin = touch.position;


        // Yukari = Jump
        // Asagi = QuickDrop / Rainbow
        OnSwipe?.Invoke(
            new Vector2(0f, verticalDirection)
        );
    }


    // =============================================================
    // TOUCH END
    // =============================================================

    private void EndTouch(Touch touch)
    {
        if (!_touchActive)
            return;


        // ---------------------------------------------------------
        // NORMAL SWIPE FINAL CHECK
        // ---------------------------------------------------------

        // Cok hizli swipe hareketlerinde Moved frame'i
        // yakalanmamis olabilir.

        if (!_longPressTriggered &&
            !_normalSwipeConsumed)
        {
            Vector2 delta =
                touch.position - _startPosition;

            if (delta.magnitude >= swipeThreshold)
            {
                OnSwipe?.Invoke(delta.normalized);
            }
        }


        // ---------------------------------------------------------
        // SPRINT STOP
        // ---------------------------------------------------------

        if (_longPressTriggered)
        {
            OnLongPress?.Invoke(false);
        }


        ResetTouch();
    }


    // =============================================================
    // RESET TOUCH
    // =============================================================

    private void ResetTouch()
    {
        _touchActive = false;

        _normalSwipeConsumed = false;

        _longPressTriggered = false;
        _longPressCancelled = false;

        _startPosition = Vector2.zero;
        _sprintSwipeOrigin = Vector2.zero;

        _startTime = 0f;

        _lastSprintHorizontalSwipeTime =
            float.NegativeInfinity;
    }


    // =============================================================
    // DISABLE SAFETY
    // =============================================================

    private void OnDisable()
    {
        if (_longPressTriggered)
        {
            OnLongPress?.Invoke(false);
        }

        ResetTouch();
    }
}
