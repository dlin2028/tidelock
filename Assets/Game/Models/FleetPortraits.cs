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
        readonly List<MeshFilter> samples = new List<MeshFilter>();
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

        internal void RenderPortraits(Color color)
        {
            foreach (var item in requested)
                RenderModel(item.Value, item.Key, portraits[item.Key], color, Quaternion.Euler(30, 145, 0), 1, -1);
            requested.Clear();
        }

        internal Texture Inspect(Spec spec, Color color, float yaw, float pitch, float zoom, float time)
        {
            if (!stage) stage = new RenderTexture(960, 768, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            RenderModel(spec, GetDesign(spec, 0), stage, color, Quaternion.Euler(pitch, yaw, 0), zoom, time);
            return stage;
        }

        void RenderModel(Spec spec, Design model, RenderTexture target, Color color, Quaternion rotation,
            float zoom, float time, bool fixedLight = false)
        {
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
            studioMetal.SetColor("_FleetLivery", color);
            studioMetal.SetFloat("_StudioTime", fixedLight ? 0 : Mathf.Max(0, time));
            studio.aspect = (float)target.width / target.height;
            var inverse = Quaternion.Inverse(rotation);
            var bounds = new Bounds(inverse * model.Body.Bounds.center, Vector3.zero);
            Vector3 origin = new Vector3(0, -5000, 0);
            int slot = 0;
            void Attach(Batch batch, Vector3 offset, Quaternion orientation, Vector3 rest)
            {
                if (slot == samples.Count)
                {
                    var part = new GameObject("Studio part") { layer = StudioLayer };
                    var renderer = part.AddComponent<MeshRenderer>();
                    renderer.shadowCastingMode = ShadowCastingMode.On;
                    renderer.receiveShadows = true;
                    renderer.sharedMaterial = studioMetal;
                    samples.Add(part.AddComponent<MeshFilter>());
                }
                var mesh = samples[slot++];
                mesh.transform.SetPositionAndRotation(origin + offset, orientation);
                mesh.sharedMesh = batch.Mesh;
                mesh.gameObject.SetActive(true);
                var b = batch.Bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 sign = new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1);
                    bounds.Encapsulate(inverse * (rest + b.center + Vector3.Scale(b.extents, sign)));
                }
            }
            Attach(model.Body, Vector3.zero, Quaternion.identity, Vector3.zero);
            float travel = time * Mathf.Clamp(.65f * spec.Speed / spec.Radius, .8f, 3);
            float phase = GaitPhase(spec, time, travel);
            foreach (var part in model.Parts)
            {
                Vector3 pivot = part.Pivot;
                Quaternion local = Quaternion.identity;
                if (time >= 0) Pose(part, spec, null, Quaternion.identity, time, phase, .72f, travel, out pivot, out local);
                Attach(part.Batch, pivot, local, part.Pivot);
            }
            studio.orthographic = target != stage;
            float span = Mathf.Max(bounds.extents.x / studio.aspect, bounds.extents.y);
            studio.orthographicSize = span * (time >= 0 ? 1.06f : 1.01f) / zoom;
            float distance = 10;
            if (!studio.orthographic)
            {
                distance = bounds.extents.z + span * 3;
                studio.fieldOfView = 2 * Mathf.Atan(studio.orthographicSize / distance) * Mathf.Rad2Deg;
            }
            studio.transform.SetPositionAndRotation(origin + rotation * (bounds.center - Vector3.forward * distance), rotation);
            var previous = RenderTexture.active;
            portraitRequest.destination = target;
            try
            {
                RenderPipeline.SubmitRenderRequest(studio, portraitRequest);
            }
            finally
            {
                RenderTexture.active = previous;
                portraitRequest.destination = null;
                for (int i = 0; i < slot; i++) samples[i].gameObject.SetActive(false);
            }
        }

        void DisposePortraits()
        {
            foreach (var pair in portraits) Object.Destroy(pair.Value);
            foreach (var part in samples) if (part) Object.Destroy(part.gameObject);
            if (stage) Object.Destroy(stage);
            if (studioMetal) Object.Destroy(studioMetal);
            if (studio) Object.Destroy(studio.gameObject);
        }
    }
}
