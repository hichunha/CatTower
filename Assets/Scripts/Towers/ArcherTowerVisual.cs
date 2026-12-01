using System.Collections;
using UnityEngine;

namespace CatDogTD
{
    /// <summary>
    /// CatArcher tower built from the level-specific archer art sets.
    /// The kitten stands on the platform with idle, aim and attack animations.
    /// </summary>
    public sealed class ArcherTowerVisual : MonoBehaviour
    {
        private const float Level1TowerWidthRatio = 1.2f;
        private const float Level2TowerWidthRatio = 1.5f;
        private const float Level3FireTowerWidthRatio = 1.5f;
        private const float Level3IceTowerWidthRatio = 1.5f;
        private const float Level3DarkTowerWidthRatio = 2.0f;
        private const float Level1PlatformHeightRatio = 0.8f;
        private const float Level2PlatformHeightRatio = 0.68f;
        private const float Level3FirePlatformHeightRatio = 0.68f;
        private const float Level3IcePlatformHeightRatio = 0.68f;
        private const float Level3DarkPlatformHeightRatio = 0.68f;
        // Level 1-2 cat frames are 200x160 px; level 3 has its own art scale.
        private const float CatScale = 0.38f;
        private const float Level3FireCatScale = 0.3f;
        private const float Level3IceCatScale = 0.3f;
        private const float Level3DarkCatScale = 0.27f;
        private const float Level3FireMuzzleScale = 0.5f;
        private const float Level3IceMuzzleScale = 0.5f;
        private const float Level3DarkMuzzleScale = 0.5f;
        private const int Level3FireTowerFrameCount = 40;
        private const float Level3FireTowerFps = 20f;
        private const int Level3FireArrowFrameCount = 3;
        private const int Level3FireImpactFrameCount = 3;
        private const int Level3IceTowerFrameCount = 40;
        private const float Level3IceTowerFps = 20f;
        private const int Level3IceArrowFrameCount = 3;
        private const int Level3IceImpactFrameCount = 3;
        private const int Level3DarkArrowFrameCount = 4;
        private const int Level3DarkTowerFrameCount = 24;
        private const float Level3DarkTowerFps = 8f;
        private const float IdleFps = 6f;
        private const float AimFps = 8f;           // ready_01..ready_03 aim-in
        private const float AttackFps = 12f;       // draw -> aim -> shoot -> recover
        private const float UpgradeSmokeFps = 30f;
        private const int UpgradeSmokeFrameCount = 32;
        private const float CombatHold = 0.6f;
        public const float ReleaseDelay = 0.34f;

        private static Sprite glowSprite;
        private static Sprite fireWispSprite;
        private static Sprite[] fireTowerFrames;
        private static Sprite[] fireArrowFrames;
        private static Sprite[] fireArrowTrailFrames;
        private static Sprite[] fireImpactFrames;
        private static Sprite[] iceTowerFrames;
        private static Sprite[] iceArrowFrames;
        private static Sprite[] iceArrowTrailFrames;
        private static Sprite[] iceImpactFrames;
        private static Sprite[] darkTowerFrames;
        private static Sprite[] darkArrowFrames;
        private static Sprite[] darkArrowTrailFrames;
        private static Sprite fireArrowSprite;
        private static Sprite fireMuzzleSprite;
        private static Sprite fireSmallImpactSprite;
        private static Sprite fireLargeImpactSprite;
        private static Sprite iceArrowSprite;
        private static Sprite iceMuzzleSprite;
        private static Sprite iceSmallImpactSprite;
        private static Sprite iceLargeImpactSprite;
        private static Sprite darkArrowSprite;
        private static Sprite darkMuzzleSprite;

        private Sprite[] idleFrames;   // idle_a_01..06
        private Sprite[] aimFrames;    // ready_01..03  : aiming at the target
        private Sprite[] attackFrames; // draw, aim, shoot, recover : shot sequence
        private Sprite towerSprite;
        private Sprite catFallback;
        private Sprite muzzleSprite;
        private Sprite dustSprite;
        private Sprite buildCloudSprite;
        private Sprite[] upgradeSmokeFrames;
        private Sprite sparkleSprite;
        private Sprite baseDetailSprite;

        private SpriteRenderer towerRenderer;
        private SpriteRenderer constructionOverlay;
        private SpriteRenderer buildCloudRenderer;
        private SpriteRenderer[] baseDetails;
        private SpriteRenderer[] fireWisps;
        private Vector3[] fireWispPositions;
        private Vector3[] fireWispScales;
        private float[] fireWispPhases;
        private Transform towerTransform;
        private SpriteRenderer archerRenderer;
        private Transform archerTransform;
        private Transform archerSpriteTransform;
        private Vector3 archerBasePos;
        private SpriteRenderer aura;
        private SpriteRenderer muzzleFlash;
        private ElementType element;
        private int visualLevel = 1;
        private Coroutine buildAnimation;

        private enum CatState { Idle, Aim, Attack }
        private CatState state = CatState.Idle;
        private float stateTime;
        private int animFrame;
        private float lastCombat = -10f;
        private int lastFaceDir = 1;

        private float towerHeight;
        private float platformHeight;
        private Vector2 visualBaseOffset;
        private float towerTargetWidth;
        private float glowFootprintDiameter;
        private Vector3 towerBaseScale;
        private Color towerFinalColor;
        private Color constructionOverlayColor;
        private Vector3 buildCloudStartPosition;
        private Vector3 buildCloudStartScale;
        private bool isBuilding;

        // Muzzle flash sits where the arrow leaves the bow.
        public float FirePointX => visualBaseOffset.x + (lastFaceDir < 0 ? -0.22f : 0.22f);
        public float FirePointHeight => visualBaseOffset.y + platformHeight + 0.26f;
        public static Sprite SharedGroundShadowSprite => GlowSprite();
        public static Sprite LavaArrowSprite => LoadLevel3EffectSprite(
            ref fireArrowSprite, "Lv3Fire", "fx/mui_ten_lua", 300f);
        public static Sprite LavaMuzzleSprite => LoadLevel3EffectSprite(
            ref fireMuzzleSprite, "Lv3Fire", "fx/tia_lua_dau_cung", 100f);
        public static Sprite LavaSmallImpactSprite => LoadLevel3EffectSprite(
            ref fireSmallImpactSprite, "Lv3Fire", "fx/no_trung_nho", 100f);
        public static Sprite LavaLargeImpactSprite => LoadLevel3EffectSprite(
            ref fireLargeImpactSprite, "Lv3Fire", "fx/no_trung_lon", 100f);
        public static Sprite[] LavaArrowFrames => LoadLavaArrowFrames();
        public static Sprite[] LavaImpactFrames => LoadLevel3EffectFrames(
            ref fireImpactFrames, "Lv3Fire", "fx", "ten_ban_",
            Level3FireArrowFrameCount + 1, Level3FireImpactFrameCount);
        public static Sprite IceArrowSprite => LoadIceEffectSprite(
            ref iceArrowSprite, "fx_bang/mui_ten_lua", 300f);
        public static Sprite IceMuzzleSprite => LoadIceEffectSprite(
            ref iceMuzzleSprite, "fx_bang/tia_lua_dau_cung", 100f);
        public static Sprite IceSmallImpactSprite => LoadIceEffectSprite(
            ref iceSmallImpactSprite, "fx_bang/no_trung_nho", 100f);
        public static Sprite IceLargeImpactSprite => LoadIceEffectSprite(
            ref iceLargeImpactSprite, "fx_bang/no_trung_lon", 100f);
        public static Sprite[] IceArrowFrames => LoadIceArrowFrames();
        public static Sprite[] IceImpactFrames => LoadLevel3EffectFrames(
            ref iceImpactFrames, "Lv3Ice", "fx_bang", "ten_ban_",
            Level3IceArrowFrameCount + 1, Level3IceImpactFrameCount);
        public static Sprite DarkArrowSprite => LoadLevel3EffectSprite(
            ref darkArrowSprite, "Lv3Shadow", "fx/mui_ten_bong", 300f);
        public static Sprite DarkMuzzleSprite => LoadLevel3EffectSprite(
            ref darkMuzzleSprite, "Lv3Shadow", "fx/tia_bong_dau_cung", 100f);
        public static Sprite[] DarkArrowFrames => LoadDarkArrowFrames();

