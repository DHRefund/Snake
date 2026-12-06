using Spine;
using Spine.Unity;
using UnityEngine;

namespace SnakeApple.Presentation.Snake
{
    /// <summary>
    /// Presentation component managing the Spine 2D expressive head rig (ADR-007).
    /// Handles FSM animation states: idle, open_mouth, eating, hit_wall, die, win.
    /// Supports dynamic skin switching (skin_cat, skin_dog, skin_tiger, etc.).
    /// </summary>
    public sealed class SnakeSpineHead : MonoBehaviour
    {
        [Header("Spine Components")]
        [SerializeField] private SkeletonGraphic skeletonGraphic;

        [Header("Skin Settings")]
        [SerializeField] private string currentSkinName = "skin_cat";

        [Header("Animation Names")]
        [SerializeField] private string idleAnim = "idle_1";      // resting pose (still)
        [SerializeField] private string blinkAnim = "idle_2";     // one blink, played at random intervals
        [SerializeField] private string startAnim = "start";
        [SerializeField] private string openMouthAnim = "open_mouth";
        [SerializeField] private string eatAnim = "eating";
        [SerializeField] private string hitWallAnim = "hit_wall";
        [SerializeField] private string dieAnim = "die";
        [SerializeField] private string winAnim = "win";

        private Skeleton skeleton;
        private Spine.AnimationState animState;
        private bool isInitialized;

        public bool IsInitialized => isInitialized;
        public string CurrentSkinName => currentSkinName;
        public SkeletonGraphic SkeletonGraphic => skeletonGraphic;

        private static SkeletonDataAsset cachedSkeletonData;

        // The head mesh spans y = 2.17 .. 489.17 rig units above the rig origin (487 units tall), x about 480 units.
        private const float RigBottom = 2.17f;
        private const float RigHeight = 487f;
        private const float RigWidth = 480f;

        // Places a head rect inside its segment so the head is exactly one segment tall with its bottom on the
        // segment's lower edge, lined up with the body's outline. size: the head segment's size; cellWidth: one
        // board cell (the head is nudged back 0.0652 cells to meet the neck).
        public static void PlaceInSegment(RectTransform spineRect, Vector2 size, float cellWidth)
        {
            var scaleY = size.y / RigHeight;
            spineRect.anchorMin = spineRect.anchorMax = spineRect.pivot = new Vector2(0.5f, 0.5f);
            spineRect.localPosition = new Vector3(-cellWidth * 0.0652f, -size.y * 0.5f - RigBottom * scaleY, 0f);
            spineRect.sizeDelta = size;
            spineRect.localScale = new Vector3(size.x / RigWidth, scaleY, 1f);
        }

        public static SkeletonDataAsset GetOrCreateSkeletonData()
        {
            if (cachedSkeletonData != null) return cachedSkeletonData;

            var jsonText = Resources.Load<TextAsset>("Spine/skeleton-data");
            var atlasText = Resources.Load<TextAsset>("Spine/skeleton.atlas");
            var mat1 = Resources.Load<Material>("Spine/skeleton_skeleton");
            var mat2 = Resources.Load<Material>("Spine/skeleton_skeleton_2");

            var tex1 = Resources.Load<Texture2D>("Spine/skeleton");
            var tex2 = Resources.Load<Texture2D>("Spine/skeleton_2");

            if (mat1 == null)
            {
                var s = Shader.Find("Spine/SkeletonGraphic") ?? Shader.Find("Spine/Skeleton");
                if (s != null) mat1 = new Material(s);
            }
            if (mat1 != null)
            {
                if (tex1 != null && mat1.mainTexture == null) mat1.mainTexture = tex1;
                if (mat1.mainTexture != null) mat1.mainTexture.name = "skeleton";
                mat1.name = "skeleton";
            }

            if (mat2 == null && tex2 != null)
            {
                var s = Shader.Find("Spine/SkeletonGraphic") ?? Shader.Find("Spine/Skeleton");
                if (s != null) mat2 = new Material(s);
            }
            if (mat2 != null)
            {
                if (tex2 != null && mat2.mainTexture == null) mat2.mainTexture = tex2;
                if (mat2.mainTexture != null) mat2.mainTexture.name = "skeleton_2";
                mat2.name = "skeleton_2";
            }

            if (jsonText != null && atlasText != null && mat1 != null)
            {
                var materialList = new System.Collections.Generic.List<Material> { mat1 };
                if (mat2 != null) materialList.Add(mat2);
                // Page 3: art added in V2 (skin_frost_unicorn). Built from page 1's material so it shares the shader.
                var tex3 = Resources.Load<Texture2D>("Spine/skeleton_3");
                if (tex3 != null)
                {
                    var mat3 = Resources.Load<Material>("Spine/skeleton_skeleton_3");
                    mat3 = mat3 != null ? mat3 : new Material(mat1);
                    mat3.mainTexture = tex3;
                    mat3.mainTexture.name = "skeleton_3";
                    mat3.name = "skeleton_3";
                    materialList.Add(mat3);
                }

                var materials = materialList.ToArray();
                var atlasAsset = SpineAtlasAsset.CreateRuntimeInstance(atlasText, materials, true);
                cachedSkeletonData = SkeletonDataAsset.CreateRuntimeInstance(jsonText, atlasAsset, true, 0.01f);
                Debug.Log($"[SnakeSpineHead] Created runtime SkeletonDataAsset successfully (atlas pages: {materials.Length}).");
            }
            else
            {
                Debug.LogWarning($"[SnakeSpineHead] Spine resource missing: json={jsonText != null}, atlas={atlasText != null}, mat1={mat1 != null}");
            }
            return cachedSkeletonData;
        }

