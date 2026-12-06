using System.IO;
using NycGame.Life;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using Light = UnityEngine.Light;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Sixteen indoor people rendered front-on in different poses into a 2048 x 1024 atlas (8 x 2 cells, each 1 m wide and
    /// 2 m tall with the feet at the bottom), for the people painted into shop windows and entrance glass.
    /// </summary>
    public static class PeopleAtlasBuilder
    {
        public const string Path = IndoorPeopleBuilder.Folder + "/PeopleAtlas.png";
        public const int Columns = 8, Rows = 2, CellWidth = 256, CellHeight = 512;
        static readonly string[] Poses = { "Idle", "Talk", "Phone", "Look", "Listen", "Drink", "Idle2", "Talk2" };

        public static Texture2D Build()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var rt = new RenderTexture(CellWidth, CellHeight, 24, RenderTextureFormat.ARGB32);
            var atlas = new Texture2D(Columns * CellWidth, Rows * CellHeight, TextureFormat.RGBA32, false);
            try
            {
                var cam = new GameObject("AtlasCamera").AddComponent<Camera>();
                SceneManager.MoveGameObjectToScene(cam.gameObject, scene);
                cam.scene = scene;
                cam.orthographic = true;
                cam.orthographicSize = 1f;
                cam.aspect = 0.5f;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 10f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.targetTexture = rt;
                cam.transform.SetPositionAndRotation(new Vector3(0f, 1f, 4f), Quaternion.Euler(0f, 180f, 0f));
                foreach (var (euler, intensity) in new[] { (new Vector3(25f, 160f, 0f), 1.1f), (new Vector3(10f, 220f, 0f), 0.5f) })
                {
                    var light = new GameObject("Light").AddComponent<Light>();
                    SceneManager.MoveGameObjectToScene(light.gameObject, scene);
                    light.type = LightType.Directional;
                    light.intensity = intensity;
                    light.transform.rotation = Quaternion.Euler(euler);
                }

                for (int cell = 0; cell < Columns * Rows; cell++)
                {
                    var person = (GameObject)PrefabUtility.InstantiatePrefab(IndoorPeopleBuilder.Load(cell), scene);
                    person.transform.rotation = Quaternion.Euler(0f, (cell * 37 % 50) - 25f, 0f);
                    var animator = person.GetComponent<IndoorPerson>().animator;
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // the prefab's culled Animator may skip posing for an offscreen evaluation
                    var graph = PlayableGraph.Create("Pose");
                    try
                    {
                        var clip = Clip(animator, Poses[cell % Poses.Length]);
                        var playable = AnimationClipPlayable.Create(graph, clip);
                        AnimationPlayableOutput.Create(graph, "Out", animator).SetSourcePlayable(playable);
                        graph.Evaluate();
                        playable.SetTime(clip.length * 0.3f);
                        graph.Evaluate();
                        var black = Render(cam, rt, Color.black);
                        var white = Render(cam, rt, Color.white);
                        var px = new Color[black.Length];
                        for (int i = 0; i < px.Length; i++)
                        {
                            float a = Mathf.Clamp01(1f - ((white[i].r - black[i].r) + (white[i].g - black[i].g) + (white[i].b - black[i].b)) / 3f);
                            px[i] = a > 0.01f ? new Color(black[i].r / a, black[i].g / a, black[i].b / a, a) : Color.clear;
                        }
                        atlas.SetPixels((cell % Columns) * CellWidth, (cell / Columns) * CellHeight, CellWidth, CellHeight, px);
                    }
                    finally { graph.Destroy(); Object.DestroyImmediate(person); }
                }
                atlas.Apply();
                File.WriteAllBytes(Path, atlas.EncodeToPNG());
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(atlas);
            }
            AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceUpdate);
            TextureTools.Configure(Path, TextureTools.Kind.Color, 2048, 2048);
            var importer = (TextureImporter)AssetImporter.GetAtPath(Path);
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
            var window = MaterialLibrary.Get(Mat.InteriorWindow);
            window.SetTexture("_People", tex);
            EditorUtility.SetDirty(window);
            AssetDatabase.SaveAssets();
            return tex;
        }

        static AnimationClip Clip(Animator animator, string state)
        {
            foreach (var s in ((AnimatorController)animator.runtimeAnimatorController).layers[0].stateMachine.states)
                if (s.state.name == state) return (AnimationClip)s.state.motion;
            return null;
        }

        static Color[] Render(Camera cam, RenderTexture rt, Color background)
        {
            cam.backgroundColor = background;
            cam.Render();
            var read = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            read.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = previous;
            var px = read.GetPixels();
            Object.DestroyImmediate(read);
            return px;
        }
    }
}
