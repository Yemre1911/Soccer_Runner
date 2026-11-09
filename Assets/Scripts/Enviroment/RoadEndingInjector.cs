/*using UnityEngine;

public class RoadEndingInjector : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SessionDirector sessionDirector;

    [Tooltip("Sahnedeki normal, döngüsel yol parçaları.")]
    [SerializeField] private InfiniteRoad[] loopingRoadPieces;

    [Tooltip("Kale içeren özel yol parçası. Başta inactive olabilir.")]
    [SerializeField] private InfiniteRoad endingRoadPiece;

    [Header("Placement")]
    [Tooltip("Gerekirse z hizasına küçük offset ver.")]
    [SerializeField] private float extraZOffset = 0f;

    [Tooltip("Ending tile yerleştirilirken x/y current değerini korusun mu?")]
    [SerializeField] private bool preserveCurrentXY = true;

    private bool _injected;

    private void Awake()
    {
        if (sessionDirector == null)
            sessionDirector = FindFirstObjectByType<SessionDirector>();

        if ((loopingRoadPieces == null || loopingRoadPieces.Length == 0))
            loopingRoadPieces = FindObjectsByType<InfiniteRoad>(FindObjectsSortMode.None);

        // ending tile'ı normal listedeyse çıkaralım mantıksal olarak
        if (endingRoadPiece != null && loopingRoadPieces != null)
        {
            int count = 0;
            for (int i = 0; i < loopingRoadPieces.Length; i++)
            {
                if (loopingRoadPieces[i] != null && loopingRoadPieces[i] != endingRoadPiece)
                    count++;
            }

            InfiniteRoad[] filtered = new InfiniteRoad[count];
            int index = 0;

            for (int i = 0; i < loopingRoadPieces.Length; i++)
            {
                if (loopingRoadPieces[i] != null && loopingRoadPieces[i] != endingRoadPiece)
                    filtered[index++] = loopingRoadPieces[i];
            }

            loopingRoadPieces = filtered;
        }
    }

    private void OnEnable()
    {
        if (sessionDirector != null)
            sessionDirector.OnPhaseChanged += HandlePhaseChanged;
    }

    private void OnDisable()
    {
        if (sessionDirector != null)
            sessionDirector.OnPhaseChanged -= HandlePhaseChanged;
    }

    private void HandlePhaseChanged(SessionDirector.Phase phase)
    {
        if (_injected) return;
        if (phase != SessionDirector.Phase.Ending) return;

        InjectEndingRoad();
    }

    private void InjectEndingRoad()
    {
        if (endingRoadPiece == null)
        {
            Debug.LogWarning("[RoadEndingInjector] Ending road piece is missing.");
            return;
        }

        if (loopingRoadPieces == null || loopingRoadPieces.Length == 0)
        {
            Debug.LogWarning("[RoadEndingInjector] No looping road pieces assigned.");
            return;
        }

        InfiniteRoad frontMost = null;
        float maxZ = float.MinValue;

        for (int i = 0; i < loopingRoadPieces.Length; i++)
        {
            InfiniteRoad road = loopingRoadPieces[i];
            if (road == null) continue;

            road.SetRecycleEnabled(false);

            if (road.transform.position.z > maxZ)
            {
                maxZ = road.transform.position.z;
                frontMost = road;
            }
        }

        if (frontMost == null)
        {
            Debug.LogWarning("[RoadEndingInjector] Could not find front-most road piece.");
            return;
        }

        float frontLength = frontMost.PlaneLength;
        float endingLength = endingRoadPiece.PlaneLength;

        GameObject endingGO = endingRoadPiece.gameObject;
        endingGO.SetActive(true);

        Vector3 pos = endingGO.transform.position;

        if (preserveCurrentXY)
        {
            pos.x = endingGO.transform.position.x;
            pos.y = endingGO.transform.position.y;
        }
        else
        {
            pos.x = frontMost.transform.position.x;
            pos.y = frontMost.transform.position.y;
        }

        pos.z = frontMost.transform.position.z + frontLength + extraZOffset;
        endingGO.transform.position = pos;

        // Bu parça da aksın ama recycle yapmasın
        endingRoadPiece.SetRecycleEnabled(false);

        _injected = true;

        Debug.Log("[RoadEndingInjector] Ending road injected successfully.");
    }
}*/

using System.Collections.Generic;
using UnityEngine;

