using UnityEngine;
using Unity.VectorGraphics;

namespace CatDogTD
{
    /// <summary>Plays a tower idle controller offscreen and mirrors its sprite in a UI button.</summary>
    public sealed class TowerButtonAnimation : MonoBehaviour
    {
        private SVGImage image;
        private SpriteRenderer animatedRenderer;
        private RuntimeAnimatorController activeController;
        private Vector3 iconBasePosition;
        private Vector3 iconBaseScale;
        private bool hasBaseTransform;

        public void Configure(Sprite previewSprite, RuntimeAnimatorController controller)
        {
            if (image == null) image = GetComponent<SVGImage>();
            if (image == null) return;
            if (previewSprite != null) image.sprite = previewSprite;
            if (!hasBaseTransform)
            {
                iconBasePosition = transform.localPosition;
                iconBaseScale = transform.localScale;
                hasBaseTransform = true;
            }

            if (controller == activeController) return;
            activeController = controller;
            if (animatedRenderer != null) Destroy(animatedRenderer.gameObject);
            animatedRenderer = null;
            if (controller == null) return;

            var proxy = new GameObject($"{name}_AnimationSource");
            proxy.hideFlags = HideFlags.HideAndDontSave;
            proxy.transform.position = new Vector3(100000f, 100000f, 0f);
            animatedRenderer = proxy.AddComponent<SpriteRenderer>();
            animatedRenderer.sprite = previewSprite;
            animatedRenderer.enabled = false;
            var animator = proxy.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
        }

        private void Update()
        {
            if (animatedRenderer != null && animatedRenderer.sprite != null && image != null)
                image.sprite = animatedRenderer.sprite;
            // Keep the icon steady (no scaling / bobbing) so the UI never appears to zoom.
        }

        private void OnDestroy()
        {
            if (animatedRenderer != null) Destroy(animatedRenderer.gameObject);
        }
    }
}
