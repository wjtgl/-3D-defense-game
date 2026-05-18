using UnityEngine;

/// <summary>
/// ShieldHitDetector — attach to a Projectile or use for mouse-click testing.
///
/// In a real game you would call shield.RegisterHit(contact.point)
/// from your projectile's OnCollisionEnter / OnTriggerEnter.
/// This script also demonstrates mouse-click hit registration (for editor testing).
/// </summary>
public class ShieldHitDetector : MonoBehaviour
{
    [Header("References")]
    public ForceShieldController shield;
    public Camera mainCamera;

    void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    void Update()
    {
        // ── Mouse click → hit registration (editor / prototype testing) ───────
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                // Check the hit object (or any of its parents) has our shield
                var s = hit.collider.GetComponentInParent<ForceShieldController>();
                if (s != null)
                    s.RegisterHit(hit.point);
            }
        }

        // ── Keyboard shortcuts ────────────────────────────────────────────────
        if (shield == null) return;

        if (Input.GetKeyDown(KeyCode.Q)) shield.Activate();
        if (Input.GetKeyDown(KeyCode.E)) shield.Deactivate();
    }

    // ── Call this from a projectile's collision callback ──────────────────────
    /// <summary>
    /// Example: attach to a projectile and call from OnCollisionEnter.
    /// </summary>
    void OnCollisionEnter(Collision collision)
    {
        var s = collision.gameObject.GetComponentInParent<ForceShieldController>();
        if (s != null)
        {
            // Use the first contact point as the hit position
            s.RegisterHit(collision.contacts[0].point);
            Destroy(gameObject);   // destroy the projectile
        }
    }
}
