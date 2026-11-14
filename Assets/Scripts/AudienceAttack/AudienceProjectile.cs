/*using UnityEngine;

[RequireComponent(typeof(PooledItem))]
public class AudienceProjectile : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Transform visual;
    [SerializeField] private Collider hitCollider;
    [SerializeField] private TrailRenderer trail;

    [Header("Landing Warning UI")]
    [Tooltip("Prefab altindaki warning UI'nin en ust objesi. Visual altinda OLMAMALI.")]
    [SerializeField] private Transform warningUIRoot;

    [Tooltip("Warning UI > Parent objesindeki Animator.")]
    [SerializeField] private Animator warningAnimator;

    [Tooltip("Yere temas noktasina gore LOCAL konum farki.")]
    [SerializeField] private Vector3 warningLocalOffset =
        new Vector3(0f, 0.05f, 0f);

    [SerializeField] private string warningShowTrigger = "Show";
    [SerializeField] private string warningHideTrigger = "Hide";

    [Tooltip("0: Obje pool'a donene kadar acik kalir. Pozitif: bu kadar saniye sonra Hide oynar.")]
    [Min(0f)]
    [SerializeField] private float warningVisibleDuration = 0f;

    [Tooltip("Hide klibinin suresi; bittikten sonra UI kapatilir.")]
    [Min(0f)]
    [SerializeField] private float warningHideDuration = 0.25f;

    [Header("Spin While Flying (deg/sec)")]
    [SerializeField] private Vector3 spinDegPerSec =
        new Vector3(0f, 720f, 360f);

    [Header("Flight")]
    [SerializeField] private float landingLocalYOffset = 0f;

    [Header("Settle")]
    [SerializeField] private float settleDuration = 0.18f;
    [SerializeField] private float bounceHeight = 0.08f;

    [Header("Final Rest Rotation")]
    [SerializeField] private float extraTwistMin = -20f;
    [SerializeField] private float extraTwistMax = 20f;

    private Vector3 _startLocal;
    private Vector3 _controlLocal;
    private Vector3 _endLocal;

    private float _t;
    private float _dur;
    private bool _flying;

    private bool _settling;
    private float _settleT;
    private Vector3 _impactPos;
    private Vector3 _finalPos;
    private Quaternion _impactRot;
    private Quaternion _finalRot;

    private bool _warningVisible;
    private bool _warningHiding;
    private float _warningElapsed;

    private void Reset()
    {
        if (!visual && transform.childCount > 0)
            visual = transform.GetChild(0);

        if (!hitCollider)
            hitCollider = GetComponentInChildren<Collider>(true);

        if (!trail)
            trail = GetComponentInChildren<TrailRenderer>(true);
    }

    private void OnEnable()
    {
        _flying = false;
        _settling = false;
        _t = 0f;
        _settleT = 0f;

        ResetWarningUI();

        if (visual)
        {
            visual.localPosition = Vector3.zero;
            visual.localRotation = Quaternion.identity;
        }

        if (hitCollider)
            hitCollider.enabled = false;

        if (trail)
        {
            trail.Clear();
            trail.emitting = true;
        }
    }

    // =========================================================
    // THROW
    // =========================================================

    public void BeginThrowWorld(
        Vector3 startWorld,
        Vector3 endWorld,
        float duration,
        float arcHeight)
    {
        if (!visual)
            return;

        _dur = Mathf.Max(0.05f, duration);
        _t = 0f;
        _flying = true;
        _settling = false;

        ResetWarningUI();

        _startLocal = transform.InverseTransformPoint(startWorld);
        _endLocal = transform.InverseTransformPoint(endWorld);

        // Bu sistemde projectile root forward tasimiyor;
        // z'yi curve'den cikar.
        _startLocal.z = 0f;
        _endLocal.z = 0f;

        Vector3 mid = (_startLocal + _endLocal) * 0.5f;
        _controlLocal = mid + Vector3.up * arcHeight;

        if (hitCollider)
            hitCollider.enabled = false;

        if (trail)
        {
            trail.Clear();
            trail.emitting = true;
        }

        visual.localPosition = _startLocal;
        visual.localRotation = Random.rotation;
    }

    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (!visual)
            return;

        if (_flying)
        {
            UpdateFlight();
            return;
        }

        if (_settling)
        {
            UpdateSettle();
            return;
        }

        // Uyari sureliyse mevcut Update icinde takip et;
        // ekstra coroutine veya takip scripti yok.
        UpdateWarningTimer();
    }

    // =========================================================
    // FLIGHT
    // =========================================================

    private void UpdateFlight()
    {
        _t += Time.deltaTime / _dur;
        float t = Mathf.Clamp01(_t);

        Vector3 a = Vector3.Lerp(
            _startLocal,
            _controlLocal,
            t
        );

        Vector3 b = Vector3.Lerp(
            _controlLocal,
            _endLocal,
            t
        );

        Vector3 p = Vector3.Lerp(a, b, t);

        visual.localPosition = p;

        visual.localRotation *= Quaternion.Euler(
            spinDegPerSec * Time.deltaTime
        );

        if (t >= 1f)
        {
            _flying = false;
            StartSettle();
        }
    }

    // =========================================================
    // START SETTLE
    // =========================================================

    private void StartSettle()
    {
        _settling = true;
        _settleT = 0f;

        _impactRot = visual.localRotation;
        _finalRot = BuildNaturalRestRotation();

        float impactBottomOffset =
            GetBottomOffsetLocal(_impactRot);

        float finalBottomOffset =
            GetBottomOffsetLocal(_finalRot);

        // endLocal = zemine degmesi gereken nokta
        _impactPos = _endLocal + Vector3.up *
            (impactBottomOffset + landingLocalYOffset);

        _finalPos = _endLocal + Vector3.up *
            (finalBottomOffset + landingLocalYOffset);

        visual.localPosition = _impactPos;
    }

    // =========================================================
    // UPDATE SETTLE
    // =========================================================

    private void UpdateSettle()
    {
        _settleT += Time.deltaTime /
            Mathf.Max(0.01f, settleDuration);

        float s = Mathf.Clamp01(_settleT);

        visual.localRotation = Quaternion.Slerp(
            _impactRot,
            _finalRot,
            s
        );

        Vector3 basePos = Vector3.Lerp(
            _impactPos,
            _finalPos,
            s
        );

        // Tek hafif sekme
        float bounce =
            Mathf.Sin(s * Mathf.PI) *
            (1f - s) *
            bounceHeight;

        visual.localPosition =
            basePos + Vector3.up * bounce;

        if (s >= 1f)
        {
            _settling = false;

            visual.localPosition = _finalPos;
            visual.localRotation = _finalRot;

            if (hitCollider)
                hitCollider.enabled = true;

            if (trail)
                trail.emitting = false;

            // Obje artik tamamen yere oturdu
            // ve hazard collider'i aktif.
            ShowLandingWarning();
        }
    }

    // =========================================================
    // LANDING WARNING (POOL-FRIENDLY)
    // =========================================================

    private void ShowLandingWarning()
    {
        if (!warningUIRoot ||
            warningUIRoot == transform ||
            warningUIRoot == visual)
        {
            return;
        }

        // WorldScrollMover root'u hareket ettirdiginden
        // UI da otomatik takip eder.
        // Uyari, donen visual'in disindadir.

        warningUIRoot.localPosition =
            _endLocal + warningLocalOffset;

        warningUIRoot.gameObject.SetActive(true);

        if (warningAnimator)
        {
            if (!string.IsNullOrEmpty(warningHideTrigger))
            {
                warningAnimator.ResetTrigger(
                    warningHideTrigger
                );
            }

            if (!string.IsNullOrEmpty(warningShowTrigger))
            {
                warningAnimator.ResetTrigger(
                    warningShowTrigger
                );

                warningAnimator.SetTrigger(
                    warningShowTrigger
                );
            }
        }

        _warningVisible = true;
        _warningHiding = false;
        _warningElapsed = 0f;
    }

    // =========================================================
    // WARNING TIMER
    // =========================================================

    private void UpdateWarningTimer()
    {
        if (!_warningVisible && !_warningHiding)
            return;

        if (_warningVisible)
        {
            // 0 = Uyari, obje pool'a donene kadar kalsin.
            if (warningVisibleDuration <= 0f)
                return;

            _warningElapsed += Time.deltaTime;

            if (_warningElapsed < warningVisibleDuration)
                return;

            _warningVisible = false;
            _warningHiding = true;
            _warningElapsed = 0f;

            if (warningAnimator &&
                !string.IsNullOrEmpty(warningHideTrigger))
            {
                if (!string.IsNullOrEmpty(warningShowTrigger))
                {
                    warningAnimator.ResetTrigger(
                        warningShowTrigger
                    );
                }

                warningAnimator.SetTrigger(
                    warningHideTrigger
                );
            }
        }
        else if (_warningHiding)
        {
            _warningElapsed += Time.deltaTime;

            if (_warningElapsed < warningHideDuration)
                return;

            _warningHiding = false;

            if (warningUIRoot)
            {
                warningUIRoot.gameObject.SetActive(false);
            }
        }
    }

    // =========================================================
    // RESET WARNING UI
    // =========================================================

    private void ResetWarningUI()
    {
        _warningVisible = false;
        _warningHiding = false;
        _warningElapsed = 0f;

        if (warningUIRoot &&
            warningUIRoot != transform &&
            warningUIRoot != visual)
        {
            warningUIRoot.gameObject.SetActive(false);
        }
    }

    private void OnDisable()
    {
        ResetWarningUI();
    }

    // =========================================================
    // NATURAL REST ROTATION
    // =========================================================

    private Quaternion BuildNaturalRestRotation()
    {
        // Uzun ekseni zemine paralel olacak sekilde yatir.
        Vector3 longAxisInVisual =
            GetLongAxisInVisualSpace();

        if (longAxisInVisual.sqrMagnitude < 0.0001f)
        {
            longAxisInVisual = Vector3.right;
        }

        longAxisInVisual.Normalize();

        Vector2 planar = Random.insideUnitCircle.normalized;

        if (planar.sqrMagnitude < 0.0001f)
        {
            planar = Vector2.right;
        }

        Vector3 targetGroundDir = new Vector3(
            planar.x,
            0f,
            planar.y
        ).normalized;

        Quaternion layFlat = Quaternion.FromToRotation(
            longAxisInVisual,
            targetGroundDir
        );

        // Biraz kendi ekseni etrafinda varyasyon
        float twist = Random.Range(
            extraTwistMin,
            extraTwistMax
        );

        layFlat =
            Quaternion.AngleAxis(twist, targetGroundDir) *
            layFlat;

        return layFlat;
    }

    // =========================================================
    // LONG AXIS
    // =========================================================

    private Vector3 GetLongAxisInVisualSpace()
    {
        if (!hitCollider || !visual)
            return Vector3.right;

        Vector3 axisLocalToCollider = Vector3.right;

        if (hitCollider is CapsuleCollider capsule)
        {
            axisLocalToCollider = capsule.direction switch
            {
                0 => Vector3.right,
                1 => Vector3.up,
                2 => Vector3.forward,
                _ => Vector3.up
            };
        }
        else if (hitCollider is BoxCollider box)
        {
            Vector3 s = box.size;

            if (s.x >= s.y && s.x >= s.z)
            {
                axisLocalToCollider = Vector3.right;
            }
            else if (s.y >= s.x && s.y >= s.z)
            {
                axisLocalToCollider = Vector3.up;
            }
            else
            {
                axisLocalToCollider = Vector3.forward;
            }
        }
        else
        {
            axisLocalToCollider = Vector3.right;
        }

        Vector3 worldAxis =
            hitCollider.transform.TransformDirection(
                axisLocalToCollider
            );

        Vector3 visualAxis =
            visual.InverseTransformDirection(worldAxis);

        return visualAxis.normalized;
    }

    // =========================================================
    // BOTTOM OFFSET
    // =========================================================

    private float GetBottomOffsetLocal(
        Quaternion visualLocalRotation)
    {
        Vector3[] pts =
            GetColliderSamplePointsInVisualSpace();

        if (pts == null || pts.Length == 0)
            return 0f;

        float minY = float.PositiveInfinity;

        for (int i = 0; i < pts.Length; i++)
        {
            Vector3 rotated =
                visualLocalRotation * pts[i];

            if (rotated.y < minY)
            {
                minY = rotated.y;
            }
        }

        return -minY;
    }

    // =========================================================
    // COLLIDER SAMPLE POINTS
    // =========================================================

    private Vector3[] GetColliderSamplePointsInVisualSpace()
    {
        if (!hitCollider || !visual)
            return null;

        if (hitCollider is BoxCollider box)
        {
            return GetBoxPointsInVisualSpace(box);
        }

        if (hitCollider is SphereCollider sphere)
        {
            return GetSpherePointsInVisualSpace(sphere);
        }

        if (hitCollider is CapsuleCollider capsule)
        {
            return GetCapsulePointsInVisualSpace(capsule);
        }

        // Fallback
        return new[]
        {
            visual.InverseTransformPoint(
                hitCollider.bounds.center +
                Vector3.down * hitCollider.bounds.extents.y
            ),

            visual.InverseTransformPoint(
                hitCollider.bounds.center +
                Vector3.up * hitCollider.bounds.extents.y
            ),
        };
    }

    // =========================================================
    // BOX COLLIDER POINTS
    // =========================================================

    private Vector3[] GetBoxPointsInVisualSpace(
        BoxCollider box)
    {
        Vector3 c = box.center;
        Vector3 e = box.size * 0.5f;

        Vector3[] localPts =
        {
            c + new Vector3(-e.x, -e.y, -e.z),
            c + new Vector3(-e.x, -e.y,  e.z),
            c + new Vector3( e.x, -e.y, -e.z),
            c + new Vector3( e.x, -e.y,  e.z),

            c + new Vector3(-e.x,  e.y, -e.z),
            c + new Vector3(-e.x,  e.y,  e.z),
            c + new Vector3( e.x,  e.y, -e.z),
            c + new Vector3( e.x,  e.y,  e.z),
        };

        return ToVisualSpace(
            box.transform,
            localPts
        );
    }

    // =========================================================
    // SPHERE COLLIDER POINTS
    // =========================================================

    private Vector3[] GetSpherePointsInVisualSpace(
        SphereCollider sphere)
    {
        Vector3 c = sphere.center;
        float r = sphere.radius;

        Vector3[] localPts =
        {
            c + Vector3.down * r,
            c + Vector3.up * r,
            c + Vector3.left * r,
            c + Vector3.right * r,
            c + Vector3.forward * r,
            c + Vector3.back * r
        };

        return ToVisualSpace(
            sphere.transform,
            localPts
        );
    }

    // =========================================================
    // CAPSULE COLLIDER POINTS
    // =========================================================

    private Vector3[] GetCapsulePointsInVisualSpace(
        CapsuleCollider capsule)
    {
        Vector3 c = capsule.center;
        float r = capsule.radius;

        float half = Mathf.Max(
            0f,
            capsule.height * 0.5f - r
        );

        Vector3 axis = capsule.direction switch
        {
            0 => Vector3.right,
            1 => Vector3.up,
            2 => Vector3.forward,
            _ => Vector3.up
        };

        Vector3 p1 = c + axis * half;
        Vector3 p2 = c - axis * half;

        Vector3 sideA;
        Vector3 sideB;

        if (Mathf.Abs(
            Vector3.Dot(axis, Vector3.up)) > 0.9f)
        {
            sideA = Vector3.right;
            sideB = Vector3.forward;
        }
        else
        {
            sideA = Vector3.up;
            sideB = Vector3.Cross(
                axis,
                sideA
            ).normalized;
        }

        Vector3[] localPts =
        {
            p1 + axis * r,
            p2 - axis * r,

            p1 + sideA * r,
            p1 - sideA * r,

            p1 + sideB * r,
            p1 - sideB * r,

            p2 + sideA * r,
            p2 - sideA * r,

            p2 + sideB * r,
            p2 - sideB * r
        };

        return ToVisualSpace(
            capsule.transform,
            localPts
        );
    }

    // =========================================================
    // CONVERT POINTS TO VISUAL SPACE
    // =========================================================

    private Vector3[] ToVisualSpace(
        Transform source,
        Vector3[] sourceLocalPoints)
    {
        Vector3[] result =
            new Vector3[sourceLocalPoints.Length];

        for (int i = 0; i < sourceLocalPoints.Length; i++)
        {
            Vector3 world = source.TransformPoint(
                sourceLocalPoints[i]
            );

            result[i] = visual.InverseTransformPoint(world);
        }

        return result;
    }
}
*/