        public void Build(float footprintDiameter, float towerScale, Vector2 baseOffset)
        {
            LoadTierFrames(visualLevel);
            LoadSharedEffects();

            var towerObject = new GameObject("CatArcherTowerLv1");
            towerObject.transform.SetParent(transform, false);
            towerTransform = towerObject.transform;
            towerRenderer = towerObject.AddComponent<SpriteRenderer>();
            towerRenderer.sortingOrder = 10;
            visualBaseOffset = new Vector2(baseOffset.x, -Mathf.Max(0.1f, footprintDiameter) * 0.5f + baseOffset.y);
            towerObject.transform.localPosition = new Vector3(visualBaseOffset.x, visualBaseOffset.y, 0f);
            glowFootprintDiameter = Mathf.Max(0.1f, footprintDiameter) * Mathf.Clamp(towerScale, 0.4f, 1.5f);
            towerTargetWidth = glowFootprintDiameter * GetTowerWidthRatio(visualLevel);
            ApplyTowerSprite(towerSprite);

            CreateGroundGlow(glowFootprintDiameter);
            CreateGroundShadow(glowFootprintDiameter);
            CreateBaseDetails(glowFootprintDiameter);
            CreateConstructionCover();

            var archerObject = new GameObject("ArcherCat");
            archerObject.transform.SetParent(transform, false);
            archerBasePos = new Vector3(visualBaseOffset.x, visualBaseOffset.y + platformHeight, 0f);
            archerObject.transform.localPosition = archerBasePos;
            archerObject.transform.localScale = Vector3.one * GetCatScale(visualLevel);
            archerTransform = archerObject.transform;
            var archerSpriteObject = new GameObject("ArcherSprite");
            archerSpriteObject.transform.SetParent(archerObject.transform, false);
            archerSpriteTransform = archerSpriteObject.transform;
            archerRenderer = archerSpriteObject.AddComponent<SpriteRenderer>();
            archerRenderer.sortingOrder = 12;
            archerRenderer.enabled = false;
            state = CatState.Idle;
            stateTime = 0f;
            animFrame = 0;

            var flashObject = new GameObject("BowReleaseFlash");
            flashObject.transform.SetParent(transform, false);
            flashObject.transform.localPosition = new Vector3(visualBaseOffset.x + 0.22f, visualBaseOffset.y + platformHeight + 0.26f, 0f);
            flashObject.transform.localScale = Vector3.one * GetMuzzleScale(visualLevel);
            muzzleFlash = flashObject.AddComponent<SpriteRenderer>();
            muzzleFlash.sprite = muzzleSprite != null ? muzzleSprite : GlowSprite();
            muzzleFlash.sortingOrder = 14;
            muzzleFlash.enabled = false;

            buildAnimation = StartCoroutine(BuildTowerAnimation());
        }

        public void SetTier(TowerTierStats stats, int currentLevel)
        {
            if (stats == null) return;
            element = stats.element;

            int requestedVisualLevel = currentLevel >= 3 &&
                (stats.element == ElementType.Fire || stats.element == ElementType.Ice ||
                 stats.element == ElementType.Dark)
                ? 3
                : Mathf.Clamp(currentLevel, 1, 2);
            if (requestedVisualLevel != visualLevel && towerRenderer != null)
            {
                Sprite previousTowerSprite = towerRenderer.sprite;
                Vector3 previousTowerPosition = towerTransform.localPosition;
                Vector3 previousTowerScale = towerTransform.localScale;
                float previousTowerHeight = previousTowerSprite != null
                    ? previousTowerSprite.bounds.size.y * previousTowerScale.y
                    : towerHeight;
                Color previousTowerColor = towerRenderer.color;
                Sprite previousCatSprite = archerRenderer != null ? archerRenderer.sprite : null;
                Vector3 previousCatPosition = archerTransform != null ? archerTransform.localPosition : archerBasePos;
                Color previousCatColor = archerRenderer != null ? archerRenderer.color : Color.white;
                bool previousCatFlipX = archerRenderer != null && archerRenderer.flipX;
                Vector3 previousCatScale = archerTransform != null
                    ? archerTransform.localScale
                    : Vector3.one * GetCatScale(visualLevel);

                if (buildAnimation != null)
                    StopCoroutine(buildAnimation);
                buildAnimation = null;

                isBuilding = true;
                visualLevel = requestedVisualLevel;
                LoadTierFrames(visualLevel);
                towerTargetWidth = glowFootprintDiameter * GetTowerWidthRatio(visualLevel);
                ApplyTowerSprite(towerSprite);
                CreateConstructionCover();
                if (constructionOverlay != null)
                    constructionOverlay.enabled = false;
                if (buildCloudRenderer != null && buildCloudSprite != null)
                {
                    Sprite smokeFrame = Frame(upgradeSmokeFrames, 0);
                    Sprite coverSprite = smokeFrame != null ? smokeFrame : buildCloudSprite;
                    buildCloudRenderer.sprite = coverSprite;
                    float coverHeight = Mathf.Max(previousTowerHeight, towerHeight) * 1.7f;
                    buildCloudStartPosition = new Vector3(
                        visualBaseOffset.x,
                        visualBaseOffset.y + Mathf.Max(previousTowerHeight, towerHeight) * 0.58f,
                        0f);
                    buildCloudStartScale = new Vector3(
                        coverHeight / Mathf.Max(0.01f, coverSprite.bounds.size.x),
                        coverHeight / Mathf.Max(0.01f, coverSprite.bounds.size.y),
                        1f);
                    buildCloudRenderer.transform.localPosition = buildCloudStartPosition;
                    buildCloudRenderer.transform.localScale = buildCloudStartScale * 0.72f;
                    buildCloudRenderer.color = new Color(1f, 0.97f, 0.9f, 0f);
                    buildCloudRenderer.sortingOrder = 16;
                    buildCloudRenderer.enabled = true;
                }
                if (archerRenderer != null)
                {
                    ShowSprite(Frame(idleFrames, 0) ?? catFallback);
                    archerRenderer.enabled = true;
                    archerRenderer.color = new Color(1f, 1f, 1f, 0f);
                }
                if (towerTransform != null)
                    towerTransform.localScale = towerBaseScale * 0.96f;
                if (muzzleFlash != null) muzzleFlash.enabled = false;

                SpriteRenderer previousTowerRenderer = CreateTransitionRenderer(
                    "PreviousTowerTier",
                    previousTowerSprite,
                    previousTowerPosition,
                    previousTowerScale,
                    previousTowerColor,
                    towerRenderer.sortingOrder);
                SpriteRenderer previousCatRenderer = CreateTransitionRenderer(
                    "PreviousArcherTier",
                    previousCatSprite,
                    previousCatPosition,
                    previousCatScale,
                    previousCatColor,
                    archerRenderer != null ? archerRenderer.sortingOrder : 12);
                if (previousCatRenderer != null)
                    previousCatRenderer.flipX = previousCatFlipX;

                buildAnimation = StartCoroutine(UpgradeTierAnimation(
                    previousTowerRenderer,
                    previousCatRenderer,
                    previousTowerPosition,
                    previousTowerScale,
                    previousCatPosition));
            }

            Color tint = element == ElementType.None
                ? new Color(1f, 0.9f, 0.58f)
                : ElementVfx.GetElementColor(element);
            if (aura != null) aura.color = new Color(tint.r, tint.g, tint.b, 0.14f);
            if (muzzleFlash != null) muzzleFlash.color = Color.Lerp(tint, Color.white, 0.18f);
        }