public class RoadEndingInjector : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SessionDirector sessionDirector;

    [Tooltip("Sahnedeki normal, döngüsel yol parçaları.")]
    [SerializeField] private InfiniteRoad[] loopingRoadPieces;

    [Tooltip("Kale içeren özel yol parçası. Başta inactive olabilir.")]
    [SerializeField] private InfiniteRoad endingRoadPiece;


    [Header("Placement")]
    [Tooltip("Normalde 0 bırak. Pozitif değer boşluk oluşturur.")]
    [SerializeField] private float extraZOffset = 0f;

    [Tooltip("Ending tile kendi X/Y değerlerini korusun mu?")]
    [SerializeField] private bool preserveCurrentXY = true;


    [Header("Initial Alignment")]
    [Tooltip("Sahne açıldıktan sonra kaç frame boyunca yollar yeniden hizalansın.")]
    [SerializeField] private int initialAlignmentFrames = 3;


    private bool _injected;
    private bool _pendingInjection;

    private bool _initialAlignmentFinished;
    private int _initialAlignmentFramesRemaining;


    private void Awake()
    {
        if (sessionDirector == null)
        {
            sessionDirector =
                FindFirstObjectByType<SessionDirector>();
        }

        if (loopingRoadPieces == null ||
            loopingRoadPieces.Length == 0)
        {
            loopingRoadPieces =
                FindObjectsByType<InfiniteRoad>(
                    FindObjectsSortMode.None
                );
        }


        /*
         * Ending Road yanlışlıkla normal road listesine
         * girdiyse çıkarıyoruz.
         */
        if (endingRoadPiece != null &&
            loopingRoadPieces != null)
        {
            int count = 0;

            for (int i = 0; i < loopingRoadPieces.Length; i++)
            {
                if (loopingRoadPieces[i] != null &&
                    loopingRoadPieces[i] != endingRoadPiece)
                {
                    count++;
                }
            }

            InfiniteRoad[] filtered =
                new InfiniteRoad[count];

            int index = 0;

            for (int i = 0; i < loopingRoadPieces.Length; i++)
            {
                if (loopingRoadPieces[i] != null &&
                    loopingRoadPieces[i] != endingRoadPiece)
                {
                    filtered[index++] =
                        loopingRoadPieces[i];
                }
            }

            loopingRoadPieces = filtered;
        }


        _initialAlignmentFramesRemaining =
            Mathf.Max(1, initialAlignmentFrames);

        _initialAlignmentFinished = false;
    }


    private void OnEnable()
    {
        /*
         * Sahneye tekrar girildiğinde başlangıç hizalamasının
         * tekrar çalışmasını garanti ediyoruz.
         */
        _initialAlignmentFramesRemaining =
            Mathf.Max(1, initialAlignmentFrames);

        _initialAlignmentFinished = false;

        _injected = false;
        _pendingInjection = false;


        if (sessionDirector != null)
        {
            sessionDirector.OnPhaseChanged +=
                HandlePhaseChanged;
        }
    }


    private void OnDisable()
    {
        if (sessionDirector != null)
        {
            sessionDirector.OnPhaseChanged -=
                HandlePhaseChanged;
        }
    }


    private void HandlePhaseChanged(
        SessionDirector.Phase phase)
    {
        if (_injected)
            return;

        if (phase != SessionDirector.Phase.Ending)
            return;


        /*
         * Ending başladığı anda recycle işlemini kapatıyoruz.
         */
        DisableLoopRecycling();


        /*
         * Ending Road yerleştirmesini LateUpdate'a bırakıyoruz.
         *
         * Böylece o frame içindeki bütün InfiniteRoad
         * Update hareketleri tamamlanmış oluyor.
         */
        _pendingInjection = true;
    }


    private void LateUpdate()
    {
        /*
         * =====================================================
         * INITIAL ROAD ALIGNMENT
         * =====================================================
         *
         * Start() kullanmıyoruz.
         *
         * Çünkü sahne açıldığı frame içerisinde InfiniteRoad
         * scriptleri veya başka sistemler yolları hareket
         * ettirebilir.
         *
         * İlk birkaç frame boyunca bütün Update işlemleri
         * bittikten SONRA tekrar hizalayarak bunu engelliyoruz.
         */
        if (!_initialAlignmentFinished)
        {
            AlignInitialRoadPieces();

            _initialAlignmentFramesRemaining--;

            if (_initialAlignmentFramesRemaining <= 0)
            {
                _initialAlignmentFinished = true;

                Debug.Log(
                    "[RoadEndingInjector] Initial road alignment completed."
                );
            }
        }


        /*
         * =====================================================
         * ENDING ROAD INJECTION
         * =====================================================
         */
        if (!_pendingInjection)
            return;

        if (_injected)
            return;

        _pendingInjection = false;

        InjectEndingRoad();
    }


    private void AlignInitialRoadPieces()
    {
        if (loopingRoadPieces == null ||
            loopingRoadPieces.Length < 2)
        {
            return;
        }


        List<InfiniteRoad> roads =
            new List<InfiniteRoad>();


        /*
         * Sadece geçerli ve aktif normal road parçalarını al.
         */
        for (int i = 0; i < loopingRoadPieces.Length; i++)
        {
            InfiniteRoad road =
                loopingRoadPieces[i];

            if (road == null)
                continue;

            if (road == endingRoadPiece)
                continue;

            if (!road.gameObject.activeInHierarchy)
                continue;

            roads.Add(road);
        }


        if (roads.Count < 2)
            return;


        /*
         * Pivot pozisyonuna göre değil,
         * gerçek geometrik arka kenara göre sırala.
         *
         * Böylece pivot farklılıklarının hiçbir önemi kalmaz.
         */
        roads.Sort(
            (a, b) =>
                a.GetBackEdgeZ().CompareTo(
                    b.GetBackEdgeZ()
                )
        );


        /*
         * İlk road referans olarak yerinde kalır.
         *
         * Her sonraki road, öncekinin gerçek
         * bitiş kenarına yapıştırılır.
         */
        for (int i = 1; i < roads.Count; i++)
        {
            InfiniteRoad previousRoad =
                roads[i - 1];

            InfiniteRoad currentRoad =
                roads[i];

            currentRoad.SnapAfter(
                previousRoad,
                0f
            );
        }
    }


    private void DisableLoopRecycling()
    {
        if (loopingRoadPieces == null)
            return;

        for (int i = 0; i < loopingRoadPieces.Length; i++)
        {
            InfiniteRoad road =
                loopingRoadPieces[i];

            if (road == null)
                continue;

            road.SetRecycleEnabled(false);
        }
    }


    private void InjectEndingRoad()
    {
        if (endingRoadPiece == null)
        {
            Debug.LogWarning(
                "[RoadEndingInjector] Ending road piece is missing."
            );

            return;
        }


        if (loopingRoadPieces == null ||
            loopingRoadPieces.Length == 0)
        {
            Debug.LogWarning(
                "[RoadEndingInjector] No looping road pieces assigned."
            );

            return;
        }


        InfiniteRoad frontMost = null;

        float highestFrontEdge =
            float.MinValue;


        /*
         * Pivot position yerine gerçek +Z kenarına
         * bakarak en öndeki road'u buluyoruz.
         */
        for (int i = 0;
             i < loopingRoadPieces.Length;
             i++)
        {
            InfiniteRoad road =
                loopingRoadPieces[i];

            if (road == null)
                continue;


            road.SetRecycleEnabled(false);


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


        if (frontMost == null)
        {
            Debug.LogWarning(
                "[RoadEndingInjector] Could not find front-most road piece."
            );

            return;
        }


        GameObject endingGO =
            endingRoadPiece.gameObject;


        /*
         * Renderer bounds kullanılacağı için
         * önce GameObject'i aktif ediyoruz.
         */
        endingGO.SetActive(true);

        endingRoadPiece.SetRecycleEnabled(false);


        /*
         * İstenirse Ending Road X/Y olarak da
         * normal yolun hizasına alınabilir.
         */
        if (!preserveCurrentXY)
        {
            Vector3 position =
                endingGO.transform.position;

            position.x =
                frontMost.transform.position.x;

            position.y =
                frontMost.transform.position.y;

            endingGO.transform.position =
                position;
        }


        /*
         * Ending Road'un gerçek başlangıç kenarını,
         * en öndeki normal road'un gerçek bitiş
         * kenarına yapıştırıyoruz.
         */
        endingRoadPiece.SnapAfter(
            frontMost,
            extraZOffset
        );


        _injected = true;


        Debug.Log(
            "[RoadEndingInjector] Ending road injected seamlessly."
        );
    }
}