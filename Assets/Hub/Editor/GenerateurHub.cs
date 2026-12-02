using System.Collections.Generic;
using System.IO;
using INYS.Menu;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace INYS.Hub.Edition
{
    /// <summary>
    /// Construit dans la scène ouverte (Hub) un château provisoire vu de côté : trois étages de
    /// salles reliés par des plateformes, des tableaux de chapitres contre le mur du fond, des
    /// orbes, le fantôme et la caméra qui le suit. Tout se retouche ensuite à la main.
    /// Crée aussi la liste des chapitres et une scène vide par chapitre, ajoutées aux Build Settings.
    /// </summary>
    public static class GenerateurHub
    {
        const string Dossier = "Assets/Hub";
        const string DossierMateriaux = "Assets/Hub/Materiaux";
        const string CheminListe = "Assets/Hub/Chapitres.asset";
        const string DossierScenes = "Assets/Scenes/Chapitres";
        const string NomRacine = "Hub - Château";
        const string CheminMusique = "Assets/Hub/Audio/MusiqueHub.ogg";
        const float Px = 1f / 16f;
        const float MurZ = 1f;  // face avant du mur du fond

        static readonly Color Brume = new Color(0.06f, 0.07f, 0.1f);

        // Sols des étages (dessus) et emplacements des tableaux : 3 par étage
        static readonly float[] Etages = { 0f, 9f, 17f };
        static readonly float[] Colonnes = { 16f, 28f, 40f };

        [MenuItem("INYS/Hub/Générer le château")]
        public static void Generer()
        {
            GameObject existant = GameObject.Find(NomRacine);
            if (existant != null)
            {
                if (!EditorUtility.DisplayDialog("Hub", "Un château existe déjà dans la scène. Le remplacer ?", "Remplacer", "Annuler"))
                    return;
                Undo.DestroyObjectImmediate(existant);
            }
            Scene scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                EditorUtility.DisplayDialog("Hub", "Enregistre d'abord la scène (Hub.unity).", "OK");
                return;
            }

            Dossiers();
            ListeChapitres liste = ListeOuDefaut();
            CreerScenesChapitres(liste, scene.path);

            var racine = new GameObject(NomRacine);
            Undo.RegisterCreatedObjectUndo(racine, "Générer le château");

            Ambiance();
            ConstruireChateau(racine.transform);
            ConstruireDecor(racine.transform);
            ConstruireTableaux(racine.transform, liste);
            Fantome fantome = ConstruireFantome(racine.transform);
            PreparerCamera(fantome);
            ConstruirePoussiere(racine.transform);
            ConstruireVolume(racine.transform);
            ConstruireMusique(racine.transform);

            EditorSceneManager.MarkSceneDirty(racine.scene);
            Selection.activeGameObject = fantome.gameObject;
            Debug.Log("[Hub] Château généré. Enregistre la scène, puis lance-la (ou passe par New Game / Continue).");
        }

        /// <summary>Ajoute (ou remplace) la musique dans la scène ouverte sans regénérer le château.</summary>
        [MenuItem("INYS/Hub/Ajouter la musique")]
        public static void MenuMusique()
        {
            GameObject chateau = GameObject.Find(NomRacine);
            Transform parent = chateau != null ? chateau.transform : null;
            Transform existante = parent != null ? parent.Find("Musique") : null;
            if (existante == null && parent == null)
            {
                GameObject seule = GameObject.Find("Musique");
                if (seule != null) existante = seule.transform;
            }
            if (existante != null) Undo.DestroyObjectImmediate(existante.gameObject);
            GameObject go = ConstruireMusique(parent);
            if (go == null) return;
            Undo.RegisterCreatedObjectUndo(go, "Ajouter la musique");
            EditorSceneManager.MarkSceneDirty(go.scene);
            Selection.activeGameObject = go;
        }

        [MenuItem("INYS/Hub/Créer les scènes des chapitres")]
        public static void MenuScenes()
        {
            Dossiers();
            ListeChapitres liste = ListeOuDefaut();
            CreerScenesChapitres(liste, "Assets/Scenes/Hub.unity");
            Selection.activeObject = liste;
        }

        public static ListeChapitres TrouverListe()
        {
            var l = AssetDatabase.LoadAssetAtPath<ListeChapitres>(CheminListe);
            if (l != null) return l;
            string[] guids = AssetDatabase.FindAssets("t:ListeChapitres");
            if (guids.Length > 0) return AssetDatabase.LoadAssetAtPath<ListeChapitres>(AssetDatabase.GUIDToAssetPath(guids[0]));
            Debug.LogWarning("[Hub] Aucune liste de chapitres : lance INYS/Hub/Générer le château.");
            return null;
        }

        // ---------------------------------------------------------------- chapitres

        static void Dossiers()
        {
            if (!AssetDatabase.IsValidFolder(Dossier)) AssetDatabase.CreateFolder("Assets", "Hub");
            if (!AssetDatabase.IsValidFolder(DossierMateriaux)) AssetDatabase.CreateFolder(Dossier, "Materiaux");
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder(DossierScenes)) AssetDatabase.CreateFolder("Assets/Scenes", "Chapitres");
        }

        /// <summary>La liste existante, sinon une liste de chapitres provisoires (un par emplacement).</summary>
        static ListeChapitres ListeOuDefaut()
        {
            var l = AssetDatabase.LoadAssetAtPath<ListeChapitres>(CheminListe);
            if (l != null) return l;

            l = ScriptableObject.CreateInstance<ListeChapitres>();
            Color[] teintes =
            {
                new Color(0.55f, 0.62f, 0.78f), new Color(0.8f, 0.78f, 0.7f), new Color(0.35f, 0.45f, 0.6f),
                new Color(0.62f, 0.55f, 0.45f), new Color(0.75f, 0.68f, 0.5f), new Color(0.5f, 0.6f, 0.65f),
                new Color(0.6f, 0.5f, 0.62f), new Color(0.45f, 0.58f, 0.5f), new Color(0.85f, 0.8f, 0.65f),
            };
            for (int i = 0; i < teintes.Length; i++)
                l.chapitres.Add(new Chapitre
                {
                    id = $"chapitre-{i + 1}",
                    titre = $"Chapitre {i + 1}",
                    teinte = teintes[i],
                    apresLePrecedent = i > 0,
                });
            AssetDatabase.CreateAsset(l, CheminListe);
            AssetDatabase.SaveAssets();
            return l;
        }

        /// <summary>Une scène vide par chapitre qui n'en a pas, et tout dans les Build Settings.</summary>
        static void CreerScenesChapitres(ListeChapitres liste, string cheminHub)
        {
            Scene active = SceneManager.GetActiveScene();
            foreach (Chapitre c in liste.chapitres)
            {
                if (c == null || string.IsNullOrEmpty(c.id)) continue;
                if (!string.IsNullOrEmpty(c.scene) && File.Exists(c.scene)) continue;
                string chemin = $"{DossierScenes}/{c.id}.unity";
                if (!File.Exists(chemin))
                {
                    Scene s = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Additive);
                    EditorSceneManager.SaveScene(s, chemin);
                    EditorSceneManager.CloseScene(s, true);
                }
                c.scene = chemin;
            }
            if (active.IsValid()) SceneManager.SetActiveScene(active);
            EditorUtility.SetDirty(liste);
            AssetDatabase.SaveAssets();

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            void Ajouter(string chemin)
            {
                if (string.IsNullOrEmpty(chemin) || !File.Exists(chemin)) return;
                if (scenes.Exists(s => s.path == chemin)) return;
                scenes.Add(new EditorBuildSettingsScene(chemin, true));
            }
            Ajouter(cheminHub);
            foreach (Chapitre c in liste.chapitres) if (c != null) Ajouter(c.scene);
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ---------------------------------------------------------------- château

        static void Ambiance()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Brume;
            RenderSettings.fogStartDistance = 14f;
            RenderSettings.fogEndDistance = 60f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.07f, 0.08f, 0.11f);

            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type != LightType.Directional || !l.enabled) continue;
                Undo.RecordObject(l, "Éteindre la lumière directionnelle");
                l.enabled = false;
                Debug.Log($"[Hub] Lumière directionnelle « {l.name} » désactivée (château sombre).", l);
            }
        }

        /// <summary>Les solides : murs, sols des étages et plateformes pour monter.</summary>
        static void ConstruireChateau(Transform racine)
        {
            Transform t = Enfant(racine, "Solides");
            Material pierre = Materiau("Pierre", false, new Color(0.2f, 0.21f, 0.25f));
            Material marche = Materiau("Pierre claire", false, new Color(0.3f, 0.3f, 0.34f));

            Bloc(t, "Sol", -2f, -2f, 62f, 0f, pierre);
            Bloc(t, "Plafond", -2f, 27f, 62f, 29f, pierre);
            Bloc(t, "Mur gauche", -2f, 0f, 0f, 27f, pierre);
            Bloc(t, "Mur droit", 60f, 0f, 62f, 27f, pierre);

            // 1er étage, atteint par la droite
            Bloc(t, "Étage 1", 8f, 8f, 52f, 9f, pierre);
            Bloc(t, "Marche 1a", 56f, 2f, 60f, 3f, marche);
            Bloc(t, "Marche 1b", 52f, 5f, 56f, 6f, marche);

            // 2e étage, atteint par la gauche
            Bloc(t, "Étage 2", 4f, 16f, 48f, 17f, pierre);
            Bloc(t, "Marche 2a", 3f, 11f, 7f, 12f, marche);
            Bloc(t, "Marche 2b", 0f, 13.5f, 3f, 14.5f, marche);
        }

        /// <summary>Mur du fond, pilastres, porte d'entrée et colonnes au premier plan (sans collision).</summary>
        static void ConstruireDecor(Transform racine)
        {
            Transform t = Enfant(racine, "Décor");
            Material fond = Materiau("Mur du fond", false, new Color(0.11f, 0.12f, 0.15f));
            Material pilastre = Materiau("Pilastre", false, new Color(0.16f, 0.17f, 0.2f));
            Material sombre = Materiau("Avant-plan", false, new Color(0.02f, 0.02f, 0.03f));

            Bloc(t, "Mur du fond", -2f, -2f, 62f, 29f, fond, false, MurZ, MurZ + 0.6f);
            foreach (float x in new[] { 10f, 22f, 34f, 46f })
                Bloc(t, $"Pilastre {x}", x - 0.6f, 0f, x + 0.6f, 27f, pilastre, false, MurZ - 0.3f, MurZ);
            Bloc(t, "Porte d'entrée", 0.5f, 0f, 3.5f, 4.5f, sombre, false, MurZ - 0.05f, MurZ);
            foreach (float x in new[] { 23f, 47f })
                Bloc(t, $"Colonne avant {x}", x - 0.7f, -2f, x + 0.7f, 29f, sombre, false, -3.2f, -2.6f);
        }

        static void ConstruireTableaux(Transform racine, ListeChapitres liste)
        {
            Transform t = Enfant(racine, "Tableaux");
            Transform orbes = Enfant(racine, "Orbes");
            Material cadre = Materiau("Cadre", false, new Color(0.42f, 0.38f, 0.32f));
            Material toile = Materiau("Toile", true, Color.white);
            Material orbe = Materiau("Orbe", true, new Color(2.6f, 2.0f, 1.15f));
            var police = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/cinzel/Cinzel-Regular SDF.asset");

            int places = Etages.Length * Colonnes.Length;
            for (int i = 0; i < liste.chapitres.Count; i++)
            {
                Chapitre c = liste.chapitres[i];
                if (c == null) continue;
                // Au-delà des emplacements prévus, les tableaux s'alignent au rez-de-chaussée, à gauche
                Vector2 p = i < places
                    ? new Vector2(Colonnes[i % Colonnes.Length], Etages[i / Colonnes.Length])
                    : new Vector2(6f + (i - places) * 0.5f, 0f);

                var go = new GameObject("Tableau - " + c.titre);
                go.transform.SetParent(t, false);
                go.transform.position = new Vector3(p.x, p.y, MurZ - 0.02f);
                var tab = go.AddComponent<Tableau>();
                tab.liste = liste;
                tab.chapitre = c.id;
                tab.materiauCadre = cadre;
                tab.materiauToile = toile;
                tab.police = police;
                tab.Rafraichir();

                Orbe(orbes, $"Orbe {c.titre}", new Vector3(p.x - 2.6f, p.y + 5.4f, 0.4f), orbe, 3f + i * 0.3f);
            }
            if (liste.chapitres.Count > places)
                Debug.LogWarning($"[Hub] {liste.chapitres.Count - places} tableau(x) sans emplacement prévu : placés au rez-de-chaussée, à déplacer à la main.");

            Orbe(orbes, "Orbe entrée", new Vector3(5f, 5f, 0.4f), orbe, 4.1f);
            Orbe(orbes, "Orbe montée droite", new Vector3(55f, 9f, 0.4f), orbe, 3.7f);
            Orbe(orbes, "Orbe montée gauche", new Vector3(3f, 18f, 0.4f), orbe, 4.4f);
        }

        static void Orbe(Transform parent, string nom, Vector3 position, Material m, float periode)
        {
            GameObject o = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(o.GetComponent<Collider>());
            o.name = nom;
            o.transform.SetParent(parent, false);
            o.transform.position = position;
            o.transform.localScale = Vector3.one * 0.3f;
            var mr = o.GetComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = ShadowCastingMode.Off;

            var lg = new GameObject("Lumière");
            lg.transform.SetParent(o.transform, false);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.82f, 0.55f);
            l.range = 9f;
            l.intensity = 4f;
            l.shadows = LightShadows.None;

            var lo = o.AddComponent<LightOrb>();
            lo.lumiere = l;
            lo.periode = periode;
            lo.amplitude = 0.15f;
        }

        static Fantome ConstruireFantome(Transform racine)
        {
            var depart = new GameObject("Départ");
            depart.transform.SetParent(racine, false);
            depart.transform.position = new Vector3(2f, 7f * Px, 0f);

            var go = new GameObject("Fantôme");
            go.transform.SetParent(racine, false);
            go.transform.position = depart.transform.position;
            var f = go.AddComponent<Fantome>();
            f.ControlesParDefaut();

            var v = new GameObject("Visuel");
            v.transform.SetParent(go.transform, false);
            v.transform.localScale = Vector3.one * 0.72f;
            v.AddComponent<MeshFilter>();
            var mr = v.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MateriauMenu("Fantome", new Color(1.25f, 1.25f, 1.3f));
            mr.shadowCastingMode = ShadowCastingMode.Off;
            var g = v.AddComponent<GhostPlaceholder>();
            g.amplitude = 0.04f;
            g.inclinaison = 2f;

            Material noir = MateriauMenu("Yeux", new Color(0.02f, 0.02f, 0.04f));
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
            depart.AddComponent<DepartHub>().fantome = f;
            return f;
        }

        static void PreparerCamera(Fantome fantome)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                Undo.RegisterCreatedObjectUndo(go, "Caméra du hub");
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            Undo.RecordObject(cam, "Caméra du hub");
            Undo.RecordObject(cam.transform, "Caméra du hub");
            cam.orthographic = false;
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 120f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Brume;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var suivi = cam.GetComponent<CameraHub>();
            if (suivi == null) suivi = Undo.AddComponent<CameraHub>(cam.gameObject);
            suivi.cible = fantome;
            Vector3 p = fantome.transform.position;
            cam.transform.SetPositionAndRotation(new Vector3(Mathf.Max(p.x, 11f), Mathf.Max(p.y + 1.2f, 4.7f), -suivi.distance), Quaternion.identity);
        }

        static void ConstruirePoussiere(Transform racine)
        {
            var go = new GameObject("Poussière lumineuse");
            go.transform.SetParent(racine, false);
            go.transform.position = new Vector3(30f, 13f, 0f);
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 14f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.7f, 0.6f), new Color(0.7f, 0.8f, 1f, 0.45f));
            main.maxParticles = 400;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 30f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(62f, 28f, 4f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.2f;
            noise.frequency = 0.15f;

            var couleur = ps.colorOverLifetime;
            couleur.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            couleur.color = grad;

            var rendu = go.GetComponent<ParticleSystemRenderer>();
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Menu/Materiaux/Poussiere.mat");
            if (mat != null) rendu.sharedMaterial = mat;
            rendu.shadowCastingMode = ShadowCastingMode.Off;
        }

        static void ConstruireVolume(Transform racine)
        {
            var profil = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Menu/MenuPostTraitement.asset");
            if (profil == null) return;
            var go = new GameObject("Post-traitement");
            go.transform.SetParent(racine, false);
            var v = go.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = 1f;
            v.sharedProfile = profil;
        }

        /// <summary>Musique d'ambiance du hub : non spatialisée, en boucle dès le chargement.</summary>
        static GameObject ConstruireMusique(Transform racine)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(CheminMusique);
            if (clip == null)
            {
                Debug.LogWarning($"[Hub] Musique introuvable : {CheminMusique}");
                return null;
            }
            var go = new GameObject("Musique");
            if (racine != null) go.transform.SetParent(racine, false);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = true;
            source.spatialBlend = 0f;
            source.volume = 0.6f;
            source.priority = 0;
            return go;
        }

        // ---------------------------------------------------------------- outils

        static Transform Enfant(Transform parent, string nom)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        /// <summary>Un pavé de x0,y0 à x1,y1 (cases), sur la profondeur z0..z1.</summary>
        static void Bloc(Transform parent, string nom, float x0, float y0, float x1, float y1, Material m,
                         bool collision = true, float z0 = -0.5f, float z1 = 0.5f)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nom;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f);
            go.transform.localScale = new Vector3(x1 - x0, y1 - y0, z1 - z0);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            if (!collision)
            {
                Object.DestroyImmediate(go.GetComponent<Collider>());
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static Material Materiau(string nom, bool unlit, Color couleur)
        {
            string chemin = $"{DossierMateriaux}/{nom}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m != null) return m;

            Shader s = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            m = new Material(s) { name = nom };
            m.SetColor("_BaseColor", couleur);
            if (!unlit)
            {
                m.SetFloat("_Smoothness", 0.08f);
                m.SetFloat("_Metallic", 0f);
                m.SetFloat("_SpecularHighlights", 0f);
                m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            }
            AssetDatabase.CreateAsset(m, chemin);
            return m;
        }

        /// <summary>Matériau du menu s'il existe (fantôme, yeux), sinon un équivalent dans le hub.</summary>
        static Material MateriauMenu(string nom, Color couleur)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Menu/Materiaux/{nom}.mat");
            if (m != null) return m;
            m = Materiau(nom, true, couleur);
            m.SetFloat("_Cull", 0f);
            return m;
        }
    }
}
