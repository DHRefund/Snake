using System.Collections.Generic;
using SnakeApple.Domain.Board;
using SnakeApple.Domain.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Items
{
    // One rock / bomb travelling during a single turn. The domain only reports the board before and after the turn, so the
    // view reconstructs where each movable came from: it is optionally pushed one cell by the head (From -> Mid) and then
    // falls under gravity (Mid -> To). When the path cannot be reconstructed (e.g. pushed through a portal) Snap is set
    // and the movable simply appears at its final cell.
    public readonly struct MovableMove
    {
        public MovableMove(GridPos from, GridPos mid, GridPos to, MovableKind kind, bool pushed, bool snap)
        {
            From = from;
            Mid = mid;
            To = to;
            Kind = kind;
            Pushed = pushed;
            Snap = snap;
        }

        public GridPos From { get; }
        public GridPos Mid { get; }
        public GridPos To { get; }
        public MovableKind Kind { get; }
        public bool Pushed { get; }
        public bool Snap { get; }
        public bool Falls => !Snap && Mid != To;
    }

    public static class MovableMotion
    {
        // pushedFrom: the cell the head moved into this turn (the movable there was pushed by pushOffset), if any.
        public static List<MovableMove> Plan(
            IReadOnlyDictionary<GridPos, MovableKind> before,
            IReadOnlyDictionary<GridPos, MovableKind> after,
            GridPos? pushedFrom,
            GridPos pushOffset,
            bool gravityReversed)
        {
            var moves = new List<MovableMove>();
            var gone = new List<KeyValuePair<GridPos, MovableKind>>();
            var arrived = new List<KeyValuePair<GridPos, MovableKind>>();
            foreach (var pair in before)
            {
                if (!after.TryGetValue(pair.Key, out var kind) || kind != pair.Value) gone.Add(pair);
            }

            foreach (var pair in after)
            {
                if (!before.TryGetValue(pair.Key, out var kind) || kind != pair.Value) arrived.Add(pair);
            }

            var fallStep = gravityReversed ? 1 : -1; // Y delta of one gravity step (grid Y points up)

            // The pushed movable first, so it claims its own column before the others.
            gone.Sort((a, b) => (pushedFrom.HasValue && a.Key == pushedFrom.Value ? 0 : 1)
                .CompareTo(pushedFrom.HasValue && b.Key == pushedFrom.Value ? 0 : 1));

            foreach (var source in gone)
            {
                var pushed = pushedFrom.HasValue && source.Key == pushedFrom.Value;
                var mid = pushed ? source.Key + pushOffset : source.Key;

                var bestIndex = -1;
                var bestDrop = int.MaxValue;
                for (var i = 0; i < arrived.Count; i++)
                {
                    if (arrived[i].Value != source.Value || arrived[i].Key.X != mid.X) continue;
                    var drop = (arrived[i].Key.Y - mid.Y) * fallStep; // >= 0 when it lands in the gravity direction
                    if (drop < 0 || drop >= bestDrop) continue;
                    bestDrop = drop;
                    bestIndex = i;
                }

                if (bestIndex >= 0)
                {
                    moves.Add(new MovableMove(source.Key, mid, arrived[bestIndex].Key, source.Value, pushed, false));
                    arrived.RemoveAt(bestIndex);
                    continue;
                }

                if (pushed)
                {
                    // Pushed somewhere we cannot trace (portal): take any leftover of the same kind and just snap it.
                    for (var i = 0; i < arrived.Count; i++)
                    {
                        if (arrived[i].Value != source.Value) continue;
                        moves.Add(new MovableMove(source.Key, arrived[i].Key, arrived[i].Key, source.Value, true, true));
                        arrived.RemoveAt(i);
                        break;
                    }
                }
                // Anything else (blown up, fell out of the board) has no counterpart and is left to the repaint.
            }

            return moves;
        }
    }

    // A short-lived dust cloud: a few soft puffs that drift outwards and up while growing and fading.
    public sealed class DustPuff : MonoBehaviour
    {
        private const float Life = 0.38f;
        private static readonly Color DefaultTint = new Color(0.95f, 0.88f, 0.74f, 1f);
        private Color tint = DefaultTint;

        private RectTransform[] puffs;
        private Image[] images;
        private Vector2[] velocity;
        private Vector2 origin;
        private float cell;
        private float age;

        // origin is in the parent's local space; spread is the cloud's horizontal bias (-1 left, 0 both, 1 right).
        public static void Spawn(RectTransform parent, Vector2 origin, float cellSize, int count, float spread)
        {
            Spawn(parent, origin, cellSize, count, spread, DefaultTint);
        }

        public static void Spawn(RectTransform parent, Vector2 origin, float cellSize, int count, float spread, Color tint)
        {
            if (parent == null || LocalProfileStoreReducedMotion()) return;
            var node = new GameObject("DustPuff", typeof(RectTransform));
            node.transform.SetParent(parent, false);
            var dust = node.AddComponent<DustPuff>();
            dust.tint = tint;
            dust.Build(origin, cellSize, count, spread);
        }

        private static bool LocalProfileStoreReducedMotion()
        {
            return SnakeApple.Infrastructure.Save.LocalProfileStore.ReducedMotion;
        }

        private void Build(Vector2 spawnOrigin, float cellSize, int count, float spread)
        {
            origin = spawnOrigin;
            cell = cellSize;
            puffs = new RectTransform[count];
            images = new Image[count];
            velocity = new Vector2[count];
            ((RectTransform)transform).anchorMin = ((RectTransform)transform).anchorMax = new Vector2(0.5f, 0.5f);
            for (var i = 0; i < count; i++)
            {
                var puff = new GameObject("Puff" + i, typeof(RectTransform), typeof(Image));
                puff.transform.SetParent(transform, false);
                var image = puff.GetComponent<Image>();
                image.sprite = VipFxSprites.SoftDot;
                image.raycastTarget = false;
                image.color = new Color(tint.r, tint.g, tint.b, 0f);
                var rect = (RectTransform)puff.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                puffs[i] = rect;
                images[i] = image;

                var side = count == 1 ? 0f : (i / (count - 1f)) * 2f - 1f; // -1 .. 1
                var x = Mathf.Lerp(side, Mathf.Abs(side) * Mathf.Sign(spread == 0f ? side : spread), Mathf.Abs(spread));
                velocity[i] = new Vector2(x * 0.55f, 0.10f + 0.12f * (1f - Mathf.Abs(side))) * cell;
            }
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            var k = Mathf.Clamp01(age / Life);
            for (var i = 0; i < puffs.Length; i++)
            {
                var ease = 1f - (1f - k) * (1f - k);
                puffs[i].anchoredPosition = origin + velocity[i] * ease;
                var size = cell * Mathf.Lerp(0.14f, 0.34f, ease);
                puffs[i].sizeDelta = new Vector2(size, size);
                images[i].color = new Color(tint.r, tint.g, tint.b, (1f - k) * 0.7f);
            }

            if (k >= 1f) Destroy(gameObject);
        }
    }
}
