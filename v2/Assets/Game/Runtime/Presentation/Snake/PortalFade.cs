using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Snake
{
    /// <summary>
    /// Shared description of the "suck-in" fade next to a teleporter. Each zone is the gate plane plus the axis pointing
    /// into the hidden pocket. A point is fully opaque <see cref="Length"/> before the plane, fades linearly to fully
    /// transparent at the plane, and stays invisible beyond it (inside the pocket).
    /// </summary>
    public sealed class PortalFadeZones
    {
        private readonly List<Vector4> zones = new List<Vector4>(); // plane.xy, pocket axis.zw
        public Transform Space;
        public float Length = 1f;
        public int Count => zones.Count;
        public bool Active => zones.Count > 0;

        public void Clear() => zones.Clear();
        public void Add(Vector2 plane, Vector2 pocketAxis) => zones.Add(new Vector4(plane.x, plane.y, pocketAxis.x, pocketAxis.y));

        public bool SameAs(PortalFadeZones other)
        {
            if (other == null || Space != other.Space || !Mathf.Approximately(Length, other.Length) ||
                zones.Count != other.zones.Count) return false;
            for (var i = 0; i < zones.Count; i++)
            {
                if (zones[i] != other.zones[i]) return false;
            }

            return true;
        }

        public void CopyFrom(PortalFadeZones other)
        {
            zones.Clear();
            zones.AddRange(other.zones);
            Space = other.Space;
            Length = other.Length;
        }

        public float Factor(Vector3 worldPosition)
        {
            if (zones.Count == 0 || Space == null) return 1f;
            var local = Space.InverseTransformPoint(worldPosition);
            var factor = 1f;
            for (var i = 0; i < zones.Count; i++)
            {
                var z = zones[i];
                float a;
                if (z.z == 0f && z.w == 0f)
                {
                    // Radial zone (no axis): fully visible at 'Length' from the centre, fully gone at the centre.
                    var distance = Mathf.Sqrt((local.x - z.x) * (local.x - z.x) + (local.y - z.y) * (local.y - z.y));
                    a = Mathf.Clamp01(distance / Mathf.Max(0.0001f, Length));
                }
                else
                {
                    var depth = (local.x - z.x) * z.z + (local.y - z.y) * z.w; // > 0 past the gate plane, inside the pocket
                    a = Mathf.Clamp01(-depth / Mathf.Max(0.0001f, Length));
                }

                if (a < factor) factor = a;
            }

            return factor;
        }
    }

    /// <summary>Fades a UI Image's vertices (alpha gradient) according to <see cref="PortalFadeZones"/>.</summary>
    [DisallowMultipleComponent]
    public sealed class PortalFadeImage : BaseMeshEffect
    {
        private const int GridSteps = 8;
        private readonly PortalFadeZones applied = new PortalFadeZones();
        private Matrix4x4 appliedMatrix;
        private static readonly List<UIVertex> Stream = new List<UIVertex>();
        private static readonly List<UIVertex> Output = new List<UIVertex>();

        public void SetZones(PortalFadeZones zones)
        {
            var matrix = transform.localToWorldMatrix;
            if (applied.SameAs(zones) && matrix == appliedMatrix) return;
            applied.CopyFrom(zones);
            appliedMatrix = matrix;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || !applied.Active) return;
            vh.GetUIVertexStream(Stream);
            if (Stream.Count == 0) return;

            Output.Clear();
            var matrix = transform.localToWorldMatrix;
            if (Stream.Count == 6)
            {
                // A plain quad: subdivide so the gradient is smooth across it instead of only at its corners.
                var a = Stream[0];
                var b = Stream[1];
                var c = Stream[2];
                var d = Stream[4];
                for (var iy = 0; iy < GridSteps; iy++)
                {
                    for (var ix = 0; ix < GridSteps; ix++)
                    {
                        var v00 = Lerp(a, b, c, d, ix / (float)GridSteps, iy / (float)GridSteps);
                        var v10 = Lerp(a, b, c, d, (ix + 1) / (float)GridSteps, iy / (float)GridSteps);
                        var v11 = Lerp(a, b, c, d, (ix + 1) / (float)GridSteps, (iy + 1) / (float)GridSteps);
                        var v01 = Lerp(a, b, c, d, ix / (float)GridSteps, (iy + 1) / (float)GridSteps);
                        Output.Add(v00);
                        Output.Add(v01);
                        Output.Add(v11);
                        Output.Add(v11);
                        Output.Add(v10);
                        Output.Add(v00);
                    }
                }
            }
            else
            {
                Output.AddRange(Stream);
            }

            for (var i = 0; i < Output.Count; i++)
            {
                var v = Output[i];
                var factor = applied.Factor(matrix.MultiplyPoint3x4(v.position));
                var color = v.color;
                color.a = (byte)Mathf.RoundToInt(color.a * factor);
                v.color = color;
                Output[i] = v;
            }

            vh.Clear();
            vh.AddUIVertexTriangleStream(Output);
        }

        // Quad corners from Image's stream: a = bottom-left, b = top-left, c = top-right, d = bottom-right.
        private static UIVertex Lerp(UIVertex a, UIVertex b, UIVertex c, UIVertex d, float u, float v)
        {
            var result = a;
            result.position = BiLerp(a.position, d.position, b.position, c.position, u, v);
            result.uv0 = BiLerp(a.uv0, d.uv0, b.uv0, c.uv0, u, v);
            return result;
        }

        private static Vector3 BiLerp(Vector3 bl, Vector3 br, Vector3 tl, Vector3 tr, float u, float v)
            => Vector3.Lerp(Vector3.Lerp(bl, br, u), Vector3.Lerp(tl, tr, u), v);

        private static Vector4 BiLerp(Vector4 bl, Vector4 br, Vector4 tl, Vector4 tr, float u, float v)
            => Vector4.Lerp(Vector4.Lerp(bl, br, u), Vector4.Lerp(tl, tr, u), v);
    }

    /// <summary>Same fade for the Spine head, applied to the generated skeleton mesh vertices.</summary>
    [DisallowMultipleComponent]
    public sealed class PortalFadeSpine : MonoBehaviour
    {
        private readonly PortalFadeZones applied = new PortalFadeZones();
        private SkeletonGraphic skeletonGraphic;

        public void SetZones(PortalFadeZones zones)
        {
            applied.CopyFrom(zones);
        }

        private void OnEnable()
        {
            skeletonGraphic = GetComponent<SkeletonGraphic>();
            if (skeletonGraphic != null) skeletonGraphic.OnPostProcessVertices += Process;
        }

        private void OnDisable()
        {
            if (skeletonGraphic != null) skeletonGraphic.OnPostProcessVertices -= Process;
        }

        private void Process(MeshGeneratorBuffers buffers)
        {
            if (!applied.Active || buffers.vertexBuffer == null || buffers.colorBuffer == null) return;
            var matrix = transform.localToWorldMatrix;
            var pma = buffers.meshGenerator != null && buffers.meshGenerator.settings.pmaVertexColors;
            for (var i = 0; i < buffers.vertexCount; i++)
            {
                var world = matrix.MultiplyPoint3x4(buffers.vertexBuffer[i]);
                var factor = applied.Factor(world);
                if (factor >= 1f) continue;
                var c = buffers.colorBuffer[i];
                c.a = (byte)Mathf.RoundToInt(c.a * factor);
                if (pma)
                {
                    c.r = (byte)Mathf.RoundToInt(c.r * factor);
                    c.g = (byte)Mathf.RoundToInt(c.g * factor);
                    c.b = (byte)Mathf.RoundToInt(c.b * factor);
                }

                buffers.colorBuffer[i] = c;
            }
        }
    }
}
