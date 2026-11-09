using UnityEngine;

public class TestBigBounds : MonoBehaviour
{
    void Start()
    {
        Renderer rend = GetComponent<Renderer>();

        if (rend == null)
            return;

        Bounds b = rend.localBounds;

        b.extents += new Vector3(50f, 50f, 20f);

        rend.localBounds = b;
    }
}