        public void FaceTarget(float horizontalDirection)
        {
            lastCombat = Time.time;
            FaceDirection(horizontalDirection);
        }

        public void FaceDirection(float horizontalDirection)
        {
            if (Mathf.Abs(horizontalDirection) > 0.05f)
            {
                lastFaceDir = horizontalDirection < 0f ? -1 : 1;
                if (archerRenderer != null) archerRenderer.flipX = lastFaceDir < 0;
                if (muzzleFlash != null)
                    muzzleFlash.transform.localPosition = new Vector3(visualBaseOffset.x + (lastFaceDir < 0 ? -0.22f : 0.22f),
                        visualBaseOffset.y + platformHeight + 0.26f, 0f);
            }
        }

        public void ClearTarget()
        {
            lastCombat = -10f;
        }

        public void PlayShoot()
        {
            if (isBuilding) return;
            state = CatState.Attack;
            stateTime = 0f;
            animFrame = 0;
            if (muzzleFlash != null)
            {
                Color flashColor = muzzleFlash.color;
                flashColor.a = 1f;
                muzzleFlash.color = flashColor;
                muzzleFlash.enabled = true;
            }
        }

        private void Update()
        {
            if (archerRenderer == null) return;
            UpdateFireWisps();
            if (isBuilding) return;
            UpdateLevel3TowerAnimation();
            float dt = Time.deltaTime;
            stateTime += dt;

            bool hasTarget = Time.time - lastCombat < CombatHold;

            if (state == CatState.Attack)
            {
                // draw -> aim -> shoot -> recover, one-shot (no looping).
                animFrame = Mathf.Min((int)(stateTime * AttackFps), attackFrames.Length - 1);
                ShowSprite(Frame(attackFrames, animFrame));
                if (muzzleFlash != null)
                {
                    bool flashOn = stateTime < 0.12f;
                    muzzleFlash.enabled = flashOn;
                    if (flashOn)
                    {
                        var c = muzzleFlash.color;
                        c.a = Mathf.Clamp01(1f - stateTime / 0.12f);
                        muzzleFlash.color = c;
                    }
                }
                if (animFrame >= attackFrames.Length - 1 && stateTime > (animFrame + 1) / AttackFps + 0.05f)
                {
                    state = hasTarget ? CatState.Aim : CatState.Idle;
                    stateTime = 0f;
                    animFrame = 0;
                }
            }
            else if (hasTarget)
            {
                if (state != CatState.Aim)
                {
                    state = CatState.Aim;
                    stateTime = 0f;
                    animFrame = 0;
                }
                // Aim-in: ready_01 -> ready_02 -> ready_03 then hold the last frame.
                animFrame = Mathf.Min((int)(stateTime * AimFps), aimFrames.Length - 1);
                ShowSprite(Frame(aimFrames, animFrame));
                archerRenderer.flipX = lastFaceDir < 0;
                if (muzzleFlash != null) muzzleFlash.enabled = false;
            }
            else
            {
                if (state != CatState.Idle)
                {
                    state = CatState.Idle;
                    stateTime = 0f;
                    animFrame = 0;
                }
                // Loop idle set A while there is no target.
                ShowIdle();
                if (muzzleFlash != null) muzzleFlash.enabled = false;
            }
        }

        private void ShowIdle()
        {
            if (idleFrames == null || idleFrames.Length == 0)
            {
                ShowSprite(catFallback);
                return;
            }

            animFrame = (int)(stateTime * IdleFps) % idleFrames.Length;
            ShowSprite(Frame(idleFrames, animFrame));
        }

        /// <summary>
        /// All frames share one full-rect sprite size with a bottom-center
        /// pivot, so no per-frame re-anchoring is needed — the feet stay put.
        /// </summary>
        private void ShowSprite(Sprite sprite)
        {
            if (sprite != null)
                archerRenderer.sprite = sprite;
        }

        private static Sprite Frame(Sprite[] frames, int index)
        {
            if (frames == null || frames.Length == 0) return null;
            return frames[Mathf.Clamp(index, 0, frames.Length - 1)];
        }

        private void UpdateLevel3TowerAnimation()
        {
            if (visualLevel != 3 || towerRenderer == null) return;

            if (element == ElementType.Dark)
            {
                UpdateDarkTowerAnimation();
                return;
            }

            Sprite[] frames = element == ElementType.Ice
                ? iceTowerFrames
                : element == ElementType.Fire ? fireTowerFrames : null;
            if (frames == null || frames.Length == 0) return;

            float fps = element == ElementType.Ice ? Level3IceTowerFps : Level3FireTowerFps;
            int frame = Mathf.FloorToInt(Time.time * fps) % frames.Length;
            Sprite currentFrame = Frame(frames, frame);
            if (currentFrame != null && towerRenderer.sprite != currentFrame)
                towerRenderer.sprite = currentFrame;
        }

        private void UpdateDarkTowerAnimation()
        {
            if (darkTowerFrames == null || darkTowerFrames.Length == 0) return;

            int frame = Mathf.FloorToInt(Time.time * Level3DarkTowerFps) % darkTowerFrames.Length;
            Sprite currentFrame = Frame(darkTowerFrames, frame);
            if (currentFrame != null && towerRenderer.sprite != currentFrame)
                towerRenderer.sprite = currentFrame;
        }