using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(PooledItem))]
public class AudienceProjectile : MonoBehaviour
{
    // =========================================================
    // REFERENCES
    // =========================================================

    [Header("Refs")]
    [SerializeField] private Transform visual;
    [SerializeField] private Collider hitCollider;
    [SerializeField] private TrailRenderer trail;


    // =========================================================
    // WARNING UI REFERENCES
    // =========================================================

    [Header("Landing Warning UI - References")]

    [SerializeField] private Transform warningUIRoot;

    [SerializeField] private Animator warningAnimator;

    [Tooltip("Circle_1 objesini ata.")]
    [SerializeField] private Transform warningAlignmentReference;


    // =========================================================
    // WARNING UI POSITION
    // =========================================================

    [Header("Landing Warning UI - Position")]

    [SerializeField]
    private Vector3 warningLocalOffset =
        new Vector3(0f, 0.05f, 0f);

    [SerializeField] private bool keepWarningAligned = true;

    [SerializeField] private bool showOnFirstImpact = true;


    // =========================================================
    // CURVED WORLD - AUTOMATIC
    // =========================================================

    [Header("Curved World - Automatic")]

    [Tooltip("Shader'in anlik global degerlerini kullan.")]
    [SerializeField] private bool useCurvedWorld = true;

    [Tooltip("Bos birakilirsa Main Camera kullanilir.")]
    [SerializeField] private Camera curvedWorldCamera;

