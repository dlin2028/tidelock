using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Tide
{
    public sealed partial class Fleet
    {
        const int StudioLayer = 28;
        readonly Dictionary<Design, RenderTexture> portraits = new Dictionary<Design, RenderTexture>();
        readonly Queue<Design> portraitOrder = new Queue<Design>();
        readonly Dictionary<Design, Spec> requested = new Dictionary<Design, Spec>();
        readonly List<(MeshFilter Mesh, MeshRenderer Renderer)> samples = new List<(MeshFilter, MeshRenderer)>();
        readonly MaterialPropertyBlock studioProperties = new MaterialPropertyBlock();
        readonly UniversalRenderPipeline.SingleCameraRequest portraitRequest = new UniversalRenderPipeline.SingleCameraRequest();
        Camera studio;
        Material studioMetal;
        RenderTexture stage;

        internal RenderTexture Portrait(Spec spec)
        {
            var model = GetDesign(spec, 0);
            if (portraits.TryGetValue(model, out var cached) && cached.IsCreated()) return cached;
            if (!cached)
            {
                if (portraits.Count >= 60)
                {
                    var oldest = portraitOrder.Dequeue();
                    requested.Remove(oldest);
                    Object.Destroy(portraits[oldest]);
                    portraits.Remove(oldest);
                }
                portraitOrder.Enqueue(model);
                cached = new RenderTexture(208, 208, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                portraits.Add(model, cached);
            }
            requested[model] = spec;
            return cached;
        }

        // A full roster exceeds the HUD portrait cache. Resolve small previews once
        // and share a single depth/MSAA target across the visible tiles.
        readonly Dictionary<Spec, RenderTexture> thumbnails = new();
        readonly List<(Spec unit, Color color)> pendingTiles = new();
        RenderTexture tileBuffer;

        internal Texture Thumbnail(Spec unit, Color color)
        {
            if (thumbnails.TryGetValue(unit, out var tile) && tile.IsCreated()) return tile;
            if (pendingTiles.Count < 12) pendingTiles.Add((unit, color));
            return null;
        }

        internal void RenderPortraits(Color color)
        {
            foreach (var item in requested)
                RenderModel(item.Value, item.Key, portraits[item.Key], color, Quaternion.Euler(30, 145, 0), 1,
                    item.Value.HasLongGun ? 0 : -1);
            requested.Clear();
            foreach (var (unit, tint) in pendingTiles)
            {
                if (!tileBuffer) tileBuffer = new RenderTexture(112, 112, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                if (!thumbnails.TryGetValue(unit, out var tile))
                    thumbnails[unit] = tile = new RenderTexture(112, 112, 0, RenderTextureFormat.ARGB32);
                RenderModel(unit, GetDesign(unit, 0), tileBuffer, tint, Quaternion.Euler(32, 145, 0), 1,
                    unit.HasLongGun ? 0 : -1);
                var previous = RenderTexture.active;
                Graphics.Blit(tileBuffer, tile);
                RenderTexture.active = previous;
            }
            pendingTiles.Clear();
        }

        internal Texture Inspect(Spec spec, Color color, float yaw, float pitch, float zoom, float time)
        {
            if (!stage) stage = new RenderTexture(960, 768, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            RenderModel(spec, GetDesign(spec, 0), stage, color, Quaternion.Euler(pitch, yaw, 0), zoom, time);
            return stage;
        }

        void RenderModel(Spec spec, Design model, RenderTexture target, Color color, Quaternion rotation,
            float zoom, float time, bool fixedLight = false, bool fitPose = false, RangeDemo demo = null)
        {
            // The raised muzzle can extend well outside the unposed model bounds.
            if (spec.HasLongGun && time >= 0 || spec.Role == Role.Commander && time < 0) fitPose = true;
            if (!studio)
            {
                studio = new GameObject("Unit portraits").AddComponent<Camera>();
                studio.enabled = false;
                studio.clearFlags = CameraClearFlags.SolidColor;
                studio.backgroundColor = Color.clear;
                studio.cullingMask = 1 << StudioLayer;
                studio.nearClipPlane = .1f;
                studio.farClipPlane = 30;
                studio.allowHDR = false;
                studioMetal = new Material(armorMaterial) { enableInstancing = false };
                studioMetal.SetFloat("_Studio", 1);
            }
            studio.backgroundColor = demo == null ? Color.clear : Ink.Navy;
            studioMetal.SetFloat("_StudioTime", fixedLight ? 0 : Mathf.Max(0, time));
            studio.aspect = (float)target.width / target.height;
            var inverse = Quaternion.Inverse(rotation);
            var bounds = new Bounds(inverse * model.Body.Bounds.center, Vector3.zero);
            Vector3 origin = demo == null ? new Vector3(0, -5000, 0) : Vector3.zero;
            int slot = 0;
            float scale = 1;
            Vector3 root = origin;
            void Attach(Batch batch, Vector3 offset, Quaternion orientation, Vector3 rest, Vector3? dimensions = null)
            {
                if (slot == samples.Count)
                {
                    var part = new GameObject("Studio part") { layer = StudioLayer };
                    var renderer = part.AddComponent<MeshRenderer>();
                    renderer.shadowCastingMode = ShadowCastingMode.On;
                    renderer.receiveShadows = true;
                    renderer.sharedMaterial = studioMetal;
                    samples.Add((part.AddComponent<MeshFilter>(), renderer));
                }
                var (mesh, surface) = samples[slot++];
                studioProperties.SetVector(Batch.FinishId, batch.SurfaceFor(0));
                surface.SetPropertyBlock(studioProperties);
                mesh.transform.localScale = dimensions ?? Vector3.one * scale;
                mesh.transform.SetPositionAndRotation(root + offset * scale, orientation);
                mesh.sharedMesh = batch.Mesh;
                mesh.gameObject.SetActive(true);
                if (demo != null) return;
                var b = batch.Bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 sign = new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1);
                    Vector3 corner = b.center + Vector3.Scale(b.extents, sign);
                    bounds.Encapsulate(inverse * (rest + corner));
                    if (fitPose) bounds.Encapsulate(inverse * (offset + orientation * corner));
                }
            }
            void Assemble(Spec unit, Design design, Vector3 position, Quaternion facing, float modelScale, Color tint,
                float movement, float travel, bool primary)
            {
                scale = modelScale;
                root = position;
                studioProperties.SetColor("_FleetLivery", tint);
                studioProperties.SetFloat("_StudioScale", demo != null ? scale : ScaleOf(unit));
                Attach(design.Body, Vector3.zero, facing, Vector3.zero);
                // Static commander thumbnails use the same planted guard as a stationary unit.
                bool guard = unit.Role == Role.Commander && time < 0;
                if (guard) movement = travel = 0;
                float phase = GaitPhase(unit, time, travel);
                foreach (var part in design.Parts)
                {
                    Vector3 pivot = part.Pivot;
                    Quaternion local = Quaternion.identity;
                    if (time >= 0 || guard)
                        Pose(part, unit, null, Quaternion.identity, guard ? 0 : time, phase, movement, travel, out pivot, out local);
                    if (primary) demo?.Aim(part, ref pivot, ref local);
                    Attach(part.Batch, facing * pivot, facing * local, part.Pivot);
                }
            }
            Assemble(spec, model, demo?.Root ?? origin, demo?.Attitude ?? Quaternion.identity, demo?.Scale ?? 1,
                color, demo?.Movement ?? .72f, demo?.Travel ?? time * Mathf.Clamp(.65f * spec.Speed / spec.Radius, .8f, 3), true);
            if (demo?.Opponent != null)
                Assemble(demo.Opponent, demo.OpponentDesign, demo.OpponentRoot, demo.OpponentRotation, demo.OpponentScale,
                    demo.OpponentColor, 0, 0, false);
            if (demo?.Passenger != null)
            {
                var rig = demo.Rig;
                Assemble(demo.Passenger, demo.Cargo, rig.Position, rig.Rotation, demo.CargoScale, color, demo.Rolling, demo.Drive, false);
                Rigging();
                float gauge = Mathf.Clamp(scale, .88f, 2);
                for (int corner = 0; corner < 4 && rig.Extension > .01f; corner++)
                {
                    rig.Cable(corner, rig.Position, out root, out var facing, out float length);
                    Attach(sling, Vector3.zero, facing, default, V(gauge, length, gauge));
                    Attach(shackle, Vector3.zero, facing, default, Vector3.one * gauge);
                }
            }
            studio.orthographic = target != stage;
            if (demo == null)
            {
                float span = Mathf.Max(bounds.extents.x / studio.aspect, bounds.extents.y);
                float distance = 10;
                studio.farClipPlane = 30;
                if (!studio.orthographic)
                {
                    distance = bounds.extents.z + span * 3;
                    if (CentralRack(spec))
                        span = Mathf.Max(span, EstuaryViewSpan(inverse, bounds.center, distance, studio.aspect));
                }
                studio.orthographicSize = span * (time >= 0 ? 1.06f : 1.01f) / zoom;
                if (!studio.orthographic)
                    studio.fieldOfView = 2 * Mathf.Atan(studio.orthographicSize / distance) * Mathf.Rad2Deg;
                Vector3 center = bounds.center;
                studio.transform.SetPositionAndRotation(origin + rotation * (center - Vector3.forward * distance), rotation);
            }
            var previous = RenderTexture.active;
            portraitRequest.destination = target;
            try
            {
                if (demo != null)
                {
                    demo.Frame(studio, rotation, zoom);
                    demo.Draw(studio, guideEffects);
                    foreach (var round in demo.Effects.GuideRounds)
                    {
                        root = round.Point;
                        scale = round.Length;
                        studioProperties.SetColor("_FleetLivery", round.Tint);
                        studioProperties.SetFloat("_StudioScale", scale);
                        Attach(FlightBody(round.Form), Vector3.zero, round.Rotation, Vector3.zero);
                    }
                }
                RenderPipeline.SubmitRenderRequest(studio, portraitRequest);
            }
            finally
            {
                RenderTexture.active = previous;
                portraitRequest.destination = null;
                if (demo != null)
                {
                    demo.Effects.CloseGuideFrame();
                    foreach (var filter in guideEffects) filter.gameObject.SetActive(false);
                }
                for (int i = 0; i < slot; i++) samples[i].Mesh.gameObject.SetActive(false);
            }
        }

        void DisposePortraits()
        {
            if (tileBuffer) Object.Destroy(tileBuffer);
            foreach (var tile in thumbnails.Values) Object.Destroy(tile);
            foreach (var pair in portraits) Object.Destroy(pair.Value);
            foreach (var part in samples) if (part.Mesh) Object.Destroy(part.Mesh.gameObject);
            foreach (var filter in guideEffects) if (filter) Object.Destroy(filter.gameObject);
            if (rangeView) Object.Destroy(rangeView);
            if (stage) Object.Destroy(stage);
            if (studioMetal) Object.Destroy(studioMetal);
            if (studio) Object.Destroy(studio.gameObject);
        }
    }
}
