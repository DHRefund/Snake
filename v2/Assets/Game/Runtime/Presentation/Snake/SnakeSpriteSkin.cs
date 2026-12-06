using System;
using UnityEngine;

namespace SnakeApple.Presentation.Snake
{
    [CreateAssetMenu(menuName = "Snake & Apple/Snake Sprite Skin", fileName = "SnakeSpriteSkin")]
    public sealed class SnakeSpriteSkin : ScriptableObject
    {
        [SerializeField] private Sprite head;
        [SerializeField, Min(1f)] private float headWidthInCells = 1f;
        [SerializeField, Min(0.1f)] private float headHeightInCells = 1f;
        [SerializeField] private Sprite[] bodyPhases = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] cornerPhases = Array.Empty<Sprite>();
        [Tooltip("Optional corner art with the belly on the OUTSIDE of the bend (V1 corner family 3). Falls back to cornerPhases.")]
        [SerializeField] private Sprite[] cornerOutsidePhases = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] tailPhases = Array.Empty<Sprite>();

        [Header("Alternate segment family (V1 list 2)")]
        [Tooltip("Optional second colour family. Every other body segment uses it so the snake shows alternating bands (V1 listBodySprite2 etc.). Empty = single family.")]
        [SerializeField] private Sprite[] bodyAltPhases = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] cornerAltPhases = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] cornerOutsideAltPhases = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] tailAltPhases = Array.Empty<Sprite>();

        [Header("Spine Head Presentation (ADR-007)")]
        [SerializeField] private bool useSpineHead;
        [SerializeField] private string spineSkinName = "skin_cat";
        [SerializeField] private Spine.Unity.SkeletonDataAsset skeletonDataAsset;
        [Tooltip("Optional neck transition sprite underlay connecting the round Spine head to the body")]
        [SerializeField] private Sprite neck;

        [Header("Premium extras")]
        [Tooltip("Trail effect while moving: empty = none, \"snow\" = snowflakes (SnakeTrailFx).")]
        [SerializeField] private string trailEffect = string.Empty;

        public Sprite Head => head;
        public float HeadWidthInCells => headWidthInCells;
        public float HeadHeightInCells => headHeightInCells;
        public int PhaseCount => bodyPhases?.Length ?? 0;

        public bool UseSpineHead => useSpineHead;
        public string SpineSkinName => spineSkinName;
        public Spine.Unity.SkeletonDataAsset SkeletonDataAsset => skeletonDataAsset;
        public Sprite Neck => neck;
        public string TrailEffect => trailEffect;

        public bool IsConfigured => (head != null || UseSpineHead) &&
                                    HasSprites(bodyPhases) &&
                                    HasSprites(cornerPhases) &&
                                    HasSprites(tailPhases) &&
                                    bodyPhases.Length == cornerPhases.Length &&
                                    bodyPhases.Length == tailPhases.Length;

        public Sprite BodyAt(int phase) => AtPhase(bodyPhases, phase);
        public Sprite CornerAt(int phase) => AtPhase(cornerPhases, phase);
        public bool HasOutsideCorners => HasSprites(cornerOutsidePhases) && cornerOutsidePhases.Length == cornerPhases.Length;
        public Sprite CornerOutsideAt(int phase) => HasOutsideCorners ? AtPhase(cornerOutsidePhases, phase) : CornerAt(phase);
        public Sprite TailAt(int phase) => AtPhase(tailPhases, phase);

        // Alternating bands. "band" is any integer that differs by one between neighbouring segments. Gameplay passes
        // the distance from the tail so a segment keeps its colour while it crawls.
        // Odd band = alternate family, even = base family.
        public bool HasAlternateFamily => HasSprites(bodyAltPhases) && HasSprites(cornerAltPhases) && HasSprites(tailAltPhases);
        public bool UsesAlternate(int band) => HasAlternateFamily && (band & 1) == 1;
        public Sprite BodyAt(int phase, int band) =>
            UsesAlternate(band) ? AtPhase(bodyAltPhases, phase) : BodyAt(phase);
        public Sprite TailAt(int phase, int band) =>
            UsesAlternate(band) ? AtPhase(tailAltPhases, phase) : TailAt(phase);
        public Sprite CornerAt(int phase, int band) =>
            UsesAlternate(band) ? AtPhase(cornerAltPhases, phase) : CornerAt(phase);
        public Sprite CornerOutsideAt(int phase, int band)
        {
            if (!UsesAlternate(band)) return CornerOutsideAt(phase);
            return HasSprites(cornerOutsideAltPhases) ? AtPhase(cornerOutsideAltPhases, phase) : AtPhase(cornerAltPhases, phase);
        }

        private static Sprite AtPhase(Sprite[] sprites, int phase)
        {
            if (sprites == null || sprites.Length == 0) return null;
            var index = ((phase % sprites.Length) + sprites.Length) % sprites.Length;
            return sprites[index];
        }

        private static bool HasSprites(Sprite[] sprites)
        {
            if (sprites == null || sprites.Length == 0) return false;
            for (var index = 0; index < sprites.Length; index++)
            {
                if (sprites[index] == null) return false;
            }

            return true;
        }
    }
}