    // WorldCurveController ile BIREBIR ayni isimler.
    // 'Strenght' yazimi bilerek korunuyor.

    private static readonly int SideCurveID =
        Shader.PropertyToID("_SideWayStrenght");

    private static readonly int BackCurveID =
        Shader.PropertyToID("_BackWardsStrenght");

    private Transform _curvedCameraTransform;


    // =========================================================
    // WARNING UI ANIMATION
    // =========================================================

    [Header("Landing Warning UI - Animation")]

    [Min(0.1f)]
    [SerializeField] private float warningAnimationSpeed = 1.8f;

    [Min(0.01f)]
    [SerializeField] private float warningSizeMultiplier = 1.35f;

    [SerializeField] private string warningShowTrigger = "Show";
    [SerializeField] private string warningHideTrigger = "Hide";

    [Tooltip("0 = Pool'a donene kadar gorunur.")]
    [Min(0f)]
    [SerializeField] private float warningVisibleDuration = 0f;

    [Min(0f)]
    [SerializeField] private float warningHideDuration = 0.25f;


    // =========================================================
    // ORIGINAL PROJECTILE SETTINGS
    // =========================================================

    [Header("Spin While Flying (deg/sec)")]

    [SerializeField]
    private Vector3 spinDegPerSec =
        new Vector3(0f, 720f, 360f);

