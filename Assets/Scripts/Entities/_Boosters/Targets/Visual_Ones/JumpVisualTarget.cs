using UnityEngine;

public class JumpVisualTarget : MonoBehaviour
{
    [Header("Visual Control")]

    [Tooltip(
        "Kapalıyken Jump booster 3D görseli " +
        "ve görsel animasyonları çalışmaz."
    )]
    [SerializeField]
    private bool enableJumpVisual = false;


    [Header("Refs")]
    [SerializeField]
    private GameObject shoesVisualRoot;


    [Header("Boing")]
    [SerializeField]
    private bool enableBoing = true;

    [SerializeField]
    private Transform boingRoot;

    [SerializeField]
    private float amplitude = 0.05f;

    [SerializeField]
    private float frequency = 8f;


    [Header("Optional animator slow")]
    [SerializeField]
    private Animator animator;

    [SerializeField]
    private float boostedAnimatorSpeedMultiplier = 0.9f;


    private Vector3 _initialLocalPos;

    private float _baseAnimatorSpeed = 1f;

    private bool _active;


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        if (!boingRoot)
        {
            boingRoot = transform;
        }


        _initialLocalPos =
            boingRoot.localPosition;


        if (animator)
        {
            _baseAnimatorSpeed =
                animator.speed;
        }


        // Oyun başında görsel kapalı.
        SetActiveVisual(false);
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        // Jump visual kapalıysa
        // bütün görsel animasyonları atla.
        if (!enableJumpVisual)
            return;


        if (!_active ||
            !enableBoing)
        {
            return;
        }


        Vector3 pos =
            _initialLocalPos;


        pos.y +=
            Mathf.Sin(
                Time.time * frequency
            ) * amplitude;


        boingRoot.localPosition =
            pos;
    }


    // =========================================================
    // VISUAL ACTIVATION
    // =========================================================

    public void SetActiveVisual(bool active)
    {
        // Inspector'dan görsel kapatılmışsa
        // booster efektinden gelen true komutu bile
        // objeyi aktifleştiremez.
        _active =
            enableJumpVisual && active;


        if (shoesVisualRoot)
        {
            shoesVisualRoot.SetActive(
                _active
            );
        }


        if (!_active && boingRoot)
        {
            boingRoot.localPosition =
                _initialLocalPos;
        }
    }


    // =========================================================
    // ANIMATOR BOOST STATE
    // =========================================================

    public void SetAnimatorBoostState(bool boosted)
    {
        if (!animator)
            return;


        // Görsel sistem kapalıysa
        // animator hızını da değiştirme.
        if (!enableJumpVisual)
        {
            animator.speed =
                _baseAnimatorSpeed;

            return;
        }


        animator.speed =
            boosted
                ? _baseAnimatorSpeed *
                  boostedAnimatorSpeedMultiplier
                : _baseAnimatorSpeed;
    }
}