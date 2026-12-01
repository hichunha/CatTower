using System.Collections;
using UnityEngine;

namespace CatDogTD
{
    /// <summary>Expands and fades a SpriteRenderer effect, then removes it.</summary>
    public sealed class PowerUpSpriteFx : MonoBehaviour
    {
        public void Play(Vector3 endScale, float duration, float delay = 0f)
        {
            StartCoroutine(Animate(endScale, duration, delay));
        }

        private IEnumerator Animate(Vector3 endScale, float duration, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var renderer = GetComponent<SpriteRenderer>();
            Vector3 startScale = transform.localScale;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                // Power-up visuals should keep their intended duration at 1x/2x speed
                // and should not freeze halfway through if the player pauses the match.
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                transform.localScale = Vector3.Lerp(startScale, endScale, t);
                if (renderer != null)
                {
                    Color c = renderer.color; c.a = 1f - t; renderer.color = c;
                }
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
