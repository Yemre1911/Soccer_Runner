using UnityEngine;

/// <summary>
/// Sahnedeki mevcut CFXR WOW / WHAM efektlerini yeniden kullanır.
/// Efektler ekran ortasında bir panel açmak yerine karakterin başının sağında veya
/// solunda, lane-change yönüne göre belirir.
/// </summary>
public class NearMissUIPresenter : MonoBehaviour
{
    [SerializeField] private PlayerNearMissReceiver receiver;
    [SerializeField] private GameObject singlePopup;
    [SerializeField] private GameObject doublePopup;

    private Transform _playerAnchor;
    private Vector3 _singleBasePosition;
    private Vector3 _doubleBasePosition;
    private Quaternion _singleBaseRotation;
    private Quaternion _doubleBaseRotation;
    private bool _prepared;

    private void Awake()
    {
        if (receiver == null)
        {
#if UNITY_2022_1_OR_NEWER
            receiver = FindFirstObjectByType<PlayerNearMissReceiver>();
#else
            receiver = FindObjectOfType<PlayerNearMissReceiver>();
#endif
        }

        PrepareExistingEffects();
    }

    private void OnEnable()
    {
        if (!_prepared) PrepareExistingEffects();
        if (receiver != null) receiver.OnNearMiss += HandleNearMiss;
    }

    private void OnDisable()
    {
        if (receiver != null) receiver.OnNearMiss -= HandleNearMiss;
    }

    private void PrepareExistingEffects()
    {
        if (singlePopup == null && doublePopup == null) return;

        Transform sourceParent = singlePopup != null
            ? singlePopup.transform.parent
            : doublePopup.transform.parent;

        // Sahnedeki VFX parent'ı disabled. Popup'ları Player_Root'a taşıyarak yalnızca
        // NearMiss efektlerini aktif ediyor, parent altındaki diğer test VFX'lerini açmıyoruz.
        _playerAnchor = sourceParent != null && sourceParent.parent != null
            ? sourceParent.parent
            : sourceParent;

        if (singlePopup != null)
        {
            _singleBasePosition = singlePopup.transform.localPosition;
            _singleBaseRotation = singlePopup.transform.localRotation;
            ReparentKeepingLocal(singlePopup.transform, _playerAnchor, _singleBasePosition, _singleBaseRotation);
            singlePopup.SetActive(false);
        }

        if (doublePopup != null)
        {
            _doubleBasePosition = doublePopup.transform.localPosition;
            _doubleBaseRotation = doublePopup.transform.localRotation;
            ReparentKeepingLocal(doublePopup.transform, _playerAnchor, _doubleBasePosition, _doubleBaseRotation);
            doublePopup.SetActive(false);
        }

        _prepared = true;
    }

    private void HandleNearMiss(NearMissEvent e)
    {
        int side = e.Direction < 0 ? -1 : 1;

        if (e.Kind == NearMissKind.Double)
        {
            Stop(singlePopup);
            Play(doublePopup, side, _doubleBasePosition, _doubleBaseRotation);
        }
        else
        {
            Stop(doublePopup);
            Play(singlePopup, side, _singleBasePosition, _singleBaseRotation);
        }
    }

    private static void ReparentKeepingLocal(
        Transform popup,
        Transform newParent,
        Vector3 localPosition,
        Quaternion localRotation)
    {
        if (popup == null || newParent == null) return;

        popup.SetParent(newParent, false);
        popup.localPosition = localPosition;
        popup.localRotation = localRotation;
    }

    private static void Play(
        GameObject popup,
        int side,
        Vector3 basePosition,
        Quaternion baseRotation)
    {
        if (popup == null) return;

        popup.SetActive(false);

        Transform popupTransform = popup.transform;
        float horizontalOffset = Mathf.Max(1.9f, Mathf.Abs(basePosition.x));
        popupTransform.localPosition = new Vector3(
            horizontalOffset * side,
            basePosition.y,
            basePosition.z);

        Vector3 euler = baseRotation.eulerAngles;
        float signedYaw = Mathf.DeltaAngle(0f, euler.y);
        popupTransform.localRotation = Quaternion.Euler(
            euler.x,
            Mathf.Abs(signedYaw) * side,
            euler.z);

        popup.SetActive(true);

        ParticleSystem[] particles = popup.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < particles.Length; i++)
        {
            ParticleSystem particle = particles[i];
            particle.Clear(true);
            particle.Play(true);
        }

        Animator animator = popup.GetComponent<Animator>();
        if (animator != null)
            animator.Play(0, 0, 0f);
    }

    private static void Stop(GameObject popup)
    {
        if (popup != null && popup.activeSelf)
            popup.SetActive(false);
    }
}