        public void Initialize(SkeletonDataAsset skeletonDataAsset = null, string skinName = null)
        {
            try
            {
                if (skeletonGraphic == null)
                {
                    skeletonGraphic = GetComponent<SkeletonGraphic>();
                }

                if (skeletonGraphic == null)
                {
                    skeletonGraphic = gameObject.AddComponent<SkeletonGraphic>();
                }

                if (!string.IsNullOrEmpty(skinName))
                {
                    currentSkinName = skinName;
                }

                SkeletonDataAsset validAsset = null;
                try
                {
                    if (skeletonDataAsset != null && skeletonDataAsset.GetSkeletonData(true) != null)
                    {
                        validAsset = skeletonDataAsset;
                    }
                }
                catch
                {
                    validAsset = null;
                }

                if (validAsset == null)
                {
                    validAsset = GetOrCreateSkeletonData();
                }

                skeletonGraphic.skeletonDataAsset = validAsset;

                if (skeletonGraphic.skeletonDataAsset != null)
                {
                    skeletonGraphic.allowMultipleCanvasRenderers = true;
                    if (skeletonGraphic.material == skeletonGraphic.defaultMaterial)
                    {
                        var defaultMat = Resources.Load<Material>("Spine/SkeletonGraphicDefault");
                        if (defaultMat != null)
                        {
                            skeletonGraphic.material = new Material(defaultMat);
                        }
                        else
                        {
                            var shader = Shader.Find("Spine/SkeletonGraphic");
                            if (shader != null)
                            {
                                skeletonGraphic.material = new Material(shader);
                            }
                        }
                    }

                    skeletonGraphic.initialSkinName = currentSkinName;
                    skeletonGraphic.startingAnimation = idleAnim;
                    skeletonGraphic.startingLoop = true;
                    skeletonGraphic.Initialize(true);

                    skeleton = skeletonGraphic.Skeleton;
                    animState = skeletonGraphic.AnimationState;

                    if (skeleton != null && !string.IsNullOrEmpty(currentSkinName))
                    {
                        SetSkin(currentSkinName);
                    }

                    isInitialized = (skeleton != null);
                    if (isInitialized)
                    {
                        PlayIdle();
                        Debug.Log($"[SnakeSpineHead] Initialized successfully with skin '{currentSkinName}'.");
                    }
                    else
                    {
                        Debug.LogWarning($"[SnakeSpineHead] skeletonGraphic.Skeleton is null after Initialize!");
                    }
                }
                else
                {
                    Debug.LogWarning("[SnakeSpineHead] skeletonGraphic.skeletonDataAsset is null!");
                    isInitialized = false;
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[SnakeSpineHead] Initialize failed with exception: {ex}");
                isInitialized = false;
            }
        }

        public void SetSkin(string skinName)
        {
            if (string.IsNullOrEmpty(skinName)) return;
            currentSkinName = skinName;

            if (skeleton == null && skeletonGraphic != null)
            {
                skeleton = skeletonGraphic.Skeleton;
            }

            if (skeleton != null)
            {
                skeleton.SetSkin(currentSkinName);
                skeleton.SetSlotsToSetupPose();
                if (skeletonGraphic != null)
                {
                    skeletonGraphic.LateUpdate();
                }
            }
        }

        // V1 kept the head still (idle_1) and blinked now and then. Blinks come at random 1.8 - 4.5 s gaps so
        // the face never looks mechanical.
        private float nextBlinkTime;
        private bool wantsOpenMouth;  // last apple proximity; applied once a start/eat/hit animation has settled

        public void PlayIdle(bool loop = true)
        {
            PlayAnimation(idleAnim, loop);
            ScheduleBlink();
        }

        // Level start / restart: the "start" pop-in, then a blink into the resting pose.
        public void PlayStart()
        {
            EnsureInitialized();
            if (animState == null || skeleton == null) return;
            skeleton.SetSlotsToSetupPose();
            PlayAnimation(startAnim, false);
            ReturnToRest();
        }

        private void ReturnToRest()
        {
            AddAnimation(blinkAnim, false, 0f);
            AddAnimation(idleAnim, true, 0f);
            ScheduleBlink();
        }

        private void ScheduleBlink()
        {
            nextBlinkTime = Time.time + Random.Range(1.8f, 4.5f);
        }

        // Frost Unicorn: the sparkle cluster by the horn (in the otherwise unused crown slot) twinkles.
        private const string TwinkleSkin = "skin_frost_unicorn";
        private const string TwinkleSlot = "skin_mkt/basic/king";
        private Slot twinkleSlot;
        private Skeleton twinkleSkeleton;
        private string twinkleSkinName;

        private void Twinkle()
        {
            if (skeleton == null) return;
            if (twinkleSkeleton != skeleton || twinkleSkinName != currentSkinName)
            {
                twinkleSkeleton = skeleton;
                twinkleSkinName = currentSkinName;
                twinkleSlot = currentSkinName == TwinkleSkin ? skeleton.FindSlot(TwinkleSlot) : null;
            }

            if (twinkleSlot == null) return;
            var t = Time.unscaledTime;
            twinkleSlot.A = 0.45f + 0.55f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 2.6f), 1.6f);
        }

