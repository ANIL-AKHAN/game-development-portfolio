using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MetroDrift.Editor
{
    // Temporary review studio only; never saved into the game scene.
    public static class MetroBoardReview
    {
        public static void Capture()
        {
            EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            var view = Object.FindAnyObjectByType<MetroPresentation>();
            var source = view.board.Find(MetroPulseBoard.Marker);
            if (!source) throw new InvalidOperationException("Pulse board missing");
            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            var enabled = lights.Select(light => light.enabled).ToArray();
            var ambient = RenderSettings.ambientLight;
            var mode = RenderSettings.ambientMode;
            GameObject model = null, studio = null;
            try
            {
                foreach (var light in lights) light.enabled = false;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(.22f,.24f,.30f);
                studio = new GameObject("Temporary board review studio");
                model = Object.Instantiate(source.gameObject);
                model.transform.position = new Vector3(500,500,500);
                model.transform.rotation = Quaternion.identity;
                model.transform.localScale = source.lossyScale;
                foreach (var transform in model.GetComponentsInChildren<Transform>(true)) transform.gameObject.layer = 31;
                var bounds = model.GetComponentsInChildren<Renderer>().First().bounds;
                foreach (var renderer in model.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(renderer.bounds);
                var cameraObject = new GameObject("Review camera"); cameraObject.transform.SetParent(studio.transform);
                var camera = cameraObject.AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.018f,.024f,.045f);
                camera.cullingMask = 1 << 31; camera.fieldOfView = 36; camera.nearClipPlane = .01f; camera.farClipPlane = 20;
                camera.aspect = 1.5f; camera.allowMSAA=true; camera.allowHDR=true;
                AddLight(studio.transform, new Vector3(55,-35,0), Color.white, 1.3f);
                AddLight(studio.transform, new Vector3(35,150,0), new Color(.68f,.87f,1), .65f);
                AddLight(studio.transform, new Vector3(150,25,0), new Color(1,.61f,.83f), .65f);
                camera.transform.position = bounds.center + new Vector3(1.05f,1.12f,-1.4f);
                camera.transform.LookAt(bounds.center);
                Render(camera, "pulse-r2-board-studio-top.png");
                camera.transform.position = bounds.center + new Vector3(1.05f,-1.12f,-1.4f);
                camera.transform.LookAt(bounds.center);
                Render(camera, "pulse-r2-board-studio-under.png");
            }
            finally
            {
                if (model) Object.DestroyImmediate(model);
                if (studio) Object.DestroyImmediate(studio);
                RenderSettings.ambientLight = ambient; RenderSettings.ambientMode = mode;
                for (int i=0;i<lights.Length;i++) if(lights[i]) lights[i].enabled=enabled[i];
            }
        }
        static void AddLight(Transform parent, Vector3 angles, Color color, float intensity)
        {
            var light = new GameObject("Studio light").AddComponent<Light>(); light.transform.SetParent(parent);
            light.type = LightType.Directional; light.transform.rotation = Quaternion.Euler(angles);
            light.color = color; light.intensity = intensity; light.cullingMask = 1 << 31;
        }
        static void Render(Camera camera, string name)
        {
            var rt = new RenderTexture(1200,800,24) { antiAliasing=4 }; var image = new Texture2D(1200,800,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            try
            {
                camera.targetTexture=rt; camera.Render(); RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,1200,800),0,0); image.Apply();
                var folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..","QA")); Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder,name),image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture=null; RenderTexture.active=previous; rt.Release();
                Object.DestroyImmediate(rt); Object.DestroyImmediate(image);
            }
        }
    }
}