    [Header("Flight")]

    [SerializeField] private float landingLocalYOffset = 0f;

    [Header("Settle")]

    [SerializeField] private float settleDuration = 0.18f;
    [SerializeField] private float bounceHeight = 0.08f;

    [Header("Final Rest Rotation")]

    [SerializeField] private float extraTwistMin = -20f;
    [SerializeField] private float extraTwistMax = 20f;


    // =========================================================
    // FLIGHT DATA
    // =========================================================

    private Vector3 _startLocal;
    private Vector3 _controlLocal;
    private Vector3 _endLocal;

    private float _t;
    private float _dur;
    private bool _flying;


    // =========================================================
    // SETTLE DATA
    // =========================================================

    private bool _settling;
    private float _settleT;

    private Vector3 _impactPos;
    private Vector3 _finalPos;

    private Quaternion _impactRot;
    private Quaternion _finalRot;


    // =========================================================
    // WARNING DATA
    // =========================================================

    private bool _warningVisible;
    private bool _warningHiding;

    private float _warningElapsed;

    private Vector3 _warningOriginalScale = Vector3.one;


    // =========================================================
    // INITIALIZATION
    // =========================================================

    private void Reset()
    {
        if (!visual && transform.childCount > 0)
            visual = transform.GetChild(0);

        if (!hitCollider)
            hitCollider = GetComponentInChildren<Collider>(true);

        if (!trail)
            trail = GetComponentInChildren<TrailRenderer>(true);
    }

