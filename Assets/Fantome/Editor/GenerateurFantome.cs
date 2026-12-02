using INYS.Menu;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace INYS.Joueur.Edition
{
    /// <summary>
    /// Crée les prefabs du fantôme jouable et de la caméra qui le suit, à poser dans le hub et
    /// dans chaque chapitre. Une fois créés, on les retouche directement (double-clic sur le prefab).
    /// </summary>
    public static class GenerateurFantome
    {
        public const string Dossier = "Assets/Fantome";
        public const string CheminFantome = Dossier + "/Fantome.prefab";
        public const string CheminCamera = Dossier + "/Camera Fantome.prefab";
        const float Px = 1f / 16f;

        public static readonly Color Brume = new Color(0.06f, 0.07f, 0.1f);

        [MenuItem("INYS/Fantôme/Générer les prefabs")]
        public static void Generer()
        {
            bool existe = AssetDatabase.LoadAssetAtPath<GameObject>(CheminFantome) != null
                       || AssetDatabase.LoadAssetAtPath<GameObject>(CheminCamera) != null;
            if (existe && !EditorUtility.DisplayDialog("Fantôme",
                    "Les prefabs du fantôme existent déjà. Les remplacer ? Tes retouches dessus seront perdues.", "Remplacer", "Annuler"))
                return;
            CreerFantome();
            CreerCamera();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(CheminFantome);
            Debug.Log("[Fantôme] Prefabs créés dans " + Dossier + ".");
        }

        /// <summary>Le prefab du fantôme, créé s'il n'existe pas encore.</summary>
        public static GameObject PrefabFantome()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(CheminFantome);
            return p != null ? p : CreerFantome();
        }

        /// <summary>Le prefab de la caméra, créé s'il n'existe pas encore.</summary>
        public static GameObject PrefabCamera()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(CheminCamera);
            return p != null ? p : CreerCamera();
        }

        static GameObject CreerFantome()
        {
            Dossiers();
            var go = new GameObject("Fantôme");
            try
            {
                var f = go.AddComponent<Fantome>();
                f.ControlesParDefaut();

                var v = new GameObject("Visuel");
                v.transform.SetParent(go.transform, false);
                v.transform.localScale = Vector3.one * 0.72f;
                v.AddComponent<MeshFilter>();
                var mr = v.AddComponent<MeshRenderer>();
                mr.sharedMaterial = Materiau("Fantome", new Color(1.25f, 1.25f, 1.3f));
                mr.shadowCastingMode = ShadowCastingMode.Off;
                var g = v.AddComponent<GhostPlaceholder>();
                g.amplitude = 0.04f;
                g.inclinaison = 2f;

                Material noir = Materiau("Yeux", new Color(0.02f, 0.02f, 0.04f));
                var yeux = new Transform[2];
                for (int i = 0; i < 2; i++)
                {
                    GameObject oeil = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Object.DestroyImmediate(oeil.GetComponent<Collider>());
                    oeil.name = i == 0 ? "Oeil gauche" : "Oeil droit";
                    oeil.transform.SetParent(v.transform, false);
                    oeil.transform.localPosition = new Vector3(i == 0 ? -0.16f : 0.16f, 0.14f, -0.01f);
                    oeil.transform.localScale = new Vector3(0.11f, 0.17f, 1f);
                    oeil.GetComponent<MeshRenderer>().sharedMaterial = noir;
                    yeux[i] = oeil.transform;
                }
                g.yeux = yeux;

                var lg = new GameObject("Lueur");
                lg.transform.SetParent(go.transform, false);
                lg.transform.localPosition = new Vector3(0f, 0f, -0.6f);
                var l = lg.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(0.75f, 0.85f, 1f);
                l.range = 5f;
                l.intensity = 1.6f;
                l.shadows = LightShadows.None;

                f.visuel = v.transform;
                f.lueur = l;
                GenerateurAnimationsFantome.Equiper(go);
                return PrefabUtility.SaveAsPrefabAsset(go, CheminFantome);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        static GameObject CreerCamera()
        {
            Dossiers();
            var go = new GameObject("Caméra Fantôme") { tag = "MainCamera" };
            try
            {
                var cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
                cam.orthographic = false;
                cam.fieldOfView = 40f;
                cam.nearClipPlane = 0.3f;
                cam.farClipPlane = 120f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Brume;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                var suivi = go.AddComponent<CameraFantome>();
                go.transform.position = new Vector3(0f, 0f, -suivi.distance);
                return PrefabUtility.SaveAsPrefabAsset(go, CheminCamera);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        static void Dossiers()
        {
            if (!AssetDatabase.IsValidFolder(Dossier)) AssetDatabase.CreateFolder("Assets", "Fantome");
            if (!AssetDatabase.IsValidFolder(Dossier + "/Materiaux")) AssetDatabase.CreateFolder(Dossier, "Materiaux");
        }

        /// <summary>Matériau du menu s'il existe (même fantôme partout), sinon un équivalent ici.</summary>
        static Material Materiau(string nom, Color couleur)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Menu/Materiaux/{nom}.mat");
            if (m != null) return m;
            string chemin = $"{Dossier}/Materiaux/{nom}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = nom };
            m.SetColor("_BaseColor", couleur);
            m.SetFloat("_Cull", 0f);
            AssetDatabase.CreateAsset(m, chemin);
            return m;
        }
    }
}
