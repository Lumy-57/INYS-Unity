using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace INYS.Menu.Edition
{
    /// <summary>
    /// Construit dans la scène ouverte un fond de menu provisoire : grotte en couches de
    /// parallaxe, orbes, fantôme, poussière lumineuse et points de vue de caméra.
    /// Tout est ensuite réglable à la main dans l'inspecteur.
    /// </summary>
    public static class GenerateurMenu
    {
        const string Dossier = "Assets/Menu/Materiaux";
        const string NomRacine = "Menu - Fond parallaxe";
        const float CamZ = -12f;

        static readonly Color Brume = new Color(0.075f, 0.09f, 0.14f);

        struct Couche
        {
            public string nom; public float z; public Color couleur; public Vector2 suivi;
            public float plafond, sol, relief, hauteurPics; public int pics, graine;
            public Couche(string nom, float z, Color couleur, Vector2 suivi, float plafond, float sol,
                          float relief, int pics, float hauteurPics, int graine)
            {
                this.nom = nom; this.z = z; this.couleur = couleur; this.suivi = suivi;
                this.plafond = plafond; this.sol = sol; this.relief = relief;
                this.pics = pics; this.hauteurPics = hauteurPics; this.graine = graine;
            }
        }

        [MenuItem("INYS/Menu/Générer le fond parallaxe")]
        public static void Generer()
        {
            GameObject existant = GameObject.Find(NomRacine);
            if (existant != null)
            {
                if (!EditorUtility.DisplayDialog("Fond du menu",
                        "Un fond de menu existe déjà dans la scène. Le remplacer ?", "Remplacer", "Annuler"))
                    return;
                Undo.DestroyObjectImmediate(existant);
            }

            if (!AssetDatabase.IsValidFolder("Assets/Menu")) AssetDatabase.CreateFolder("Assets", "Menu");
            if (!AssetDatabase.IsValidFolder(Dossier)) AssetDatabase.CreateFolder("Assets/Menu", "Materiaux");

            var racine = new GameObject(NomRacine);
            Undo.RegisterCreatedObjectUndo(racine, "Générer le fond du menu");

            Ambiance();
            Camera cam = PreparerCamera();
            ConstruirePoints(racine.transform);
            ConstruireDecor(racine.transform, cam);
            ConstruireOrbes(racine.transform);
            ConstruireFantome(racine.transform);
            ConstruirePoussiere(racine.transform);
            ConstruireVolume(racine.transform);

            foreach (CaveSilhouette s in racine.GetComponentsInChildren<CaveSilhouette>(true))
                s.Reconstruire();

            var rig = cam.GetComponent<MenuCameraRig>();
            if (rig != null) MenuCameraRigInspecteur.PlacerCamera(rig, racine.GetComponentInChildren<MenuPoint>());

            EditorSceneManager.MarkSceneDirty(racine.scene);
            Selection.activeGameObject = cam.gameObject;
            Debug.Log("[Menu] Fond de menu généré. Sélectionnez la caméra pour prévisualiser les points de vue.");
        }

        // ---------------------------------------------------------------- ambiance

        static void Ambiance()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Brume;
            RenderSettings.fogStartDistance = 6f;
            RenderSettings.fogEndDistance = 105f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.05f, 0.06f, 0.09f);

            // Une lumière directionnelle éclairerait toute la grotte : on l'éteint (Ctrl+Z pour annuler).
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type != LightType.Directional || !l.enabled) continue;
                Undo.RecordObject(l, "Éteindre la lumière directionnelle");
                l.enabled = false;
                Debug.Log($"[Menu] Lumière directionnelle « {l.name} » désactivée (grotte sombre).", l);
            }
        }

        static Camera PreparerCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                Undo.RegisterCreatedObjectUndo(go, "Caméra du menu");
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            Undo.RecordObject(cam, "Caméra du menu");
            cam.orthographic = false;
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 250f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Brume;

            var donnees = cam.GetUniversalAdditionalCameraData();
            Undo.RecordObject(donnees, "Caméra du menu");
            donnees.renderPostProcessing = true;

            if (cam.GetComponent<MenuCameraRig>() == null)
                Undo.AddComponent<MenuCameraRig>(cam.gameObject);
            return cam;
        }

        static void ConstruirePoints(Transform racine)
        {
            Transform groupe = Enfant(racine, "Points de vue");
            Point(groupe, "titre", new Vector3(0f, 0f, CamZ), Vector3.zero, 50f);
            Point(groupe, "jouer", new Vector3(42f, -3f, CamZ + 1f), new Vector3(0f, 8f, 0f), 48f);
            Point(groupe, "options", new Vector3(-40f, 3f, CamZ), new Vector3(0f, -8f, 0f), 50f);
            Point(groupe, "credits", new Vector3(8f, 5.5f, CamZ - 8f), new Vector3(-6f, 0f, 0f), 55f);
        }

        static void Point(Transform parent, string id, Vector3 pos, Vector3 rot, float fov)
        {
            Transform t = Enfant(parent, "Point - " + id);
            t.SetPositionAndRotation(pos, Quaternion.Euler(rot));
            var p = t.gameObject.AddComponent<MenuPoint>();
            p.id = id;
            p.fieldOfView = fov;
        }

        // ---------------------------------------------------------------- décor

        static void ConstruireDecor(Transform racine, Camera cam)
        {
            Transform decor = Enfant(racine, "Décor");

            // Fond : plan uni de la couleur de la brume, presque collé à la caméra.
            Transform fond = Enfant(decor, "5 - Fond");
            fond.position = new Vector3(0f, 0f, 85f);
            var pf = fond.gameObject.AddComponent<ParallaxLayer>();
            pf.suivi = new Vector2(0.9f, 0.9f);
            GameObject plan = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(plan.GetComponent<Collider>());
            plan.name = "Plan";
            plan.transform.SetParent(fond, false);
            plan.transform.localScale = new Vector3(420f, 260f, 1f);
            plan.GetComponent<MeshRenderer>().sharedMaterial = Materiau("Fond", true, Brume * 1.15f);

            var couches = new[]
            {
                new Couche("4 - Lointain", 48f, new Color(0.10f, 0.12f, 0.18f), new Vector2(0.25f, 0.2f), 22f, -21f, 4f, 10, 9f, 11),
                new Couche("3 - Milieu", 26f, new Color(0.07f, 0.08f, 0.12f), new Vector2(0.08f, 0.05f), 14f, -13f, 3f, 14, 6f, 23),
                new Couche("2 - Proche", 10f, new Color(0.05f, 0.05f, 0.08f), Vector2.zero, 8.5f, -8f, 2f, 16, 4f, 37),
                new Couche("1 - Avant-plan", -4f, new Color(0.012f, 0.012f, 0.02f), new Vector2(-0.12f, -0.06f), 4.4f, -3.8f, 0.8f, 9, 1.8f, 41),
            };

            foreach (Couche c in couches)
            {
                Transform t = Enfant(decor, c.nom);
                t.position = new Vector3(0f, 0f, c.z);
                var pl = t.gameObject.AddComponent<ParallaxLayer>();
                pl.suivi = c.suivi;
                pl.balancement = c.z < 0f ? new Vector2(0.05f, 0.03f) : Vector2.zero;
                pl.phase = c.graine;

                float d = c.z - CamZ;
                float largeur = 1.8f * d + 130f;
                Material m = Materiau("Roche " + c.nom.Substring(4), false, c.couleur);

                Silhouette(t, "Plafond", CaveSilhouette.Forme.Plafond, new Vector3(0f, c.plafond, 0f), largeur, c, m, 0);
                Silhouette(t, "Sol", CaveSilhouette.Forme.Sol, new Vector3(0f, c.sol, 0f), largeur, c, m, 1);
            }

            // Quelques piliers sur la couche du milieu pour rythmer les déplacements.
            Transform milieu = decor.Find("3 - Milieu");
            Material roche = Materiau("Roche Milieu", false, couches[1].couleur);
            float[] xs = { -62f, -18f, 22f, 70f };
            for (int i = 0; i < xs.Length; i++)
            {
                Transform p = Enfant(milieu, "Pilier " + (i + 1));
                p.localPosition = new Vector3(xs[i], -2f, 0f);
                var s = Ajouter(p.gameObject, roche);
                s.forme = CaveSilhouette.Forme.Rocher;
                s.largeur = 5f + i;
                s.epaisseur = 32f;
                s.relief = 2f;
                s.segments = 64;
                s.graine = 100 + i;
            }

            // Rocher de premier plan, coin bas gauche du titre.
            Transform avant = decor.Find("1 - Avant-plan");
            Transform r = Enfant(avant, "Rocher");
            r.localPosition = new Vector3(-6.5f, -3.6f, 0f);
            var sr = Ajouter(r.gameObject, Materiau("Roche Avant-plan", false, couches[3].couleur));
            sr.forme = CaveSilhouette.Forme.Rocher;
            sr.largeur = 4f;
            sr.epaisseur = 2.2f;
            sr.segments = 48;
            sr.graine = 7;
        }

        static void Silhouette(Transform parent, string nom, CaveSilhouette.Forme forme, Vector3 pos,
                               float largeur, Couche c, Material m, int decalage)
        {
            Transform t = Enfant(parent, nom);
            t.localPosition = pos;
            var s = Ajouter(t.gameObject, m);
            s.forme = forme;
            s.largeur = largeur;
            s.epaisseur = 40f;
            s.relief = c.relief;
            s.pics = c.pics;
            s.hauteurPics = forme == CaveSilhouette.Forme.Sol ? c.hauteurPics * 0.6f : c.hauteurPics;
            s.segments = 240;
            s.graine = c.graine * 10 + decalage;
        }

        static CaveSilhouette Ajouter(GameObject go, Material m)
        {
            go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            var s = go.AddComponent<CaveSilhouette>();
            return s;
        }

        // ---------------------------------------------------------------- orbes et fantôme

        static void ConstruireOrbes(Transform racine)
        {
            Transform groupe = Enfant(racine, "Orbes");
            Material m = Materiau("Orbe", true, new Color(2.6f, 2.0f, 1.15f));
            Vector3[] positions =
            {
                new Vector3(-6f, 2.4f, 4f), new Vector3(7f, -1.4f, 8f), new Vector3(44f, 0.5f, 3f), new Vector3(52f, -3f, 14f),
                new Vector3(-42f, 3.2f, 5f), new Vector3(-32f, -2.5f, 12f), new Vector3(10f, 6f, 24f),
                new Vector3(-12f, -5f, 26f), new Vector3(60f, 4f, 30f), new Vector3(-55f, 6f, 28f), new Vector3(3f, 7.5f, 6f),
            };
            for (int i = 0; i < positions.Length; i++)
            {
                GameObject o = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(o.GetComponent<Collider>());
                o.name = "Orbe " + (i + 1);
                o.transform.SetParent(groupe, false);
                o.transform.position = positions[i];
                float taille = positions[i].z > 20f ? 0.6f : 0.32f;
                o.transform.localScale = Vector3.one * taille;
                var mr = o.GetComponent<MeshRenderer>();
                mr.sharedMaterial = m;
                mr.shadowCastingMode = ShadowCastingMode.Off;

                var lg = new GameObject("Lumière");
                lg.transform.SetParent(o.transform, false);
                var l = lg.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1f, 0.82f, 0.55f);
                l.range = positions[i].z > 20f ? 14f : 7f;
                l.intensity = positions[i].z > 20f ? 8f : 4f;
                l.shadows = LightShadows.None;

                var orbe = o.AddComponent<LightOrb>();
                orbe.lumiere = l;
                orbe.periode = 3.5f + i * 0.4f;
            }
        }

        static void ConstruireFantome(Transform racine)
        {
            var go = new GameObject("Fantôme");
            go.transform.SetParent(racine, false);
            go.transform.position = new Vector3(-3.5f, -1.3f, 1.5f);
            go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Materiau("Fantome", true, new Color(1.25f, 1.25f, 1.3f));
            mr.shadowCastingMode = ShadowCastingMode.Off;
            var f = go.AddComponent<GhostPlaceholder>();

            Material noir = Materiau("Yeux", true, new Color(0.02f, 0.02f, 0.04f));
            var yeux = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                GameObject oeil = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(oeil.GetComponent<Collider>());
                oeil.name = i == 0 ? "Oeil gauche" : "Oeil droit";
                oeil.transform.SetParent(go.transform, false);
                oeil.transform.localPosition = new Vector3(i == 0 ? -0.16f : 0.16f, 0.14f, -0.01f);
                oeil.transform.localScale = new Vector3(0.11f, 0.17f, 1f);
                oeil.GetComponent<MeshRenderer>().sharedMaterial = noir;
                yeux[i] = oeil.transform;
            }
            f.yeux = yeux;

            var lg = new GameObject("Lueur");
            lg.transform.SetParent(go.transform, false);
            lg.transform.localPosition = new Vector3(0f, 0f, -0.6f);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.75f, 0.85f, 1f);
            l.range = 4.5f;
            l.intensity = 1.6f;
            l.shadows = LightShadows.None;
        }

        static void ConstruirePoussiere(Transform racine)
        {
            var go = new GameObject("Poussière lumineuse");
            go.transform.SetParent(racine, false);
            go.transform.position = new Vector3(0f, 0f, 10f);
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 14f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.13f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.7f, 0.7f), new Color(0.7f, 0.8f, 1f, 0.5f));
            main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;

            var emission = ps.emission;
            emission.rateOverTime = 45f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(150f, 30f, 30f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 0.15f;
            noise.scrollSpeed = 0.1f;

            var couleur = ps.colorOverLifetime;
            couleur.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            couleur.color = g;

            var rendu = go.GetComponent<ParticleSystemRenderer>();
            rendu.sharedMaterial = MateriauParticules();
            rendu.shadowCastingMode = ShadowCastingMode.Off;
        }

        static void ConstruireVolume(Transform racine)
        {
            string chemin = "Assets/Menu/MenuPostTraitement.asset";
            var profil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(chemin);
            if (profil == null)
            {
                profil = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profil, chemin);

                var bloom = profil.Add<Bloom>(true);
                bloom.threshold.Override(0.95f);
                bloom.intensity.Override(1.1f);
                bloom.scatter.Override(0.75f);
                var vignette = profil.Add<Vignette>(true);
                vignette.intensity.Override(0.38f);
                vignette.smoothness.Override(0.5f);

                foreach (VolumeComponent c in profil.components)
                {
                    c.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
                    AssetDatabase.AddObjectToAsset(c, profil);
                }
                EditorUtility.SetDirty(profil);
                AssetDatabase.SaveAssets();
            }

            var go = new GameObject("Post-traitement du menu");
            go.transform.SetParent(racine, false);
            var v = go.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = 1f;
            v.sharedProfile = profil;
        }

        // ---------------------------------------------------------------- outils

        static Transform Enfant(Transform parent, string nom)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static Material Materiau(string nom, bool unlit, Color couleur)
        {
            string chemin = $"{Dossier}/{nom}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m != null) return m;

            Shader s = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            m = new Material(s) { name = nom };
            m.SetColor("_BaseColor", couleur);
            m.SetFloat("_Cull", 0f); // double face
            if (!unlit)
            {
                m.SetFloat("_Smoothness", 0.05f);
                m.SetFloat("_Metallic", 0f);
                m.SetFloat("_SpecularHighlights", 0f);
                m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            }
            AssetDatabase.CreateAsset(m, chemin);
            return m;
        }

        static Material MateriauParticules()
        {
            string chemin = $"{Dossier}/Poussiere.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m != null) return m;

            m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "Poussiere" };
            m.SetTexture("_BaseMap", TextureLueur());
            m.SetColor("_BaseColor", new Color(1.8f, 1.6f, 1.3f, 1f));
            // Transparent additif
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            AssetDatabase.CreateAsset(m, chemin);
            return m;
        }

        static Texture2D TextureLueur()
        {
            string chemin = $"{Dossier}/Lueur.png";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
            if (tex != null) return tex;

            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            File.WriteAllBytes(chemin, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(chemin);
            var imp = (TextureImporter)AssetImporter.GetAtPath(chemin);
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
        }
    }
}