    private void Awake()
    {
        if (warningUIRoot)
        {
            _warningOriginalScale =
                warningUIRoot.localScale;
        }

        ResolveCurvedCamera();
    }

    private void OnEnable()
    {
        _flying = false;
        _settling = false;

        _t = 0f;
        _settleT = 0f;

        ResetWarningUI();

        if (visual)
        {
            visual.localPosition = Vector3.zero;
            visual.localRotation = Quaternion.identity;
        }

        if (hitCollider)
            hitCollider.enabled = false;

        if (trail)
        {
            trail.Clear();
            trail.emitting = true;
        }
    }


    // =========================================================
    // CAMERA CACHE
    // =========================================================


    private void ResolveCurvedCamera()
    {
        // Kamera zaten atanmışsa tekrar arama.
        if (curvedWorldCamera == null)
        {
            // Öncelikle Main Camera'yı bul.
            curvedWorldCamera = Camera.main;

            // MainCamera tag'i yoksa sahnedeki kamerayı bul.
            if (curvedWorldCamera == null)
            {
                curvedWorldCamera =
                    FindFirstObjectByType<Camera>();
            }
        }

        // Bulunan kameranın Transform'unu sakla.
        _curvedCameraTransform = curvedWorldCamera != null
            ? curvedWorldCamera.transform
            : null;
    }



    // =========================================================
    // THROW
    // =========================================================

    public void BeginThrowWorld(
        Vector3 startWorld,
        Vector3 endWorld,
        float duration,
        float arcHeight)
    {
        if (!visual)
            return;

        _dur = Mathf.Max(0.05f, duration);

        _t = 0f;
        _flying = true;
        _settling = false;

        ResetWarningUI();

        _startLocal =
            transform.InverseTransformPoint(startWorld);

        _endLocal =
            transform.InverseTransformPoint(endWorld);

        // Z hareketi WorldScrollMover tarafindan yapiliyor.
        _startLocal.z = 0f;
        _endLocal.z = 0f;

        Vector3 mid =
            (_startLocal + _endLocal) * 0.5f;

        _controlLocal =
            mid + Vector3.up * arcHeight;

        if (hitCollider)
            hitCollider.enabled = false;

        if (trail)
        {
            trail.Clear();
            trail.emitting = true;
        }

        visual.localPosition = _startLocal;
        visual.localRotation = Random.rotation;
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (visual)
        {
            if (_flying)
            {
                UpdateFlight();
            }
            else if (_settling)
            {
                UpdateSettle();
            }
        }

        UpdateWarningTimer(Time.deltaTime);
    }


    // =========================================================
    // LATE UPDATE
    // =========================================================

    private void LateUpdate()
    {
        if (!keepWarningAligned)
            return;

        if (!_warningVisible && !_warningHiding)
            return;

        AlignWarningToLanding();
    }


    // =========================================================
    // FLIGHT
    // =========================================================

    private void UpdateFlight()
    {
        _t += Time.deltaTime / _dur;

        float t = Mathf.Clamp01(_t);

        Vector3 a = Vector3.Lerp(
            _startLocal,
            _controlLocal,
            t
        );

        Vector3 b = Vector3.Lerp(
            _controlLocal,
            _endLocal,
            t
        );

        Vector3 p = Vector3.Lerp(a, b, t);

        visual.localPosition = p;

        visual.localRotation *= Quaternion.Euler(
            spinDegPerSec * Time.deltaTime
        );

        if (t >= 1f)
        {
            _flying = false;
            StartSettle();
        }
    }


    // =========================================================
    // START SETTLE
    // =========================================================

    private void StartSettle()
    {
        _settling = true;
        _settleT = 0f;

        _impactRot = visual.localRotation;
        _finalRot = BuildNaturalRestRotation();

        float impactBottomOffset =
            GetBottomOffsetLocal(_impactRot);

        float finalBottomOffset =
            GetBottomOffsetLocal(_finalRot);

        _impactPos =
            _endLocal +
            Vector3.up *
            (impactBottomOffset + landingLocalYOffset);

        _finalPos =
            _endLocal +
            Vector3.up *
            (finalBottomOffset + landingLocalYOffset);

        visual.localPosition = _impactPos;

        if (showOnFirstImpact)
        {
            ShowLandingWarning();
        }
    }