        private void LoadTierFrames(int tier)
        {
            if (tier == 3)
            {
                if (element == ElementType.Ice)
                {
                    const string iceRoot = "CatArcher/Lv3Ice";
                    iceTowerFrames = LoadTowerFrames(
                        ref iceTowerFrames,
                        $"{iceRoot}/thap/thap_bang_anim_sheet_8x5",
                        Level3IceTowerFrameCount,
                        "Ice",
                        $"{iceRoot}/thap/thap_bang");
                    towerSprite = Frame(iceTowerFrames, 0);
                    muzzleSprite = IceMuzzleSprite;
                    baseDetailSprite = null;
                    idleFrames = Load($"{iceRoot}/meo_bang/meo_1_dung_yen_", 6);
                    aimFrames = Load($"{iceRoot}/meo_bang/meo_3_ngam_", 4);

                    Sprite[] iceDrawFrames = Load($"{iceRoot}/meo_bang/meo_2_rut_ten_", 4);
                    Sprite[] iceAttackAimFrames = Load($"{iceRoot}/meo_bang/meo_3_ngam_", 4);
                    Sprite[] iceShootFrames = Load($"{iceRoot}/meo_bang/meo_4_ban_", 4);
                    attackFrames = new Sprite[
                        iceDrawFrames.Length + iceAttackAimFrames.Length + iceShootFrames.Length + 2];
                    int iceAttackFrameIndex = 0;
                    for (int i = 0; i < iceDrawFrames.Length; i++)
                        attackFrames[iceAttackFrameIndex++] = iceDrawFrames[i];
                    for (int i = 0; i < iceAttackAimFrames.Length; i++)
                        attackFrames[iceAttackFrameIndex++] = iceAttackAimFrames[i];
                    for (int i = 0; i < iceShootFrames.Length; i++)
                        attackFrames[iceAttackFrameIndex++] = iceShootFrames[i];
                    attackFrames[iceAttackFrameIndex++] = Frame(idleFrames, idleFrames.Length - 1);
                    attackFrames[iceAttackFrameIndex] = Frame(idleFrames, 0);
                    catFallback = FirstAvailable(idleFrames);
                    return;
                }

                if (element == ElementType.Dark)
                {
                    const string darkRoot = "CatArcher/Lv3Shadow";
                    towerSprite = LoadTowerSprite($"{darkRoot}/thap/thap_bong_toi");
                    darkTowerFrames = LoadDarkTowerFrames($"{darkRoot}/thap/thap_bong_toi_anim_sheet");
                    towerSprite = Frame(darkTowerFrames, 0) ?? towerSprite;
                    muzzleSprite = DarkMuzzleSprite;
                    baseDetailSprite = null;
                    idleFrames = Load($"{darkRoot}/meo/meo_1_dung_yen_", 6);
                    aimFrames = Load($"{darkRoot}/meo/meo_3_ngam_", 4);

                    Sprite[] darkDrawFrames = Load($"{darkRoot}/meo/meo_2_rut_ten_", 4);
                    Sprite[] darkAttackAimFrames = Load($"{darkRoot}/meo/meo_3_ngam_", 4);
                    Sprite[] darkShootFrames = Load($"{darkRoot}/meo/meo_4_ban_", 4);
                    attackFrames = new Sprite[
                        darkDrawFrames.Length + darkAttackAimFrames.Length + darkShootFrames.Length + 2];
                    int darkAttackFrameIndex = 0;
                    for (int i = 0; i < darkDrawFrames.Length; i++)
                        attackFrames[darkAttackFrameIndex++] = darkDrawFrames[i];
                    for (int i = 0; i < darkAttackAimFrames.Length; i++)
                        attackFrames[darkAttackFrameIndex++] = darkAttackAimFrames[i];
                    for (int i = 0; i < darkShootFrames.Length; i++)
                        attackFrames[darkAttackFrameIndex++] = darkShootFrames[i];
                    attackFrames[darkAttackFrameIndex++] = Frame(idleFrames, idleFrames.Length - 1);
                    attackFrames[darkAttackFrameIndex] = Frame(idleFrames, 0);
                    catFallback = FirstAvailable(idleFrames);
                    return;
                }

                const string fireRoot = "CatArcher/Lv3Fire";
                fireTowerFrames = LoadTowerFrames(
                    ref fireTowerFrames,
                    $"{fireRoot}/thap/thap_nham_thach_anim_sheet_8x5",
                    Level3FireTowerFrameCount,
                    "Lava",
                    $"{fireRoot}/thap/thap_nham_thach");
                towerSprite = Frame(fireTowerFrames, 0);
                muzzleSprite = LavaMuzzleSprite;
                if (muzzleSprite == null)
                    muzzleSprite = LoadSingle("CatArcher/Lv1/muzzle_burst");
                baseDetailSprite = null;
                idleFrames = Load($"{fireRoot}/meo/meo_1_dung_yen_", 6);
                aimFrames = Load($"{fireRoot}/meo/meo_3_ngam_", 4);

                Sprite[] drawFrames = Load($"{fireRoot}/meo/meo_2_rut_ten_", 4);
                Sprite[] attackAimFrames = Load($"{fireRoot}/meo/meo_3_ngam_", 4);
                Sprite[] shootFrames = Load($"{fireRoot}/meo/meo_4_ban_", 4);
                attackFrames = new Sprite[
                    drawFrames.Length + attackAimFrames.Length + shootFrames.Length + 2];
                int attackFrameIndex = 0;
                for (int i = 0; i < drawFrames.Length; i++)
                    attackFrames[attackFrameIndex++] = drawFrames[i];
                for (int i = 0; i < attackAimFrames.Length; i++)
                    attackFrames[attackFrameIndex++] = attackAimFrames[i];
                for (int i = 0; i < shootFrames.Length; i++)
                    attackFrames[attackFrameIndex++] = shootFrames[i];
                attackFrames[attackFrameIndex++] = Frame(idleFrames, idleFrames.Length - 1);
                attackFrames[attackFrameIndex] = Frame(idleFrames, 0);
                catFallback = FirstAvailable(idleFrames);
                return;
            }

            string resourceRoot = $"CatArcher/Lv{tier}";
            towerSprite = LoadTowerSprite($"{resourceRoot}/tower_lv{tier}_empty");
            muzzleSprite = LoadSingle($"{resourceRoot}/muzzle_burst");
            if (muzzleSprite == null)
                muzzleSprite = LoadSingle("CatArcher/Lv1/muzzle_burst");
            baseDetailSprite = tier == 1 ? LoadSingle("CatArcher/Lv1/rocks_moss") : null;
            idleFrames = Load($"{resourceRoot}/idle_a_", 6);
            aimFrames = Load($"{resourceRoot}/ready_", 3);
            attackFrames = new[]
            {
                LoadSingle($"{resourceRoot}/draw"),
                LoadSingle($"{resourceRoot}/aim"),
                LoadSingle($"{resourceRoot}/shoot"),
                LoadSingle($"{resourceRoot}/recover"),
            };
            catFallback = FirstAvailable(idleFrames);
        }

        private static Sprite[] LoadTowerFrames(
            ref Sprite[] cache, string resourcePath, int count, string towerName, string fallbackPath)
        {
            if (cache != null && cache.Length == count && cache[0] != null)
                return cache;

            Texture2D sheet = Resources.Load<Texture2D>(resourcePath);
            if (sheet == null)
            {
                Debug.LogError($"Missing {towerName.ToLowerInvariant()} archer tower animation sheet at Resources/{resourcePath}.png.");
                Sprite fallback = LoadTowerSprite(fallbackPath);
                return fallback != null ? new[] { fallback } : null;
            }

            const int columns = 8;
            const int rows = 5;
            if (sheet.width < columns || sheet.height < rows || columns * rows != count)
            {
                Debug.LogError($"{towerName} archer tower sheet dimensions {sheet.width}x{sheet.height} are too small for an 8x5 layout.");
                return null;
            }

            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                int column = i % columns;
                int rowFromTop = i / columns;
                int xMin = Mathf.RoundToInt(column * sheet.width / (float)columns);
                int xMax = Mathf.RoundToInt((column + 1) * sheet.width / (float)columns);
                int yMin = Mathf.RoundToInt((rows - rowFromTop - 1) * sheet.height / (float)rows);
                int yMax = Mathf.RoundToInt((rows - rowFromTop) * sheet.height / (float)rows);
                frames[i] = Sprite.Create(
                    sheet,
                    new Rect(xMin, yMin, xMax - xMin, yMax - yMin),
                    new Vector2(0.5f, 0f),
                    100f);
                frames[i].name = $"Archer{towerName}Tower_{i:D2}";
            }

            cache = frames;
            return cache;
        }

        private static Sprite[] LoadDarkTowerFrames(string resourcePath)
        {
            if (darkTowerFrames != null && darkTowerFrames.Length == Level3DarkTowerFrameCount &&
                darkTowerFrames[0] != null)
                return darkTowerFrames;

            Texture2D sheet = Resources.Load<Texture2D>(resourcePath);
            if (sheet == null)
            {
                Debug.LogError($"Missing Shadow archer tower animation sheet at Resources/{resourcePath}.png.");
                return null;
            }

            const int columns = 6;
            const int rows = 4;
            if (sheet.width % columns != 0 || sheet.height % rows != 0)
            {
                Debug.LogError(
                    $"Shadow archer tower sheet dimensions {sheet.width}x{sheet.height} do not fit a 6x4 layout.");
                return null;
            }

            int frameWidth = sheet.width / columns;
            int frameHeight = sheet.height / rows;
            var frames = new Sprite[Level3DarkTowerFrameCount];
            for (int i = 0; i < frames.Length; i++)
            {
                int column = i % columns;
                int rowFromTop = i / columns;
                int xMin = column * frameWidth;
                int yMin = (rows - rowFromTop - 1) * frameHeight;
                frames[i] = Sprite.Create(
                    sheet,
                    new Rect(xMin, yMin, frameWidth, frameHeight),
                    new Vector2(0.5f, 0f),
                    100f);
                frames[i].name = $"ArcherShadowTower_{i:D2}";
            }

            darkTowerFrames = frames;
            return darkTowerFrames;
        }

