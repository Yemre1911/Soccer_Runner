/*using UnityEngine;

public class InfiniteRoad : MonoBehaviour
{
    [Header("Length")]
    [SerializeField] private Renderer lengthRenderer;
    [SerializeField] private float manualLength = 0f;

    [Header("Loop")]
    [SerializeField] private bool recycleEnabled = true;
    [SerializeField] private int totalPlanes = 4;

    private float _planeLength;

    public float PlaneLength => _planeLength;
    public bool RecycleEnabled => recycleEnabled;

    private void Awake()
    {
        CacheLength();
    }

    private void Start()
    {
        CacheLength();
    }

    private void Update()
    {
        if (GameManager.Instance == null) return;

        float currentSpeed = GameManager.Instance.CurrentSpeed;
        transform.Translate(Vector3.back * currentSpeed * Time.deltaTime, Space.World);

        if (recycleEnabled && transform.position.z <= -_planeLength)
        {
            Vector3 newPos = transform.position;
            newPos.z += _planeLength * totalPlanes;
            transform.position = newPos;
        }
    }

    public void SetRecycleEnabled(bool enabled)
    {
        recycleEnabled = enabled;
    }

    public void SetTotalPlanes(int count)
    {
        totalPlanes = Mathf.Max(1, count);
    }

    private void CacheLength()
    {
        if (manualLength > 0f)
        {
            _planeLength = manualLength;
            return;
        }

        if (lengthRenderer == null)
            lengthRenderer = GetComponentInChildren<Renderer>();

        if (lengthRenderer != null)
            _planeLength = lengthRenderer.bounds.size.z;

        if (_planeLength <= 0f)
            _planeLength = 1f;
    }
}*/

using System.Collections.Generic;
using UnityEngine;

public class InfiniteRoad : MonoBehaviour
{
    [Header("Length")]
    [SerializeField] private Renderer lengthRenderer;
    [SerializeField] private float manualLength = 0f;

    [Header("Loop")]
    [SerializeField] private bool recycleEnabled = true;

    // Eski Inspector değerinin kaybolmaması için duruyor.
    [SerializeField] private int totalPlanes = 4;

    [Header("Seam Fix")]
    [Tooltip(
        "Yol parçalarının birleşim yerinde görünür çizgi oluşmasını önlemek için " +
        "parçaları çok hafif üst üste bindirir. 0.02 - 0.05 önerilir."
    )]
    [SerializeField] private float seamOverlap = 0.03f;


    private float _planeLength;


    private static readonly List<InfiniteRoad> ActiveRoads =
        new List<InfiniteRoad>();


    public float PlaneLength => _planeLength;
    public bool RecycleEnabled => recycleEnabled;


    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticData()
    {
        ActiveRoads.Clear();
    }


    private void Awake()
    {
        CacheLength();
    }


    private void OnEnable()
    {
        if (!ActiveRoads.Contains(this))
        {
            ActiveRoads.Add(this);
        }

        CacheLength();
    }


    private void OnDisable()
    {
        ActiveRoads.Remove(this);
    }


    private void Start()
    {
        CacheLength();
    }


    private void Update()
    {
        if (GameManager.Instance == null)
            return;


        float currentSpeed =
            GameManager.Instance.CurrentSpeed;


        transform.Translate(
            Vector3.back *
            currentSpeed *
            Time.deltaTime,
            Space.World
        );
    }


    private void LateUpdate()
    {
        if (!recycleEnabled)
            return;

        if (_planeLength <= 0f)
            return;


        /*
         * Yol tamamen geriye geldiğinde
         * tekrar en öndeki parçaya gönder.
         */
        if (transform.position.z <= -_planeLength)
        {
            RecycleToFront();
        }
    }


    private void RecycleToFront()
    {
        InfiniteRoad frontMost =
            FindFrontMostLoopingRoad();


        if (frontMost == null)
            return;


        SnapAfter(frontMost);
    }


    /// <summary>
    /// Bu road parçasını verilen road parçasının hemen
    /// arkasına/önüne yerleştirir.
    ///
    /// seamOverlap sayesinde geometriler çok hafif
    /// üst üste bindirilir ve tek piksellik boşluk/seam
    /// oluşması engellenir.
    /// </summary>
    public void SnapAfter(
        InfiniteRoad previous,
        float zOffset = 0f)
    {
        if (previous == null)
            return;


        /*
         * Önceki parçanın gerçek +Z kenarı.
         */
        float previousFrontEdge =
            previous.GetFrontEdgeZ();


        /*
         * Bizim gerçek -Z kenarımız.
         */
        float currentBackEdge =
            GetBackEdgeZ();


        /*
         * Kritik seam fix:
         *
         * Tam kenar kenara koymak yerine,
         * çok hafif iç içe geçiriyoruz.
         *
         * Örnek:
         *
         * previous edge = 40
         *
         * Normal:
         * current edge = 40
         *
         * Yeni:
         * current edge = 39.97
         *
         * 0.03 unit overlap.
         */
        float targetBackEdge =
            previousFrontEdge
            + zOffset
            - seamOverlap;


        float delta =
            targetBackEdge -
            currentBackEdge;


        Vector3 position =
            transform.position;


        position.z += delta;


        transform.position =
            position;
    }


    /// <summary>
    /// Yol parçasının gerçek +Z kenarı.
    /// </summary>
    public float GetFrontEdgeZ()
    {
        if (lengthRenderer != null &&
            manualLength <= 0f)
        {
            return lengthRenderer.bounds.max.z;
        }


        return transform.position.z +
               (_planeLength * 0.5f);
    }


    /// <summary>
    /// Yol parçasının gerçek -Z kenarı.
    /// </summary>
    public float GetBackEdgeZ()
    {
        if (lengthRenderer != null &&
            manualLength <= 0f)
        {
            return lengthRenderer.bounds.min.z;
        }


        return transform.position.z -
               (_planeLength * 0.5f);
    }


    private InfiniteRoad FindFrontMostLoopingRoad()
    {
        InfiniteRoad frontMost = null;

        float highestFrontEdge =
            float.MinValue;


        for (int i = 0;
             i < ActiveRoads.Count;
             i++)
        {
            InfiniteRoad road =
                ActiveRoads[i];


            if (road == null)
                continue;

            if (road == this)
                continue;

            if (!road.isActiveAndEnabled)
                continue;

            /*
             * Ending road normal loop sırasında
             * aday olmamalı.
             */
            if (!road.recycleEnabled)
                continue;


            float frontEdge =
                road.GetFrontEdgeZ();


            if (frontEdge > highestFrontEdge)
            {
                highestFrontEdge =
                    frontEdge;

                frontMost =
                    road;
            }
        }


        return frontMost;
    }


    public void SetRecycleEnabled(bool enabled)
    {
        recycleEnabled = enabled;
    }


    public void SetTotalPlanes(int count)
    {
        totalPlanes =
            Mathf.Max(1, count);
    }


    private void CacheLength()
    {
        if (manualLength > 0f)
        {
            _planeLength =
                manualLength;

            return;
        }


        /*
         * Öncelikle objenin kendi Renderer'ını ara.
         */
        if (lengthRenderer == null)
        {
            lengthRenderer =
                GetComponent<Renderer>();
        }


        /*
         * Yoksa child içerisinden ara.
         */
        if (lengthRenderer == null)
        {
            lengthRenderer =
                GetComponentInChildren<Renderer>();
        }


        if (lengthRenderer != null)
        {
            _planeLength =
                lengthRenderer.bounds.size.z;
        }


        if (_planeLength <= 0f)
        {
            _planeLength = 1f;
        }
    }
}