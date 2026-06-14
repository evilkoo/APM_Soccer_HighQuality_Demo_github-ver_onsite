using UnityEngine;

/// <summary>
/// Makes the GameObject always face the main camera (billboard effect).
/// Perfect for 2D sprites in 3D space.
/// </summary>
public class BallBillboard : MonoBehaviour
{
    void LateUpdate()
    {
        if (Camera.main != null)
        {
            transform.rotation = Camera.main.transform.rotation;
        }
    }
}