        private static Sprite[] LoadLavaArrowFrames()
        {
            if (fireArrowFrames != null && fireArrowFrames.Length == Level3FireArrowFrameCount + 1 &&
                fireArrowFrames[0] != null)
                return fireArrowFrames;

            Sprite[] trailFrames = LoadLevel3EffectFrames(
                ref fireArrowTrailFrames, "Lv3Fire", "fx", "ten_ban_", 1, Level3FireArrowFrameCount);
            Sprite arrowSprite = LavaArrowSprite;
            if (trailFrames == null || arrowSprite == null) return null;

            fireArrowFrames = new Sprite[trailFrames.Length + 1];
            fireArrowFrames[0] = arrowSprite;
            for (int i = 0; i < trailFrames.Length; i++)
                fireArrowFrames[i + 1] = trailFrames[i];
            return fireArrowFrames;
        }

        private static Sprite[] LoadDarkArrowFrames()
        {
            if (darkArrowFrames != null && darkArrowFrames.Length == Level3DarkArrowFrameCount + 1 &&
                darkArrowFrames[0] != null)
                return darkArrowFrames;

            Sprite[] trailFrames = LoadLevel3EffectFrames(
                ref darkArrowTrailFrames, "Lv3Shadow", "fx", "ten_ban_", 1,
                Level3DarkArrowFrameCount, 600f);
            Sprite arrowSprite = DarkArrowSprite;
            if (trailFrames == null || arrowSprite == null) return null;

            darkArrowFrames = new Sprite[trailFrames.Length + 1];
            darkArrowFrames[0] = arrowSprite;
            for (int i = 0; i < trailFrames.Length; i++)
                darkArrowFrames[i + 1] = trailFrames[i];
            return darkArrowFrames;
        }

        private static Sprite[] LoadIceArrowFrames()
        {
            if (iceArrowFrames != null && iceArrowFrames.Length == Level3IceArrowFrameCount + 1 &&
                iceArrowFrames[0] != null)
                return iceArrowFrames;

            Sprite[] trailFrames = LoadLevel3EffectFrames(
                ref iceArrowTrailFrames, "Lv3Ice", "fx_bang", "ten_ban_", 1, Level3IceArrowFrameCount);
            Sprite arrowSprite = IceArrowSprite;
            if (trailFrames == null || arrowSprite == null) return null;

            iceArrowFrames = new Sprite[trailFrames.Length + 1];
            iceArrowFrames[0] = arrowSprite;
            for (int i = 0; i < trailFrames.Length; i++)
                iceArrowFrames[i + 1] = trailFrames[i];
            return iceArrowFrames;
        }

        private static Sprite LoadIceEffectSprite(ref Sprite cache, string relativePath, float pixelsPerUnit)
        {
            return LoadLevel3EffectSprite(ref cache, "Lv3Ice", relativePath, pixelsPerUnit);
        }