    // =========================================================
    // UPDATE SETTLE
    // =========================================================

    private void UpdateSettle()
    {
        _settleT += Time.deltaTime /
            Mathf.Max(0.01f, settleDuration);

        float s = Mathf.Clamp01(_settleT);

        visual.localRotation = Quaternion.Slerp(
            _impactRot,
            _finalRot,
            s
        );

        Vector3 basePos = Vector3.Lerp(
            _impactPos,
            _finalPos,
            s
        );

        float bounce =
            Mathf.Sin(s * Mathf.PI) *
            (1f - s) *
            bounceHeight;

        visual.localPosition =
            basePos + Vector3.up * bounce;

        if (s >= 1f)
        {
            _settling = false;

            visual.localPosition = _finalPos;
            visual.localRotation = _finalRot;

            if (hitCollider)
                hitCollider.enabled = true;

            if (trail)
                trail.emitting = false;

            if (!showOnFirstImpact)
            {
                ShowLandingWarning();
            }
        }
    }


    // =========================================================
    // CURVED WORLD - LIVE SHADER VALUES
    // =========================================================

    private Vector3 ApplyCurvedWorld(Vector3 worldPosition)
    {
        if (!useCurvedWorld)
            return worldPosition;

        if (!_curvedCameraTransform)
            return worldPosition;

        // WorldCurveController tarafindan yazilan
        // GUNCEL global shader degerlerini oku.
        //
        // Shader.GetGlobalFloat GPU'dan veri cekmez.
        // Unity'nin global shader property degerini okur.

        float sideStrength =
            Shader.GetGlobalFloat(SideCurveID);

        float backwardStrength =
            Shader.GetGlobalFloat(BackCurveID);

        // Shader Graph matematiksel karsiligi:
        //
        // Position(World) - Camera Position
        // Split Z
        // Power 2
        // Multiply Strength
        // Add World Position

        float distanceZ =
            worldPosition.z -
            _curvedCameraTransform.position.z;

        float distanceSquared =
            distanceZ * distanceZ;

        worldPosition.x +=
            sideStrength * distanceSquared;

        worldPosition.y +=
            backwardStrength * distanceSquared;

        return worldPosition;
    }


    // =========================================================
    // WARNING - TARGET POSITION
    // =========================================================

    private Vector3 GetWarningLandingWorldPosition()
    {
        Vector3 localGroundPoint =
            _endLocal +
            Vector3.up * landingLocalYOffset +
            warningLocalOffset;

        // Root, WorldScrollMover ile geriye ilerliyor.
        // Bu nedenle guncel world pozisyonu hesaplanir.

        Vector3 worldGroundPoint =
            transform.TransformPoint(localGroundPoint);

        return ApplyCurvedWorld(worldGroundPoint);
    }


    // =========================================================
    // WARNING - ALIGNMENT REFERENCE
    // =========================================================

    private Transform GetWarningAlignmentReference()
    {
        if (!warningUIRoot)
            return null;

        if (warningAlignmentReference &&
            warningAlignmentReference.IsChildOf(warningUIRoot))
        {
            return warningAlignmentReference;
        }

        if (warningAnimator &&
            warningAnimator.transform.IsChildOf(warningUIRoot))
        {
            return warningAnimator.transform;
        }

        return warningUIRoot;
    }


    // =========================================================
    // WARNING - WORLD POSITION ALIGNMENT
    // =========================================================

    private void AlignWarningToLanding()
    {
        if (!warningUIRoot)
            return;

        if (!warningUIRoot.gameObject.activeSelf)
            return;

        Transform alignmentReference =
            GetWarningAlignmentReference();

        if (!alignmentReference)
            return;

        // Anlik shader egiligine gore duzeltilmis nokta.
        Vector3 targetWorld =
            GetWarningLandingWorldPosition();

        // Circle_1 objesinin world pozisyonu.
        Vector3 currentCenterWorld =
            alignmentReference.position;

        Vector3 correction =
            targetWorld - currentCenterWorld;

        if (correction.sqrMagnitude < 0.00000001f)
            return;

        // Animator child transformlarini degistirmiyoruz.
        // Sadece Canvas root pozisyonunu duzeltiyoruz.

        warningUIRoot.position += correction;
    }


    // =========================================================
    // WARNING - SHOW
    // =========================================================

