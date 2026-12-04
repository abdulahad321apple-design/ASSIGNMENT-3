using UnityEngine;

public class FanBlade : MonoBehaviour
{
    [Header("Rotation")]
    [Tooltip("Spin speed in degrees per second. Use a negative value to spin the other way.")]
    [SerializeField] private float rotationSpeed = 120f;

    [Header("Damage")]
    [SerializeField] private int damage = 10;

    private void Update()
    {
        // Spin around the object's own centre, like a fan, using the world up axis
        transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
    }

    private void OnTriggerStay(Collider other)
    {
        // Look for a health script on whatever is touching the blade
        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();

        // PlayerHealth has its own cooldown, so hits do not stack every frame
        if (health != null)
        {
            health.TakeDamage(damage);
        }
    }
}