        private static Sprite LoadLevel3EffectSprite(
            ref Sprite cache, string resourceFolder, string relativePath, float pixelsPerUnit)
        {
            if (cache != null) return cache;
            string path = $"CatArcher/{resourceFolder}/{relativePath}";
            Texture2D texture = Resources.Load<Texture2D>(path);
            if (texture == null)
            {
                Debug.LogError($"Missing level-3 archer effect at Resources/{path}.png.");
                return null;
            }

            cache = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit);
            cache.name = $"Archer{resourceFolder}_{System.IO.Path.GetFileNameWithoutExtension(relativePath)}";
            return cache;
        }

        private static Sprite[] LoadLevel3EffectFrames(
            ref Sprite[] cache, string resourceFolder, string effectsFolder,
            string filePrefix, int firstFrame, int count, float pixelsPerUnit = 400f)
        {
            if (cache != null && cache.Length == count && cache[0] != null)
                return cache;

            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                string path = $"CatArcher/{resourceFolder}/{effectsFolder}/{filePrefix}{firstFrame + i:D2}";
                Texture2D texture = Resources.Load<Texture2D>(path);
                if (texture == null)
                {
                    Debug.LogError($"Missing level-3 archer effect frame at Resources/{path}.png.");
                    return null;
                }

                frames[i] = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f),
                    pixelsPerUnit);
                frames[i].name = $"Archer{resourceFolder}_{filePrefix}{firstFrame + i:D2}";
            }

            cache = frames;
            return cache;
        }

        private void LoadSharedEffects()
        {
            dustSprite = LoadSingle("CatArcher/Lv1/dust_puff_small");
            buildCloudSprite = LoadSingle("CatArcher/Lv1/dust_cloud_big");
            upgradeSmokeFrames = LoadCenteredFrames("Effects/SmokeDust/smoke_", UpgradeSmokeFrameCount);
            sparkleSprite = LoadSingle("CatArcher/Lv1/sparkles");
        }

        /// <summary>
        /// Textures are imported with Sprite Mode = Multiple, so plain
        /// Resources.Load&lt;Sprite&gt; returns null — load every sub-sprite
        /// of the texture and take the first one.
        /// </summary>
        private static Sprite[] Load(string prefix, int count)
        {
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
                frames[i] = LoadSingle($"{prefix}{i + 1:D2}");
            return frames;
        }

        private static Sprite[] LoadCenteredFrames(string prefix, int count)
        {
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                var texture = Resources.Load<Texture2D>($"{prefix}{i:D2}");
                if (texture == null) return null;
                frames[i] = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
            }
            return frames;
        }

        /// <summary>
        /// Loads the whole texture and creates a full-rect sprite with a
        /// bottom-center pivot. This bypasses Unity's auto-slice/trim
        /// (Sprite Mode = Multiple), so every frame keeps the same size and
        /// the feet never jitter between frames.
        /// </summary>
        private static Sprite LoadSingle(string path)
        {
            var texture = Resources.Load<Texture2D>(path);
            if (texture == null) return null;
            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0f), 100f);
        }

        private static Sprite FirstAvailable(Sprite[] frames)
        {
            if (frames == null) return null;
            for (int i = 0; i < frames.Length; i++)
                if (frames[i] != null) return frames[i];
            return null;
        }

        /// <summary>
        /// Tower sprite uses a bottom-center pivot to align with the visual base offset.
        /// </summary>
        private static Sprite LoadTowerSprite(string resourcePath)
        {
            var texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null) return null;
            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0f), 100f);
        }

        private void ApplyTowerSprite(Sprite sprite)
        {
            if (towerRenderer == null) return;
            towerRenderer.sprite = sprite;
            if (sprite != null)
            {
                float scale = towerTargetWidth / Mathf.Max(0.01f, sprite.bounds.size.x);
                towerBaseScale = Vector3.one * scale;
                towerTransform.localScale = towerBaseScale;
                towerHeight = sprite.bounds.size.y * scale;
                towerRenderer.color = new Color(1.04f, 1.03f, 0.99f, 1f);
                towerFinalColor = towerRenderer.color;
            }
            else towerHeight = 1.36f;
            float platformHeightRatio = visualLevel == 1
                ? Level1PlatformHeightRatio
                : visualLevel == 3
                    ? element == ElementType.Ice
                        ? Level3IcePlatformHeightRatio
                        : element == ElementType.Dark
                            ? Level3DarkPlatformHeightRatio
                            : Level3FirePlatformHeightRatio
                    : Level2PlatformHeightRatio;
            platformHeight = towerHeight * platformHeightRatio;
            if (archerTransform != null)
            {
                archerBasePos = new Vector3(visualBaseOffset.x, visualBaseOffset.y + platformHeight, 0f);
                archerTransform.localPosition = archerBasePos;
                archerTransform.localScale = Vector3.one * GetCatScale(visualLevel);
            }
            if (aura != null)
            {
                aura.transform.localPosition = new Vector3(
                    visualBaseOffset.x,
                    visualBaseOffset.y + towerHeight * 0.3f,
                    0f);
                aura.transform.localScale = new Vector3(
                    glowFootprintDiameter * 1.2f,
                    towerHeight * 0.85f,
                    1f);
            }
            if (muzzleFlash != null)
            {
                muzzleFlash.sprite = muzzleSprite != null ? muzzleSprite : GlowSprite();
                muzzleFlash.transform.localScale = Vector3.one * GetMuzzleScale(visualLevel);
                muzzleFlash.transform.localPosition = new Vector3(visualBaseOffset.x + 0.22f,
                    visualBaseOffset.y + platformHeight + 0.26f, 0f);
            }
        }

        private float GetTowerWidthRatio(int tier)
        {
            if (tier == 1) return Level1TowerWidthRatio;
            if (tier == 3)
                return element == ElementType.Ice
                    ? Level3IceTowerWidthRatio
                    : element == ElementType.Dark ? Level3DarkTowerWidthRatio : Level3FireTowerWidthRatio;
            return Level2TowerWidthRatio;
        }

        private float GetCatScale(int tier)
        {
            if (tier != 3) return CatScale;
            return element == ElementType.Ice
                ? Level3IceCatScale
                : element == ElementType.Dark ? Level3DarkCatScale : Level3FireCatScale;
        }

        private float GetMuzzleScale(int tier)
        {
            if (tier != 3) return 0.28f;
            return element == ElementType.Ice
                ? Level3IceMuzzleScale
                : element == ElementType.Dark ? Level3DarkMuzzleScale : Level3FireMuzzleScale;
        }

        private SpriteRenderer CreateTransitionRenderer(
            string objectName,
            Sprite sprite,
            Vector3 localPosition,
            Vector3 localScale,
            Color color,
            int sortingOrder)
        {
            if (sprite == null) return null;

            var transitionObject = new GameObject(objectName);
            transitionObject.transform.SetParent(transform, false);
            transitionObject.transform.localPosition = localPosition;
            transitionObject.transform.localScale = localScale;
            var transitionRenderer = transitionObject.AddComponent<SpriteRenderer>();
            transitionRenderer.sprite = sprite;
            transitionRenderer.color = color;
            transitionRenderer.sortingOrder = sortingOrder;
            return transitionRenderer;
        }

        private IEnumerator UpgradeTierAnimation(
            SpriteRenderer previousTowerRenderer,
            SpriteRenderer previousCatRenderer,
            Vector3 previousTowerPosition,
            Vector3 previousTowerScale,
            Vector3 previousCatPosition)
        {
            SpawnBuildParticle(
                dustSprite,
                new Vector3(visualBaseOffset.x, visualBaseOffset.y, 0f),
                glowFootprintDiameter * 0.9f,
                glowFootprintDiameter * 0.42f,
                13,
                0.38f,
                new Vector3(0f, glowFootprintDiameter * 0.1f, 0f),
                new Color(1f, 1f, 1f, 0.68f));

            float transitionDuration = upgradeSmokeFrames != null
                ? upgradeSmokeFrames.Length / UpgradeSmokeFps
                : 0.96f;
            float previousTowerAlpha = previousTowerRenderer != null ? previousTowerRenderer.color.a : 1f;
            float previousCatAlpha = previousCatRenderer != null ? previousCatRenderer.color.a : 1f;
            float elapsed = 0f;
            while (elapsed < transitionDuration)
            {
                float t = Mathf.Clamp01(elapsed / transitionDuration);
                float coverProgress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.42f));
                float revealProgress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.36f) / 0.64f));
                float smokeOpacity = t < 0.42f ? coverProgress : 1f - revealProgress;
                if (previousTowerRenderer != null)
                {
                    Color color = previousTowerRenderer.color;
                    color.a = Mathf.Lerp(previousTowerAlpha, 0f, coverProgress);
                    previousTowerRenderer.color = color;
                    previousTowerRenderer.transform.localPosition = previousTowerPosition;
                    previousTowerRenderer.transform.localScale = previousTowerScale;
                }
                if (towerRenderer != null)
                {
                    Color color = towerFinalColor;
                    color.a = revealProgress;
                    towerRenderer.color = color;
                }
                if (previousCatRenderer != null)
                {
                    Color color = previousCatRenderer.color;
                    color.a = Mathf.Lerp(previousCatAlpha, 0f, coverProgress);
                    previousCatRenderer.color = color;
                }
                if (archerRenderer != null)
                {
                    Color color = Color.white;
                    color.a = revealProgress;
                    archerRenderer.color = color;
                }
                if (archerTransform != null)
                    archerTransform.localPosition = Vector3.Lerp(previousCatPosition, archerBasePos, revealProgress);
                if (towerTransform != null)
                    towerTransform.localScale = towerBaseScale * Mathf.Lerp(0.96f, 1f, revealProgress);
                if (buildCloudRenderer != null)
                {
                    if (upgradeSmokeFrames != null)
                    {
                        int smokeFrame = Mathf.Clamp(
                            Mathf.FloorToInt(elapsed * UpgradeSmokeFps),
                            0,
                            upgradeSmokeFrames.Length - 1);
                        buildCloudRenderer.sprite = upgradeSmokeFrames[smokeFrame];
                        buildCloudRenderer.color = Color.white;
                    }
                    else
                    {
                        Color color = buildCloudRenderer.color;
                        color.a = 0.98f * smokeOpacity;
                        buildCloudRenderer.color = color;
                    }
                    float cloudScale = t < 0.42f
                        ? Mathf.Lerp(0.72f, 1f, coverProgress)
                        : Mathf.Lerp(1f, 1.2f, revealProgress);
                    buildCloudRenderer.transform.localPosition = buildCloudStartPosition +
                        Vector3.up * towerHeight * 0.12f * revealProgress;
                    buildCloudRenderer.transform.localScale = buildCloudStartScale * cloudScale;
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            if (previousTowerRenderer != null) Destroy(previousTowerRenderer.gameObject);
            if (previousCatRenderer != null) Destroy(previousCatRenderer.gameObject);
            if (towerRenderer != null) towerRenderer.color = towerFinalColor;
            if (constructionOverlay != null) constructionOverlay.enabled = false;
            if (buildCloudRenderer != null) buildCloudRenderer.enabled = false;
            if (archerRenderer != null) archerRenderer.color = Color.white;
            if (archerTransform != null) archerTransform.localPosition = archerBasePos;
            if (towerTransform != null)
            {
                towerTransform.localPosition = new Vector3(visualBaseOffset.x, visualBaseOffset.y, 0f);
                towerTransform.localScale = towerBaseScale;
            }
            if (baseDetails != null)
            {
                for (int i = 0; i < baseDetails.Length; i++)
                    baseDetails[i].enabled = visualLevel == 1 && baseDetails[i].sprite != null;
            }
            SpawnBuildParticle(
                sparkleSprite,
                archerBasePos + Vector3.up * glowFootprintDiameter * 0.18f,
                glowFootprintDiameter * 0.64f,
                glowFootprintDiameter * 0.36f,
                13,
                0.38f,
                Vector3.up * glowFootprintDiameter * 0.08f,
                Color.white);

            state = CatState.Idle;
            stateTime = 0f;
            animFrame = 0;
            isBuilding = false;
            ShowIdle();
            buildAnimation = null;
        }

        private void CreateGroundGlow(float footprintDiameter)
        {
            var glowObject = new GameObject("TowerElementalGlow");
            glowObject.transform.SetParent(transform, false);
            glowObject.transform.localPosition = new Vector3(visualBaseOffset.x, visualBaseOffset.y + towerHeight * 0.3f, 0f);
            glowObject.transform.localScale = new Vector3(footprintDiameter * 1.2f, towerHeight * 0.85f, 1f);
            aura = glowObject.AddComponent<SpriteRenderer>();
            aura.sprite = GlowSprite();
            aura.color = new Color(1f, 0.82f, 0.42f, 0.14f);
            aura.sortingOrder = 8;
        }

        private void UpdateFireWisps()
        {
            bool shouldShow = visualLevel == 3 && element == ElementType.Fire && !isBuilding;
            if (!shouldShow)
            {
                if (fireWisps != null)
                {
                    for (int i = 0; i < fireWisps.Length; i++)
                        if (fireWisps[i] != null) fireWisps[i].enabled = false;
                }
                return;
            }

            if (fireWisps == null)
                CreateFireWisps();

            for (int i = 0; i < fireWisps.Length; i++)
            {
                SpriteRenderer wisp = fireWisps[i];
                if (wisp == null) continue;

                float phase = Time.time * 2.6f + fireWispPhases[i];
                float flicker = 0.5f + 0.5f * Mathf.Sin(phase);
                wisp.enabled = true;
                wisp.transform.localPosition = fireWispPositions[i] + new Vector3(
                    Mathf.Sin(phase * 0.7f) * 0.025f,
                    Mathf.Sin(phase * 0.55f) * 0.035f,
                    0f);
                wisp.transform.localScale = fireWispScales[i] * Mathf.Lerp(0.9f, 1.14f, flicker);
                wisp.transform.localRotation = Quaternion.identity;
                wisp.color = new Color(1f, 0.78f, 0.54f, Mathf.Lerp(0.48f, 0.72f, flicker));
            }

            if (aura != null)
            {
                Color auraColor = ElementVfx.GetElementColor(ElementType.Fire);
                auraColor.a = 0.11f + Mathf.Sin(Time.time * 2.4f) * 0.025f;
                aura.color = auraColor;
            }
        }

        private void CreateFireWisps()
        {
            Sprite flameSprite = FireWispSprite();
            const int count = 14;
            float[] xRatios =
            {
                -0.5f, -0.52f, -0.5f, -0.46f,
                0.5f, 0.52f, 0.5f, 0.46f,
                -0.38f, -0.13f, 0.13f, 0.38f,
                -0.18f, 0.18f
            };
            float[] yRatios =
            {
                0.14f, 0.35f, 0.57f, 0.79f,
                0.18f, 0.4f, 0.62f, 0.84f,
                0.05f, 0.03f, 0.03f, 0.05f,
                0.93f, 0.93f
            };
            fireWisps = new SpriteRenderer[count];
            fireWispPositions = new Vector3[count];
            fireWispScales = new Vector3[count];
            fireWispPhases = new float[count];

            for (int i = 0; i < count; i++)
            {
                var wispObject = new GameObject($"TowerFireWisp{i + 1}");
                wispObject.transform.SetParent(transform, false);
                var wisp = wispObject.AddComponent<SpriteRenderer>();
                wisp.sprite = flameSprite;
                wisp.sortingOrder = 11;
                wisp.enabled = false;
                fireWisps[i] = wisp;
                fireWispPositions[i] = new Vector3(
                    visualBaseOffset.x + towerTargetWidth * xRatios[i],
                    visualBaseOffset.y + towerHeight * yRatios[i],
                    0f);
                fireWispScales[i] = new Vector3(0.18f, 0.32f, 1f);
                fireWispPhases[i] = i * 1.7f;
            }
        }

        private void CreateGroundShadow(float footprintDiameter)
        {
            var shadowObject = new GameObject("TowerGroundShadow");
            shadowObject.transform.SetParent(transform, false);
            shadowObject.transform.localPosition = new Vector3(
                visualBaseOffset.x + footprintDiameter * 0.06f,
                visualBaseOffset.y - footprintDiameter * 0.03f,
                0f);
            Sprite shadowSprite = GlowSprite();
            shadowObject.transform.localScale = new Vector3(
                footprintDiameter * 1.2f / shadowSprite.bounds.size.x,
                footprintDiameter * 0.42f / shadowSprite.bounds.size.y,
                1f);
            var groundShadow = shadowObject.AddComponent<SpriteRenderer>();
            groundShadow.sprite = shadowSprite;
            groundShadow.color = new Color(0.12f, 0.1f, 0.08f, 0.36f);
            groundShadow.sortingOrder = 9;
        }

        private void CreateBaseDetails(float footprintDiameter)
        {
            if (baseDetailSprite == null) return;
            baseDetails = new SpriteRenderer[2];
            for (int i = 0; i < baseDetails.Length; i++)
            {
                var detailObject = new GameObject($"TowerBaseDetail{i + 1}");
                detailObject.transform.SetParent(transform, false);
                bool onLeft = i == 0;
                detailObject.transform.localPosition = new Vector3(
                    visualBaseOffset.x + (onLeft ? -1f : 1f) * footprintDiameter * 0.31f,
                    visualBaseOffset.y + footprintDiameter * 0.015f,
                    0f);
                detailObject.transform.localScale = new Vector3(
                    footprintDiameter * 0.36f / Mathf.Max(0.01f, baseDetailSprite != null ? baseDetailSprite.bounds.size.x : 1f),
                    footprintDiameter * 0.24f / Mathf.Max(0.01f, baseDetailSprite != null ? baseDetailSprite.bounds.size.y : 1f),
                    1f);

                var detailRenderer = detailObject.AddComponent<SpriteRenderer>();
                detailRenderer.sprite = baseDetailSprite;
                detailRenderer.sortingOrder = 11;
                detailRenderer.flipX = !onLeft;
                detailRenderer.enabled = false;
                baseDetails[i] = detailRenderer;
            }
        }

        private void CreateConstructionCover()
        {
            if (towerSprite != null)
            {
                if (constructionOverlay == null)
                {
                    var overlayObject = new GameObject("TowerConstructionOverlay");
                    overlayObject.transform.SetParent(towerTransform, false);
                    constructionOverlay = overlayObject.AddComponent<SpriteRenderer>();
                }
                constructionOverlay.sprite = towerSprite;
                constructionOverlay.sortingOrder = 11;
                constructionOverlayColor = new Color(0.72f, 0.64f, 0.52f, 0.9f);
                constructionOverlay.color = constructionOverlayColor;
                constructionOverlay.enabled = true;

                Color hiddenTowerColor = towerFinalColor;
                hiddenTowerColor.a = 0f;
                towerRenderer.color = hiddenTowerColor;
            }

            if (buildCloudSprite == null)
            {
                if (buildCloudRenderer != null) buildCloudRenderer.enabled = false;
                return;
            }
            if (buildCloudRenderer == null)
            {
                var cloudObject = new GameObject("TowerConstructionDust");
                cloudObject.transform.SetParent(transform, false);
                buildCloudRenderer = cloudObject.AddComponent<SpriteRenderer>();
            }
            buildCloudStartPosition = new Vector3(
                visualBaseOffset.x,
                visualBaseOffset.y + towerHeight * 0.18f,
                0f);
            buildCloudRenderer.transform.localPosition = buildCloudStartPosition;
            buildCloudStartScale = new Vector3(
                towerTargetWidth * 1.25f / Mathf.Max(0.01f, buildCloudSprite.bounds.size.x),
                towerHeight * 0.62f / Mathf.Max(0.01f, buildCloudSprite.bounds.size.y),
                1f);
            buildCloudRenderer.transform.localScale = buildCloudStartScale * 0.82f;
            buildCloudRenderer.sprite = buildCloudSprite;
            buildCloudRenderer.sortingOrder = 12;
            buildCloudRenderer.color = new Color(1f, 0.92f, 0.8f, 0.9f);
            buildCloudRenderer.enabled = true;
        }

        private IEnumerator BuildTowerAnimation()
        {
            isBuilding = true;
            SpawnBuildParticle(
                dustSprite,
                new Vector3(visualBaseOffset.x, visualBaseOffset.y, 0f),
                glowFootprintDiameter * 1.1f,
                glowFootprintDiameter * 0.52f,
                11,
                0.42f,
                new Vector3(0f, glowFootprintDiameter * 0.12f, 0f),
                new Color(1f, 1f, 1f, 0.78f));

            const float constructionDuration = 0.5f;
            float elapsed = 0f;
            while (elapsed < constructionDuration)
            {
                float t = Mathf.Clamp01(elapsed / constructionDuration);
                float reveal = Mathf.SmoothStep(0f, 1f, t);
                if (towerRenderer != null)
                {
                    Color bodyColor = towerFinalColor;
                    bodyColor.a = reveal;
                    towerRenderer.color = bodyColor;
                }
                if (constructionOverlay != null)
                {
                    Color overlayColor = constructionOverlayColor;
                    overlayColor.a = constructionOverlayColor.a * (1f - reveal);
                    constructionOverlay.color = overlayColor;
                }
                if (buildCloudRenderer != null)
                {
                    Color cloudColor = buildCloudRenderer.color;
                    cloudColor.a = 0.9f * (1f - reveal);
                    buildCloudRenderer.color = cloudColor;
                    buildCloudRenderer.transform.localPosition = buildCloudStartPosition +
                        Vector3.up * glowFootprintDiameter * 0.12f * reveal;
                    buildCloudRenderer.transform.localScale = buildCloudStartScale * Mathf.Lerp(0.82f, 1.08f, reveal);
                }
                float shake = Mathf.Sin(elapsed * 58f) * 0.018f * (1f - t);
                towerTransform.localPosition = new Vector3(visualBaseOffset.x + shake, visualBaseOffset.y, 0f);
                elapsed += Time.deltaTime;
                yield return null;
            }

            towerRenderer.color = towerFinalColor;
            if (constructionOverlay != null) constructionOverlay.enabled = false;
            if (buildCloudRenderer != null) buildCloudRenderer.enabled = false;
            towerTransform.localPosition = new Vector3(visualBaseOffset.x, visualBaseOffset.y, 0f);
            towerTransform.localScale = towerBaseScale;

            SpawnBuildParticle(
                dustSprite,
                new Vector3(visualBaseOffset.x, visualBaseOffset.y, 0f),
                glowFootprintDiameter * 1.2f,
                glowFootprintDiameter * 0.56f,
                11,
                0.46f,
                new Vector3(0f, glowFootprintDiameter * 0.16f, 0f),
                new Color(1f, 1f, 1f, 0.82f));
            SpawnBuildParticle(
                sparkleSprite,
                archerBasePos + Vector3.up * glowFootprintDiameter * 0.22f,
                glowFootprintDiameter * 0.72f,
                glowFootprintDiameter * 0.4f,
                13,
                0.42f,
                Vector3.up * glowFootprintDiameter * 0.12f,
                Color.white);
            if (baseDetails != null)
            {
                for (int i = 0; i < baseDetails.Length; i++)
                    baseDetails[i].enabled = baseDetails[i].sprite != null;
            }

            archerRenderer.enabled = true;
            archerTransform.localPosition = archerBasePos + Vector3.down * 0.14f;
            const float catEntryDuration = 0.26f;
            elapsed = 0f;
            while (elapsed < catEntryDuration)
            {
                float t = Mathf.Clamp01(elapsed / catEntryDuration);
                float jumpOffset = -0.14f * (1f - t) + Mathf.Sin(t * Mathf.PI) * 0.16f;
                archerTransform.localPosition = archerBasePos + Vector3.up * jumpOffset;
                if (aimFrames != null && aimFrames.Length > 0)
                    ShowSprite(Frame(aimFrames, Mathf.Min((int)(t * aimFrames.Length), aimFrames.Length - 1)));
                else
                    ShowSprite(catFallback);
                elapsed += Time.deltaTime;
                yield return null;
            }

            archerTransform.localPosition = archerBasePos;
            state = CatState.Idle;
            stateTime = 0f;
            animFrame = 0;
            isBuilding = false;
            ShowIdle();
            buildAnimation = null;
        }

        private void SpawnBuildParticle(
            Sprite sprite,
            Vector3 localPosition,
            float targetWidth,
            float targetHeight,
            int sortingOrder,
            float duration,
            Vector3 drift,
            Color tint)
        {
            if (sprite == null) return;

            var particleObject = new GameObject("TowerBuildParticle");
            particleObject.transform.SetParent(transform, false);
            particleObject.transform.localPosition = localPosition;
            particleObject.transform.localScale = new Vector3(
                targetWidth / Mathf.Max(0.01f, sprite.bounds.size.x),
                targetHeight / Mathf.Max(0.01f, sprite.bounds.size.y),
                1f);
            var particleRenderer = particleObject.AddComponent<SpriteRenderer>();
            particleRenderer.sprite = sprite;
            particleRenderer.sortingOrder = sortingOrder;
            particleRenderer.color = tint;
            StartCoroutine(AnimateBuildParticle(particleRenderer, localPosition, duration, drift));
        }

        private IEnumerator AnimateBuildParticle(SpriteRenderer particleRenderer, Vector3 startPosition, float duration, Vector3 drift)
        {
            Transform particleTransform = particleRenderer.transform;
            Vector3 startScale = particleTransform.localScale;
            Color startColor = particleRenderer.color;
            float elapsed = 0f;
            while (elapsed < duration && particleRenderer != null)
            {
                float t = Mathf.Clamp01(elapsed / duration);
                particleTransform.localPosition = startPosition + drift * t;
                particleTransform.localScale = startScale * Mathf.Lerp(0.85f, 1.2f, t);
                Color color = startColor;
                color.a = startColor.a * (1f - t);
                particleRenderer.color = color;
                elapsed += Time.deltaTime;
                yield return null;
            }

            if (particleRenderer != null)
                Destroy(particleRenderer.gameObject);
        }

        private static Sprite FireWispSprite()
        {
            if (fireWispSprite != null) return fireWispSprite;

            const int width = 48;
            const int height = 72;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = "ArcherTowerFireWisp";
            texture.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float t = y / (float)(height - 1);
                float tipTaper = t > 0.82f ? (1f - t) / 0.18f : 1f;
                float halfWidth = (width * 0.06f + Mathf.Sin(t * Mathf.PI) * width * 0.28f) * tipTaper;
                float centerX = width * 0.5f + Mathf.Sin(t * 5.2f) * width * 0.07f;
                float distance = Mathf.Abs(x - centerX) / Mathf.Max(0.01f, halfWidth);
                float alpha = 1f - Mathf.SmoothStep(0.68f, 1f, distance);
                alpha *= Mathf.Clamp01((1f - t) * 5f + 0.18f);
                float core = Mathf.Clamp01(1f - distance);
                Color color = Color.Lerp(
                    new Color(1f, 0.23f, 0.025f),
                    new Color(1f, 0.82f, 0.18f),
                    Mathf.SmoothStep(0.15f, 0.9f, core));
                texture.SetPixel(x, y, new Color(color.r, color.g, color.b, alpha));
            }
            texture.Apply();
            fireWispSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0f),
                48f);
            return fireWispSprite;
        }

        private static Sprite GlowSprite()
        {
            if (glowSprite != null) return glowSprite;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "ArcherTowerSoftGlow";
            texture.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 31.5f;
                float alpha = Mathf.Clamp01(1f - distance);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
            }
            texture.Apply();
            glowSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            return glowSprite;
        }
    }
}