        private void Update()
        {
            if (!isInitialized || animState == null) return;
            Twinkle();
            var current = animState.GetCurrent(0);
            if (current == null || current.Animation.Name != idleAnim || current.Next != null) return;
            if (wantsOpenMouth)
            {
                skeleton.SetSlotsToSetupPose();
                PlayAnimation(openMouthAnim, false);
                return;
            }

            if (Time.time < nextBlinkTime) return;
            PlayAnimation(blinkAnim, false);
            AddAnimation(idleAnim, true, 0f);
            ScheduleBlink();
        }

        public void PlayOpenMouth(bool loop = false)
        {
            PlayAnimation(openMouthAnim, loop);
        }

        public void UpdateAppleProximity(bool isAdjacent)
        {
            if (!isInitialized || animState == null) return;
            wantsOpenMouth = isAdjacent;

            var currentName = animState.GetCurrent(0)?.Animation.Name;
            // Proximity controls the resting expression. Let eating, hit, and terminal animations finish.
            if (currentName != idleAnim && currentName != blinkAnim && currentName != openMouthAnim) return;

            if (isAdjacent)
            {
                if (currentName == openMouthAnim) return;
                skeleton.SetSlotsToSetupPose();
                PlayAnimation(openMouthAnim, false);
            }
            else
            {
                if (currentName != openMouthAnim) return;
                skeleton.SetSlotsToSetupPose();
                PlayIdle();
            }
        }

        public void PlayEat()
        {
            PlayAnimation(eatAnim, false);
            ReturnToRest();
        }

        public void PlayHitWall()
        {
            PlayAnimation(hitWallAnim, false);
            ReturnToRest();
        }

        public void PlayDie()
        {
            PlayAnimation(dieAnim, false);
        }

        public void PlayWin()
        {
            PlayAnimation(winAnim, true);
        }

        public void PlayAnimation(string animName, bool loop)
        {
            EnsureInitialized();
            if (animState != null && !string.IsNullOrEmpty(animName))
            {
                animState.SetAnimation(0, animName, loop);
            }
        }

        public void AddAnimation(string animName, bool loop, float delay)
        {
            EnsureInitialized();
            if (animState != null && !string.IsNullOrEmpty(animName))
            {
                animState.AddAnimation(0, animName, loop, delay);
            }
        }

        private void EnsureInitialized()
        {
            if (!isInitialized && skeletonGraphic != null && skeletonGraphic.skeletonDataAsset != null)
            {
                Initialize();
            }
        }
    }
}
