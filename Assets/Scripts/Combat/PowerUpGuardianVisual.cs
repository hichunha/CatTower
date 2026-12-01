using System.Collections;
using UnityEngine;

namespace CatDogTD
{
    /// <summary>Layered SVG guardian art with lightweight procedural flight/combat animation.</summary>
    public sealed class PowerUpGuardianVisual : MonoBehaviour
    {
        private SpriteRenderer body;
        private SpriteRenderer leftWing;
        private SpriteRenderer rightWing;
        private SpriteRenderer halo;
        private SpriteRenderer slash;
        private SpriteRenderer fallbackRenderer;
        private Sprite fallbackSprite;
        private Vector3 baseScale;
        private bool facingLeft;
        private bool dying;
        private float attackPoseTimer;

        public void Initialize()
        {
            var originalRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            if (originalRenderers.Length > 0)
            {
                fallbackRenderer = originalRenderers[0];
                fallbackSprite = fallbackRenderer.sprite;
            }
            for (int i = 0; i < originalRenderers.Length; i++)
                if (originalRenderers[i] != fallbackRenderer) originalRenderers[i].enabled = false;
            var originalAnimators = GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < originalAnimators.Length; i++) originalAnimators[i].enabled = false;
            baseScale = transform.localScale;

            // Keep a guaranteed visible face sprite on the unit's root renderer.
            // Some Unity SVG importer versions fail to render the larger body SVG at runtime.
            if (fallbackRenderer != null)
            {
                Sprite face = Resources.Load<Sprite>("PowerUps/power_guardian");
                fallbackRenderer.sprite = face != null ? face : fallbackSprite;
                fallbackRenderer.enabled = fallbackRenderer.sprite != null;
                fallbackRenderer.color = Color.white;
                fallbackRenderer.sortingOrder = 78;
            }

            body = CreatePart("GuardianBody", "guardian_body", new Vector3(0f, 0.02f, 0f), Vector3.one * 0.62f, 77);
            if (body == null)
            {
                Sprite fallback = Resources.Load<Sprite>("PowerUps/power_guardian");
                if (fallbackRenderer != null && fallbackSprite != null)
                {
                    fallbackRenderer.sprite = fallbackSprite;
                    fallbackRenderer.enabled = true;
                    fallbackRenderer.color = Color.white;
                    fallbackRenderer.sortingOrder = 78;
                    body = fallbackRenderer;
                }
                else if (fallback != null)
                {
                    body = CreatePart("GuardianBodyFallback", "power_guardian", Vector3.zero, Vector3.one * 0.8f, 77);
                }
            }
            leftWing = CreatePart("LeftWing", "guardian_wing", new Vector3(-0.36f, 0.05f, 0f), Vector3.one * 0.42f, 76);
            rightWing = CreatePart("RightWing", "guardian_wing", new Vector3(0.36f, 0.05f, 0f), new Vector3(-0.42f, 0.42f, 0.42f), 76);
            halo = CreatePart("Halo", "guardian_halo", new Vector3(0f, 0.79f, 0f), Vector3.one * 0.31f, 80);
            slash = CreatePart("Slash", "guardian_slash", new Vector3(0.48f, 0.2f, 0f), Vector3.one * 0.7f, 82);
            if (slash != null) slash.enabled = false;
        }

        public void SetFacing(bool left)
        {
            if (facingLeft == left) return;
            facingLeft = left;
            if (body != null) body.flipX = left;
            if (leftWing != null) leftWing.flipX = left;
            if (rightWing != null) rightWing.flipX = left;
            if (slash != null) slash.transform.localPosition = new Vector3(left ? -0.48f : 0.48f, 0.2f, 0f);
        }

        private SpriteRenderer CreatePart(string objectName, string resource, Vector3 localPosition, Vector3 localScale, int order)
        {
            Sprite sprite = Resources.Load<Sprite>($"PowerUps/{resource}");
            if (sprite == null) return null;
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            if (fallbackRenderer != null) renderer.sortingLayerID = fallbackRenderer.sortingLayerID;
            renderer.color = Color.white;
            return renderer;
        }

        private void Update()
        {
            if (dying) return;
            float dt = Time.unscaledDeltaTime;
            float time = Time.unscaledTime;
            attackPoseTimer = Mathf.Max(0f, attackPoseTimer - dt);
            float attack = attackPoseTimer > 0f ? attackPoseTimer / 0.24f : 0f;
            float flap = 15f + attack * 30f;
            float lunge = (facingLeft ? -1f : 1f) * attack * 0.10f;
            if (body != null)
            {
                body.transform.localPosition = new Vector3(lunge, 0.025f + Mathf.Sin(time * 4f) * 0.025f, 0f);
                body.transform.localRotation = Quaternion.Euler(0f, 0f, (facingLeft ? 1f : -1f) * attack * 7f);
            }
            if (leftWing != null) leftWing.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * (attack > 0f ? 18f : 9f)) * flap + 8f);
            if (rightWing != null) rightWing.transform.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Sin(time * (attack > 0f ? 18f : 9f)) * flap - 8f);
            if (halo != null) halo.transform.Rotate(0f, 0f, 90f * dt);
        }

        private void LateUpdate()
        {
            if (dying) return;
            // Keep the guardian's main art opaque and enabled after combat/animation updates.
            KeepVisible(fallbackRenderer);
            if (body != fallbackRenderer) KeepVisible(body);
            KeepVisible(leftWing);
            KeepVisible(rightWing);
            KeepVisible(halo);
        }

        private static void KeepVisible(SpriteRenderer renderer)
        {
            if (renderer == null || renderer.sprite == null) return;
            renderer.enabled = true;
            Color color = renderer.color;
            if (color.a < 0.98f)
            {
                color.a = 1f;
                renderer.color = color;
            }
        }

        public void PlayAttack()
        {
            if (slash == null || dying) return;
            attackPoseTimer = 0.24f;
            StopCoroutine(nameof(SlashRoutine));
            StartCoroutine(nameof(SlashRoutine));
        }

        private IEnumerator SlashRoutine()
        {
            slash.enabled = true;
            float duration = 0.22f;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                float t = elapsed / duration;
                slash.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-65f, 35f, t));
                slash.transform.localScale = Vector3.one * Mathf.Lerp(0.38f, 0.85f, t);
                var c = Color.white; c.a = Mathf.Sin(t * Mathf.PI);
                slash.color = c;
                yield return null;
            }
            slash.enabled = false;
        }

        public void PlayHit()
        {
            // No alpha/color flash here: rapid hit feedback made the summon look like it
            // was blinking. Its continuous attack and wing motion provide combat feedback.
        }

        public void PlayDeath()
        {
            if (!dying) StartCoroutine(DeathRoutine());
        }

        private IEnumerator DeathRoutine()
        {
            dying = true;
            const float duration = 0.55f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                transform.localScale = baseScale * Mathf.Lerp(1f, 0.78f, t);
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 18f, t));
                transform.position += Vector3.up * (Time.deltaTime * 0.45f);
                yield return null;
            }
        }
    }
}
