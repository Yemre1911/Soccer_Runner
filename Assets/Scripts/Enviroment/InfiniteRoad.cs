/*using System.Collections.Generic;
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


       
        float previousFrontEdge =
            previous.GetFrontEdgeZ();


        
        float currentBackEdge =
            GetBackEdgeZ();


       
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


       
        if (lengthRenderer == null)
        {
            lengthRenderer =
                GetComponent<Renderer>();
        }


       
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
}*/

using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(100)]
public class InfiniteRoad : MonoBehaviour
{
    [Header("Length")]
    [SerializeField] private Renderer lengthRenderer;
    [SerializeField] private float manualLength = 0f;

    [Header("Loop")]
    [SerializeField] private bool recycleEnabled = true;
    [SerializeField] private int totalPlanes = 4;

    [Header("Seam Fix")]
    [SerializeField, Min(0f)] private float seamOverlap = 0.03f;

    private static readonly List<InfiniteRoad> ActiveRoads = new();
    private static int _lastMovementFrame = -1;

    private MeshFilter _lengthMeshFilter;

    public float PlaneLength => GetFrontEdgeZ() - GetBackEdgeZ();
    public bool RecycleEnabled => recycleEnabled;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticData()
    {
        ActiveRoads.Clear();
        _lastMovementFrame = -1;
    }

    private void Awake()
    {
        if (!lengthRenderer)
            lengthRenderer = GetComponent<Renderer>();

        if (!lengthRenderer)
            lengthRenderer = GetComponentInChildren<Renderer>(true);

        if (lengthRenderer)
            _lengthMeshFilter = lengthRenderer.GetComponent<MeshFilter>();
    }

    private void OnEnable()
    {
        ActiveRoads.Add(this);
    }

    private void OnDisable()
    {
        ActiveRoads.Remove(this);
    }

    private void Update()
    {
        if (_lastMovementFrame == Time.frameCount)
            return;

        GameManager gameManager = GameManager.Instance;
        if (!gameManager)
            return;

        _lastMovementFrame = Time.frameCount;

        float deltaZ = -gameManager.CurrentSpeed * Time.deltaTime;
        if (deltaZ == 0f)
            return;

        for (int i = 0; i < ActiveRoads.Count; i++)
        {
            InfiniteRoad road = ActiveRoads[i];
            road.MoveAlongZ(deltaZ);
        }
    }

    private void LateUpdate()
    {
        if (!recycleEnabled || transform.position.z > -PlaneLength)
            return;

        InfiniteRoad frontMost = null;
        float highestFrontEdge = float.NegativeInfinity;

        for (int i = 0; i < ActiveRoads.Count; i++)
        {
            InfiniteRoad road = ActiveRoads[i];

            if (road == this || !road.recycleEnabled)
                continue;

            float frontEdge = road.GetFrontEdgeZ();
            if (frontEdge > highestFrontEdge)
            {
                highestFrontEdge = frontEdge;
                frontMost = road;
            }
        }

        if (frontMost != null)
            SnapAfter(frontMost);
    }

    public void SnapAfter(InfiniteRoad previous, float zOffset = 0f)
    {
        if (!previous)
            return;

        float targetBackEdge = previous.GetFrontEdgeZ() + zOffset - seamOverlap;
        MoveAlongZ(targetBackEdge - GetBackEdgeZ());
    }

    public float GetFrontEdgeZ()
    {
        GetGeometryZ(out float centerZ, out float halfLength);
        return centerZ + halfLength;
    }

    public float GetBackEdgeZ()
    {
        GetGeometryZ(out float centerZ, out float halfLength);
        return centerZ - halfLength;
    }

    public void SetRecycleEnabled(bool enabled)
    {
        recycleEnabled = enabled;
    }

    public void SetTotalPlanes(int count)
    {
        totalPlanes = Mathf.Max(1, count);
    }

    private void MoveAlongZ(float deltaZ)
    {
        Vector3 position = transform.position;
        position.z += deltaZ;
        transform.position = position;
    }

    private void GetGeometryZ(out float centerZ, out float halfLength)
    {
        centerZ = transform.position.z;

        if (manualLength > 0f)
        {
            halfLength = manualLength * 0.5f;
            return;
        }

        if (_lengthMeshFilter && _lengthMeshFilter.sharedMesh)
        {
            Bounds bounds = _lengthMeshFilter.sharedMesh.bounds;
            Matrix4x4 matrix = _lengthMeshFilter.transform.localToWorldMatrix;
            Vector3 extents = bounds.extents;

            centerZ = matrix.MultiplyPoint3x4(bounds.center).z;
            halfLength = Mathf.Abs(matrix.m20) * extents.x
                       + Mathf.Abs(matrix.m21) * extents.y
                       + Mathf.Abs(matrix.m22) * extents.z;
            return;
        }

        if (lengthRenderer)
        {
            Bounds bounds = lengthRenderer.bounds;
            centerZ = bounds.center.z;
            halfLength = bounds.extents.z;
            return;
        }

        halfLength = 0.5f;
    }
}