    private void ShowLandingWarning()
    {
        if (!warningUIRoot)
            return;

        if (warningUIRoot == transform ||
            warningUIRoot == visual)
        {
            return;
        }

        if (_warningVisible || _warningHiding)
            return;

        // Camera Awake sirasinda hazir olmayabilir.
        if (useCurvedWorld && !_curvedCameraTransform)
        {
            ResolveCurvedCamera();
        }

        warningUIRoot.gameObject.SetActive(true);

        // Prefabin orijinal scale degeri korunur.
        warningUIRoot.localScale =
            _warningOriginalScale *
            Mathf.Max(0.01f, warningSizeMultiplier);

        warningUIRoot.position =
            GetWarningLandingWorldPosition();

        if (warningAnimator)
        {
            // Pool'dan gelen eski animation state'ini
            // temizle ve yeniden baslat.
            warningAnimator.Rebind();
            warningAnimator.Update(0f);

            warningAnimator.speed =
                Mathf.Max(0.1f, warningAnimationSpeed);

            if (!string.IsNullOrEmpty(warningHideTrigger))
            {
                warningAnimator.ResetTrigger(
                    warningHideTrigger
                );
            }

            if (!string.IsNullOrEmpty(warningShowTrigger))
            {
                warningAnimator.ResetTrigger(
                    warningShowTrigger
                );

                warningAnimator.SetTrigger(
                    warningShowTrigger
                );
            }
        }

        AlignWarningToLanding();

        _warningVisible = true;
        _warningHiding = false;
        _warningElapsed = 0f;
    }


    // =========================================================
    // WARNING - TIMER
    // =========================================================

    private void UpdateWarningTimer(float dt)
    {
        if (!_warningVisible && !_warningHiding)
            return;

        if (_warningVisible)
        {
            if (warningVisibleDuration <= 0f)
                return;

            _warningElapsed += dt;

            if (_warningElapsed < warningVisibleDuration)
                return;

            _warningVisible = false;
            _warningHiding = true;
            _warningElapsed = 0f;

            if (warningAnimator &&
                !string.IsNullOrEmpty(warningHideTrigger))
            {
                if (!string.IsNullOrEmpty(warningShowTrigger))
                {
                    warningAnimator.ResetTrigger(
                        warningShowTrigger
                    );
                }

                warningAnimator.SetTrigger(
                    warningHideTrigger
                );
            }
            else
            {
                _warningHiding = false;

                if (warningUIRoot)
                {
                    warningUIRoot.gameObject.SetActive(false);
                }
            }
        }
        else if (_warningHiding)
        {
            _warningElapsed += dt;

            float actualHideDuration =
                warningHideDuration /
                Mathf.Max(0.1f, warningAnimationSpeed);

            if (_warningElapsed < actualHideDuration)
                return;

            _warningHiding = false;

            if (warningUIRoot)
            {
                warningUIRoot.gameObject.SetActive(false);
            }
        }
    }


    // =========================================================
    // WARNING - RESET
    // =========================================================

    private void ResetWarningUI()
    {
        _warningVisible = false;
        _warningHiding = false;
        _warningElapsed = 0f;

        if (!warningUIRoot)
            return;

        if (warningUIRoot == transform ||
            warningUIRoot == visual)
            return;

        warningUIRoot.localScale = _warningOriginalScale;
        warningUIRoot.gameObject.SetActive(false);
    }


    // =========================================================
    // DISABLE
    // =========================================================

    private void OnDisable()
    {
        ResetWarningUI();
    }


    // =========================================================
    // NATURAL REST ROTATION
    // =========================================================

    private Quaternion BuildNaturalRestRotation()
    {
        Vector3 longAxisInVisual =
            GetLongAxisInVisualSpace();

        if (longAxisInVisual.sqrMagnitude < 0.0001f)
            longAxisInVisual = Vector3.right;

        longAxisInVisual.Normalize();

        Vector2 planar = Random.insideUnitCircle.normalized;

        if (planar.sqrMagnitude < 0.0001f)
            planar = Vector2.right;

        Vector3 targetGroundDir = new Vector3(
            planar.x,
            0f,
            planar.y
        ).normalized;

        Quaternion layFlat = Quaternion.FromToRotation(
            longAxisInVisual,
            targetGroundDir
        );

        float twist = Random.Range(
            extraTwistMin,
            extraTwistMax
        );

        layFlat =
            Quaternion.AngleAxis(twist, targetGroundDir) *
            layFlat;

        return layFlat;
    }


    // =========================================================
    // LONG AXIS
    // =========================================================

    private Vector3 GetLongAxisInVisualSpace()
    {
        if (!hitCollider || !visual)
            return Vector3.right;

        Vector3 axisLocalToCollider = Vector3.right;

        if (hitCollider is CapsuleCollider capsule)
        {
            axisLocalToCollider = capsule.direction switch
            {
                0 => Vector3.right,
                1 => Vector3.up,
                2 => Vector3.forward,
                _ => Vector3.up
            };
        }
        else if (hitCollider is BoxCollider box)
        {
            Vector3 s = box.size;

            if (s.x >= s.y && s.x >= s.z)
                axisLocalToCollider = Vector3.right;
            else if (s.y >= s.x && s.y >= s.z)
                axisLocalToCollider = Vector3.up;
            else
                axisLocalToCollider = Vector3.forward;
        }
        else
        {
            axisLocalToCollider = Vector3.right;
        }

        Vector3 worldAxis =
            hitCollider.transform.TransformDirection(
                axisLocalToCollider
            );

        Vector3 visualAxis =
            visual.InverseTransformDirection(worldAxis);

        return visualAxis.normalized;
    }


