using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tide
{
    public partial class Game
    {
        IEnumerator CheckSecondDisplay(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            Debug.Log("TIDE monitors " + Display.displays.Length);
            if (Display.displays.Length < 2) { Application.Quit(2); yield break; }
            CycleChartLayout(true);
            var camera = chartSecondary.Camera;
            chartSecondary.Center = chartSecondary.Destination = Vector2.one * W.Size / 2;
            chartSecondary.Zoom = chartSecondary.DesiredZoom = ChartFit(chartSecondary);
            int primaryCount=0, secondaryCount=0;
            Texture2D rendered=null;
            void OnFrame(ScriptableRenderContext context, Camera view)
            {
                if (view == chartPrimary.Camera) primaryCount++;
                if (view != camera) return;
                if (++secondaryCount != 18) return;
                var bounds = camera.pixelRect;
                rendered = new Texture2D((int)bounds.width, (int)bounds.height, TextureFormat.RGB24, false);
                rendered.ReadPixels(bounds,0,0,false);
                rendered.Apply();
            }
            RenderPipelineManager.endCameraRendering += OnFrame;
            try
            {
                var timeout = Time.realtimeSinceStartup + 12;
                while (Time.realtimeSinceStartup < timeout && (primaryCount<20 || secondaryCount<20)) yield return null;
            }
            finally
            {
                RenderPipelineManager.endCameraRendering -= OnFrame;
            }
            int colors=0;
            if (rendered)
            {
                colors = rendered.GetPixels32().Distinct().Take(64).Count();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,"second.png"),rendered.EncodeToPNG());
                Destroy(rendered);
            }
            var center=ChartSurface(camera,camera.pixelRect.center);
            bool valid = Display.displays[1].active && primaryCount>=20 && secondaryCount>=20 &&
                camera.targetDisplay==1 && chartPrimary.Camera.targetDisplay==0 && colors>32 &&
                Vector2.Distance(center,chartSecondary.Center)<10 && Vector2.Distance(center,chartPrimary.Center)>20;
            Debug.Log($"TIDE screens primary={primaryCount} secondary={secondaryCount} target={camera.targetDisplay} size={camera.pixelRect.size} colors={colors} center={center}");
            CycleChartLayout(true);
            if (!valid || Views.Count!=1) { Application.Quit(3); yield break; }
            Debug.Log("TIDE OK Displays");
            Application.Quit();
        }
    }
}
