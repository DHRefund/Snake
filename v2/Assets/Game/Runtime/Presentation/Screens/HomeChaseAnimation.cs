using Spine;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Screens
{
    /// <summary>
    /// Plays the V1 Home animation (snake chasing the apple) on the V2 Home screen.
    /// Assets are copied unchanged from V1 into Resources/Spine/Home:
    /// home-data.json (Spine 4.1.09), home.atlas.txt, home.png. Animation: "home".
    /// The apple lives in skin "default" and the snake in "skin_home", so both are combined.
    /// </summary>
    public sealed class HomeChaseAnimation : MonoBehaviour
    {
        private const string AnimationName = "home";
        private const float DataScale = 0.01f;
        private const string ResourceFolder = "Spine/Home/";

        // Placement on the Home canvas. SkeletonGraphic multiplies vertices by Canvas.referencePixelsPerUnit (100),
        // so the data scale must be 0.01 for 1 skeleton unit = 1 canvas unit (same as the snake head rig).
        public Vector2 anchoredPosition = new Vector2(0f, -620f);
        public float scale = 1f;

        private SkeletonGraphic graphic;

        private static SkeletonDataAsset cachedData;

        private static SkeletonDataAsset LoadData()
        {
            if (cachedData != null) return cachedData;

            var json = Resources.Load<TextAsset>(ResourceFolder + "home-data");
            var atlas = Resources.Load<TextAsset>(ResourceFolder + "home.atlas");
            var texture = Resources.Load<Texture2D>(ResourceFolder + "home");
            if (json == null || atlas == null || texture == null)
            {
                Debug.LogWarning($"[HomeChase] Missing resources: json={json != null}, atlas={atlas != null}, texture={texture != null}");
                return null;
            }

            // Atlas pages are matched to materials by texture name, so it must be "home".
            texture.name = "home";
            var shader = Shader.Find("Spine/SkeletonGraphic");
            if (shader == null)
            {
                Debug.LogWarning("[HomeChase] Shader 'Spine/SkeletonGraphic' not found.");
                return null;
            }

            var material = new Material(shader) { name = "home", mainTexture = texture };
            var atlasAsset = SpineAtlasAsset.CreateRuntimeInstance(atlas, new[] { material }, true);
            cachedData = SkeletonDataAsset.CreateRuntimeInstance(json, atlasAsset, true, DataScale);
            return cachedData;
        }

        private void Awake()
        {
            var data = LoadData();
            if (data == null) return;

            var go = new GameObject("HomeChase", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.localScale = new Vector3(scale, scale, 1f);

            graphic = go.AddComponent<SkeletonGraphic>();
            graphic.skeletonDataAsset = data;
            graphic.raycastTarget = false;
            graphic.allowMultipleCanvasRenderers = true;
            graphic.Initialize(true);
            if (graphic.Skeleton == null)
            {
                Debug.LogWarning("[HomeChase] Skeleton failed to initialize.");
                return;
            }

            var skeletonData = graphic.Skeleton.Data;
            var combined = new Skin("home_combined");
            var def = skeletonData.FindSkin("default");
            var snake = skeletonData.FindSkin("skin_home");
            if (def != null) combined.AddSkin(def);
            if (snake != null) combined.AddSkin(snake);
            graphic.Skeleton.SetSkin(combined);
            graphic.Skeleton.SetSlotsToSetupPose();

            graphic.AnimationState.SetAnimation(0, AnimationName, true);
            graphic.Update(0f);
            graphic.LateUpdate();
        }
    }
}
