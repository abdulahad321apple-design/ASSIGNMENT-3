using UnityEngine;

public class Coin : MonoBehaviour
{
    [SerializeField] private AudioClip collectClip;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("Coin collected!");

            // Play the sound before the coin is destroyed
            if (collectClip != null)
            {
                AudioSource.PlayClipAtPoint(collectClip, transform.position);
            }
            else
            {
                // No clip assigned, so play the built-in sound
                PlayGeneratedSound();
            }

            Destroy(gameObject);
        }
    }

    // Builds a short two-note "coin ping" in code and plays it
    private void PlayGeneratedSound()
    {
        int sampleRate = 44100;
        float duration = 0.3f;
        int samples = (int)(sampleRate * duration);
        float[] data = new float[samples];

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / sampleRate;

            // First note is lower, second note is higher
            float frequency = t < 0.1f ? 988f : 1319f;

            // Fade out so the sound does not end with a click
            float fade = 1f - (float)i / samples;

            data[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * fade * 0.5f;
        }

        AudioClip clip = AudioClip.Create("CoinPing", samples, 1, sampleRate, false);
        clip.SetData(data, 0);

        // Play at the camera so the sound is loud enough from any distance
        Vector3 position = Camera.main != null ? Camera.main.transform.position : transform.position;
        AudioSource.PlayClipAtPoint(clip, position);
    }
}