    // =========================================================
    // BOTTOM OFFSET
    // =========================================================

    private float GetBottomOffsetLocal(
        Quaternion visualLocalRotation)
    {
        Vector3[] pts =
            GetColliderSamplePointsInVisualSpace();

        if (pts == null || pts.Length == 0)
            return 0f;

        float minY = float.PositiveInfinity;

        for (int i = 0; i < pts.Length; i++)
        {
            Vector3 rotated =
                visualLocalRotation * pts[i];

            if (rotated.y < minY)
                minY = rotated.y;
        }

        return -minY;
    }


    // =========================================================
    // COLLIDER SAMPLE POINTS
    // =========================================================

    private Vector3[] GetColliderSamplePointsInVisualSpace()
    {
        if (!hitCollider || !visual)
            return null;

        if (hitCollider is BoxCollider box)
            return GetBoxPointsInVisualSpace(box);

        if (hitCollider is SphereCollider sphere)
            return GetSpherePointsInVisualSpace(sphere);

        if (hitCollider is CapsuleCollider capsule)
            return GetCapsulePointsInVisualSpace(capsule);

        return new[]
        {
            visual.InverseTransformPoint(
                hitCollider.bounds.center +
                Vector3.down * hitCollider.bounds.extents.y
            ),

            visual.InverseTransformPoint(
                hitCollider.bounds.center +
                Vector3.up * hitCollider.bounds.extents.y
            )
        };
    }


    // =========================================================
    // BOX COLLIDER POINTS
    // =========================================================

    private Vector3[] GetBoxPointsInVisualSpace(
        BoxCollider box)
    {
        Vector3 c = box.center;
        Vector3 e = box.size * 0.5f;

        Vector3[] localPts =
        {
            c + new Vector3(-e.x, -e.y, -e.z),
            c + new Vector3(-e.x, -e.y,  e.z),
            c + new Vector3( e.x, -e.y, -e.z),
            c + new Vector3( e.x, -e.y,  e.z),

            c + new Vector3(-e.x,  e.y, -e.z),
            c + new Vector3(-e.x,  e.y,  e.z),
            c + new Vector3( e.x,  e.y, -e.z),
            c + new Vector3( e.x,  e.y,  e.z)
        };

        return ToVisualSpace(
            box.transform,
            localPts
        );
    }


    // =========================================================
    // SPHERE COLLIDER POINTS
    // =========================================================

    private Vector3[] GetSpherePointsInVisualSpace(
        SphereCollider sphere)
    {
        Vector3 c = sphere.center;
        float r = sphere.radius;

        Vector3[] localPts =
        {
            c + Vector3.down * r,
            c + Vector3.up * r,
            c + Vector3.left * r,
            c + Vector3.right * r,
            c + Vector3.forward * r,
            c + Vector3.back * r
        };

        return ToVisualSpace(
            sphere.transform,
            localPts
        );
    }


    // =========================================================
    // CAPSULE COLLIDER POINTS
    // =========================================================

    private Vector3[] GetCapsulePointsInVisualSpace(
        CapsuleCollider capsule)
    {
        Vector3 c = capsule.center;
        float r = capsule.radius;

        float half = Mathf.Max(
            0f,
            capsule.height * 0.5f - r
        );

        Vector3 axis = capsule.direction switch
        {
            0 => Vector3.right,
            1 => Vector3.up,
            2 => Vector3.forward,
            _ => Vector3.up
        };

        Vector3 p1 = c + axis * half;
        Vector3 p2 = c - axis * half;

        Vector3 sideA;
        Vector3 sideB;

        if (Mathf.Abs(
            Vector3.Dot(axis, Vector3.up)) > 0.9f)
        {
            sideA = Vector3.right;
            sideB = Vector3.forward;
        }
        else
        {
            sideA = Vector3.up;
            sideB = Vector3.Cross(
                axis,
                sideA
            ).normalized;
        }

        Vector3[] localPts =
        {
            p1 + axis * r,
            p2 - axis * r,

            p1 + sideA * r,
            p1 - sideA * r,

            p1 + sideB * r,
            p1 - sideB * r,

            p2 + sideA * r,
            p2 - sideA * r,

            p2 + sideB * r,
            p2 - sideB * r
        };

        return ToVisualSpace(
            capsule.transform,
            localPts
        );
    }


    // =========================================================
    // CONVERT POINTS TO VISUAL SPACE
    // =========================================================

    private Vector3[] ToVisualSpace(
        Transform source,
        Vector3[] sourceLocalPoints)
    {
        Vector3[] result =
            new Vector3[sourceLocalPoints.Length];

        for (int i = 0; i < sourceLocalPoints.Length; i++)
        {
            Vector3 world =
                source.TransformPoint(sourceLocalPoints[i]);

            result[i] =
                visual.InverseTransformPoint(world);
        }

        return result;
    }
}
