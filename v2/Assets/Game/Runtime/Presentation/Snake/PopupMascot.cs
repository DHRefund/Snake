using UnityEngine;

namespace SnakeApple.Presentation.Snake
{
    // Animated Spine snake head on a result popup, as in V1: the win card shows the classic worm with a belly full
    // of apples (end_win), the lose card shows it crying (end_lose_new). It is built when the popup opens (play mode
    // only) and replaces the static badge, so the edit-mode layout and screenshots keep the badge art.
    // The end_win / end_lose attachments only exist in skin_default, so the mascot always wears that skin.
    public sealed class PopupMascot : MonoBehaviour
    {
        [SerializeField] private string animationName = "end_win";
        [SerializeField] private string skinName = "skin_default";
        [Tooltip("Height of the head in UI units.")]
        [SerializeField] private float headHeight = 250f;
        [Tooltip("Where the bottom centre of the head sits, in the parent's (card's) local space.")]
        [SerializeField] private Vector2 bottomCentre = new Vector2(0f, 380f);
        [Tooltip("Object hidden while the mascot shows (the static badge).")]
        [SerializeField] private string replacesObject = "PopupBadge";

        // Rig numbers shared with SnakeSpineHead.PlaceInSegment: head mesh spans y 2.17 .. 489.17 rig units and is
        // centred about 31 units right of the rig origin.
        private const float RigBottom = 2.17f;
        private const float RigHeight = 487f;
        private const float RigCentreX = 31.3f;

        private SnakeSpineHead head;
        private GameObject replaced;

        // The built head (null until the popup first opens in play mode). Other popup FX (LosePopupFx) drive it.
        public SnakeSpineHead Head => head;

        public void Configure(string animation, Vector2 bottom, float height)
        {
            animationName = animation;
            bottomCentre = bottom;
            headHeight = height;
        }

        private void OnEnable()
        {
            if (!UnityEngine.Application.isPlaying) return;
            if (head == null) Build();
            if (head == null || !head.IsInitialized)
            {
                SetBadgeVisible(true);
                return;
            }

            head.gameObject.SetActive(true);
            SetBadgeVisible(false);
            if (head.SkeletonGraphic != null) head.SkeletonGraphic.Skeleton?.SetToSetupPose();
            head.PlayAnimation(animationName, true);
        }

        private void OnDisable()
        {
            SetBadgeVisible(true);
        }

        private void Build()
        {
            var go = new GameObject("PopupMascot", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(headHeight, headHeight);
            var scale = headHeight / RigHeight;
            rect.localScale = new Vector3(scale, scale, 1f);
            rect.anchoredPosition = new Vector2(bottomCentre.x - RigCentreX * scale, bottomCentre.y - RigBottom * scale);

            // Draw above the badge / rays but below the title and buttons that follow them.
            var badge = transform.Find(replacesObject);
            if (badge != null) go.transform.SetSiblingIndex(badge.GetSiblingIndex() + 1);

            head = go.AddComponent<SnakeSpineHead>();
            head.Initialize(null, skinName);
            if (head.SkeletonGraphic != null)
            {
                head.SkeletonGraphic.raycastTarget = false;
                head.SkeletonGraphic.UnscaledTime = true; // keeps moving if gameplay ever pauses time
            }

            head.enabled = false; // no idle blinking: the popup plays one looping clip
        }

        private void SetBadgeVisible(bool visible)
        {
            if (replaced == null)
            {
                var badge = transform.Find(replacesObject);
                if (badge == null) return;
                replaced = badge.gameObject;
            }

            replaced.SetActive(visible);
        }
    }
}
