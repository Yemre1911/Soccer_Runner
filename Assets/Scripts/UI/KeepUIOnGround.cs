
using UnityEngine;

[DefaultExecutionOrder(1000)]
public class KeepUIOnGround : MonoBehaviour
{
    private float _groundY;

    private void Start()
    {
        // Karakter yerdeyken UI'nin dünya yüksekliğini kaydet.
        _groundY = transform.position.y;
    }

    private void LateUpdate()
    {
        Vector3 position = transform.position;

        // X ve Z korunur, sadece Y sabitlenir.
        position.y = _groundY;

        transform.position = position;
    }
}
