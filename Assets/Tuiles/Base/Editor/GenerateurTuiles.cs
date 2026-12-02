using System.Collections.Generic;
using System.IO;
using INYS.Tuiles;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace INYS.Tuiles.Editeur
{
    /// <summary>
    /// Menu INYS > Tuiles > Générer les tuiles : crée (ou met à jour) les matériaux, maillages,
    /// prefabs 3D et tuiles reprises de tiles.png du projet Godot. Une case = 1 unité
    /// (16 px dans Godot), X vers la droite, Y vers le haut, Z en profondeur.
    /// Relancer le menu met les assets à jour sans casser les niveaux déjà peints.
    /// </summary>
    public static class GenerateurTuiles
    {
        const string Racine = "Assets/Tuiles/Base";
        const string DossierIcones = Racine + "/Icones";
        const string DossierMateriaux = Racine + "/Materiaux";
        const string DossierMaillages = Racine + "/Maillages";
        const string DossierPrefabs = Racine + "/Prefabs";
        const string DossierTuiles = Racine + "/Tuiles";

        const float Px = 1f / 16f;      // un pixel Godot
        const float Profondeur = 1f;    // épaisseur des blocs pleins

        [MenuItem("INYS/Tuiles/Générer les tuiles")]
        public static void Generer()
        {
            foreach (var d in new[] { DossierMateriaux, DossierMaillages, DossierPrefabs, DossierTuiles })
                CreerDossier(d);
            ImporterIcones();

            // Matériaux provisoires, en niveaux de gris comme le jeu
            var mur = Materiau("Mur", new Color(0.12f, 0.12f, 0.13f));
            var vitre = Materiau("Miroir", new Color(0.78f, 0.88f, 0.95f, 0.35f), transparent: true, lisse: 0.95f);
            var pics = Materiau("Pics", new Color(0.85f, 0.85f, 0.85f), lisse: 0.6f);
            var sablier = Materiau("Sablier", new Color(0.92f, 0.9f, 0.85f), emission: new Color(0.25f, 0.24f, 0.2f));
            var cristal = Materiau("Cristal", new Color(0.95f, 0.97f, 1f), lisse: 0.9f, emission: new Color(0.6f, 0.65f, 0.7f));
            var etincelle = Materiau("Etincelle", new Color(1f, 0.98f, 0.9f), emission: new Color(1.5f, 1.4f, 1.2f));
            var pont = Materiau("Pont", new Color(0.5f, 0.5f, 0.5f));
            // Fausse paroi découverte : même couleur que le mur, mais transparente
            var murDecouvert = Materiau("MurDecouvert", new Color(0.12f, 0.12f, 0.13f, 1f), transparent: true);
            var cire = Materiau("Bougie", new Color(0.85f, 0.85f, 0.82f));
            var flamme = Materiau("Flamme", new Color(1f, 0.95f, 0.8f), emission: new Color(2f, 1.7f, 1.1f));

            // Maillages
            var maillagePics = Maillage("Pics", MaillagePics());
            var maillageSablier = Maillage("Sablier", MaillageSablier());
            var maillageCristal = Maillage("Cristal", Octaedre(0.3f, 0.45f, 0.2f));
            var maillageEtincelle = Maillage("Etincelle", Octaedre(0.22f, 0.22f, 0.22f));

            var tuiles = new List<(string nom, GameObject prefab)>
            {
                ("Mur", PrefabBloc("Mur", mur, solide: true)),
                ("FausseParoi", PrefabFausseParoi("FausseParoi", mur, murDecouvert)),
                ("Miroir", PrefabBloc("Miroir", vitre, solide: true)),
                ("PicsHaut", PrefabPics("PicsHaut", maillagePics, pics, 0f)),
                ("PicsBas", PrefabPics("PicsBas", maillagePics, pics, 180f)),
                ("PicsGauche", PrefabPics("PicsGauche", maillagePics, pics, 90f)),
                ("PicsDroite", PrefabPics("PicsDroite", maillagePics, pics, -90f)),
                ("Sablier", PrefabObjet<Sablier>("Sablier", maillageSablier, sablier, 0.5f)),
                ("Cristal", PrefabObjet<Cristal>("Cristal", maillageCristal, cristal, 9 * Px)),
                ("Etincelle", PrefabObjet<Etincelle>("Etincelle", maillageEtincelle, etincelle, 7 * Px)),
                ("Bougie", PrefabBougie(cire, flamme)),
                ("Pont", PrefabPont(pont)),
                ("MurInvisible", PrefabMurInvisible()),
                ("SortieSecrete", PrefabFausseParoi("SortieSecrete", mur, murDecouvert)),
            };

            foreach (var (nom, prefab) in tuiles)
                Tuile(nom, prefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"INYS : {tuiles.Count} tuiles générées dans {DossierTuiles}");
        }

        // ---------- Icônes ----------

        static void ImporterIcones()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { DossierIcones }))
            {
                var chemin = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(chemin) is TextureImporter imp))
                    continue;
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 16;
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }
        }

        // ---------- Prefabs ----------

        // Bloc plein d'une case. Non solide = trigger (fausse paroi, sortie secrète) pour que le jeu
        // puisse savoir qu'on est dedans.
        static GameObject PrefabBloc(string nom, Material mat, bool solide, System.Action<GameObject> finir = null)
        {
            var racine = new GameObject(nom);
            var visuel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visuel.name = "Visuel";
            Object.DestroyImmediate(visuel.GetComponent<Collider>());
            visuel.transform.SetParent(racine.transform, false);
            visuel.transform.localScale = new Vector3(1f, 1f, Profondeur);
            visuel.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (mat.renderQueue >= (int)RenderQueue.Transparent)
                visuel.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var boite = racine.AddComponent<BoxCollider>();
            boite.size = new Vector3(1f, 1f, Profondeur);
            boite.isTrigger = !solide;
            finir?.Invoke(racine);
            return Enregistrer(racine);
        }

        // Pics : posés au bas de la case pour « vers le haut », tournés pour les autres sens.
        // Zone mortelle (trigger) reprise de Godot : 10 × 7 px.
        static GameObject PrefabPics(string nom, Mesh maillage, Material mat, float angle)
        {
            var racine = new GameObject(nom);
            var pivot = new GameObject("Orientation");
            pivot.transform.SetParent(racine.transform, false);
            pivot.transform.localRotation = Quaternion.Euler(0f, 0f, angle);

            var visuel = new GameObject("Visuel");
            visuel.transform.SetParent(pivot.transform, false);
            visuel.AddComponent<MeshFilter>().sharedMesh = maillage;
            visuel.AddComponent<MeshRenderer>().sharedMaterial = mat;

            var zone = pivot.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            zone.size = new Vector3(10 * Px, 7 * Px, Profondeur);
            zone.center = new Vector3(0f, -0.5f + 3.5f * Px, 0f);
            racine.AddComponent<Pics>();
            return Enregistrer(racine);
        }

        // Fausse paroi (et sortie secrète) : un bloc de mur traversable qui s'efface une fois découvert.
        static GameObject PrefabFausseParoi(string nom, Material mat, Material decouvert)
        {
            return PrefabBloc(nom, mat, solide: false, racine =>
            {
                var f = racine.AddComponent<FausseParoi>();
                f.materiauDecouvert = decouvert;
                f.rendu = racine.transform.Find("Visuel").GetComponent<MeshRenderer>();
            });
        }

        // Bougie (point de réapparition) : une chandelle posée au bas de la case, une flamme et une
        // lumière qui s'allument quand le fantôme la touche.
        static GameObject PrefabBougie(Material cire, Material feu)
        {
            var racine = new GameObject("Bougie");
            var chandelle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            chandelle.name = "Visuel";
            Object.DestroyImmediate(chandelle.GetComponent<Collider>());
            chandelle.transform.SetParent(racine.transform, false);
            // 6 × 10 px, posée sur un socle de 2 px (dessin de Godot)
            chandelle.transform.localPosition = new Vector3(0f, -0.5f + 7 * Px, 0f);
            chandelle.transform.localScale = new Vector3(6 * Px, 5 * Px, 6 * Px);
            chandelle.GetComponent<MeshRenderer>().sharedMaterial = cire;

            var socle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            socle.name = "Socle";
            Object.DestroyImmediate(socle.GetComponent<Collider>());
            socle.transform.SetParent(racine.transform, false);
            socle.transform.localPosition = new Vector3(0f, -0.5f + 1 * Px, 0f);
            socle.transform.localScale = new Vector3(10 * Px, 1 * Px, 10 * Px);
            socle.GetComponent<MeshRenderer>().sharedMaterial = cire;

            var flamme = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flamme.name = "Flamme";
            Object.DestroyImmediate(flamme.GetComponent<Collider>());
            flamme.transform.SetParent(racine.transform, false);
            flamme.transform.localPosition = new Vector3(0f, -0.5f + 15 * Px, 0f);
            flamme.transform.localScale = new Vector3(3 * Px, 5 * Px, 3 * Px);
            var rf = flamme.GetComponent<MeshRenderer>();
            rf.sharedMaterial = feu;
            rf.shadowCastingMode = ShadowCastingMode.Off;

            var lg = new GameObject("Lumiere");
            lg.transform.SetParent(racine.transform, false);
            lg.transform.localPosition = new Vector3(0f, -0.5f + 16 * Px, -0.6f);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.9f, 0.75f);
            l.range = 4f;
            l.intensity = 0.3f;
            l.shadows = LightShadows.None;

            var b = racine.AddComponent<Bougie>();
            b.flamme = flamme.transform;
            b.lumiere = l;
            return Enregistrer(racine);
        }

        // Objet à toucher (sablier, cristal, étincelle) : visuel au centre + sphère trigger, et le
        // script qui le fait réagir au fantôme.
        static GameObject PrefabObjet<T>(string nom, Mesh maillage, Material mat, float rayon) where T : Component
        {
            var racine = new GameObject(nom);
            var visuel = new GameObject("Visuel");
            visuel.transform.SetParent(racine.transform, false);
            visuel.AddComponent<MeshFilter>().sharedMesh = maillage;
            visuel.AddComponent<MeshRenderer>().sharedMaterial = mat;

            var zone = racine.AddComponent<SphereCollider>();
            zone.isTrigger = true;
            zone.radius = rayon;
            racine.AddComponent<T>();
            return Enregistrer(racine);
        }

        // Pont : planche de 4 px en haut de la case, traversable par le bas (PontSensUnique).
        static GameObject PrefabPont(Material mat)
        {
            const float epaisseur = 4 * Px;
            var racine = new GameObject("Pont");
            var visuel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visuel.name = "Visuel";
            Object.DestroyImmediate(visuel.GetComponent<Collider>());
            visuel.transform.SetParent(racine.transform, false);
            visuel.transform.localPosition = new Vector3(0f, 0.5f - epaisseur / 2f, 0f);
            visuel.transform.localScale = new Vector3(1f, epaisseur, Profondeur);
            visuel.GetComponent<MeshRenderer>().sharedMaterial = mat;

            var planche = racine.AddComponent<BoxCollider>();
            planche.center = visuel.transform.localPosition;
            planche.size = visuel.transform.localScale;

            // Zone de détection : la case du pont et celle du dessous
            var zone = racine.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            zone.center = new Vector3(0f, -0.5f, 0f);
            zone.size = new Vector3(1f, 2f, Profondeur + 0.2f);

            racine.AddComponent<PontSensUnique>().planche = planche;
            return Enregistrer(racine);
        }

        static GameObject PrefabMurInvisible()
        {
            var racine = new GameObject("MurInvisible");
            racine.AddComponent<BoxCollider>().size = new Vector3(1f, 1f, Profondeur);
            racine.AddComponent<MurInvisible>();
            return Enregistrer(racine);
        }

        static GameObject Enregistrer(GameObject racine)
        {
            var chemin = $"{DossierPrefabs}/{racine.name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(racine, chemin);
            Object.DestroyImmediate(racine);
            return prefab;
        }

        // ---------- Tuiles ----------

        static void Tuile(string nom, GameObject prefab)
        {
            var chemin = $"{DossierTuiles}/{nom}.asset";
            var tuile = AssetDatabase.LoadAssetAtPath<TuilePrefab>(chemin);
            if (tuile == null)
            {
                tuile = ScriptableObject.CreateInstance<TuilePrefab>();
                AssetDatabase.CreateAsset(tuile, chemin);
            }
            tuile.prefab = prefab;
            tuile.icone = AssetDatabase.LoadAssetAtPath<Sprite>($"{DossierIcones}/{nom}.png");
            EditorUtility.SetDirty(tuile);
        }

        // ---------- Matériaux ----------

        static Material Materiau(string nom, Color couleur, bool transparent = false, float lisse = 0.2f, Color? emission = null)
        {
            var chemin = $"{DossierMateriaux}/{nom}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, chemin);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", couleur);
            mat.SetColor("_Color", couleur);
            mat.SetFloat("_Smoothness", lisse);

            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                mat.SetFloat("_Surface", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.One);
                mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
                mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                mat.SetFloat("_DstBlendAlpha", (float)BlendMode.Zero);
                mat.SetFloat("_ZWrite", 1f);
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Geometry;
            }

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- Maillages ----------

        static Mesh Maillage(string nom, Mesh source)
        {
            var chemin = $"{DossierMaillages}/{nom}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
            if (mesh == null)
            {
                source.name = nom;
                AssetDatabase.CreateAsset(source, chemin);
                return source;
            }
            mesh.Clear();
            mesh.vertices = source.vertices;
            mesh.triangles = source.triangles;
            mesh.normals = source.normals;
            mesh.RecalculateBounds();
            Object.DestroyImmediate(source);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        // Deux pyramides côte à côte, base au bas de la case, pointe vers +Y
        static Mesh MaillagePics()
        {
            var faces = new List<Vector3[]>();
            const float largeur = 10 * Px, hauteur = 7 * Px, profondeur = 0.5f;
            float bas = -0.5f;
            float demi = largeur / 4f;
            for (int i = 0; i < 2; i++)
            {
                float cx = -largeur / 2f + demi + i * 2f * demi;
                var pointe = new Vector3(cx, bas + hauteur, 0f);
                var a = new Vector3(cx - demi, bas, -profondeur / 2f);
                var b = new Vector3(cx + demi, bas, -profondeur / 2f);
                var c = new Vector3(cx + demi, bas, profondeur / 2f);
                var d = new Vector3(cx - demi, bas, profondeur / 2f);
                faces.Add(new[] { a, pointe, b });
                faces.Add(new[] { b, pointe, c });
                faces.Add(new[] { c, pointe, d });
                faces.Add(new[] { d, pointe, a });
                faces.Add(new[] { a, b, c });
                faces.Add(new[] { a, c, d });
            }
            return MaillageFacettes(faces);
        }

        // Octaèdre (losange en volume) de demi-tailles rx, ry, rz
        static Mesh Octaedre(float rx, float ry, float rz)
        {
            var haut = new Vector3(0, ry, 0);
            var bas = new Vector3(0, -ry, 0);
            var cotes = new[] { new Vector3(rx, 0, 0), new Vector3(0, 0, rz), new Vector3(-rx, 0, 0), new Vector3(0, 0, -rz) };
            var faces = new List<Vector3[]>();
            for (int i = 0; i < 4; i++)
            {
                var p = cotes[i];
                var q = cotes[(i + 1) % 4];
                faces.Add(new[] { haut, q, p });
                faces.Add(new[] { bas, p, q });
            }
            return MaillageFacettes(faces);
        }

        // Sablier : profil tourné autour de Y (deux cônes pointe contre pointe, avec socles)
        static Mesh MaillageSablier()
        {
            var profil = new[]
            {
                new Vector2(0f, -0.45f), new Vector2(0.32f, -0.45f), new Vector2(0.32f, -0.38f),
                new Vector2(0.26f, -0.36f), new Vector2(0.05f, 0f), new Vector2(0.26f, 0.36f),
                new Vector2(0.32f, 0.38f), new Vector2(0.32f, 0.45f), new Vector2(0f, 0.45f),
            };
            const int segments = 16;
            var faces = new List<Vector3[]>();
            for (int s = 0; s < segments; s++)
            {
                float a0 = s * Mathf.PI * 2f / segments;
                float a1 = (s + 1) * Mathf.PI * 2f / segments;
                for (int i = 0; i < profil.Length - 1; i++)
                {
                    var p0 = Tourner(profil[i], a0);
                    var p1 = Tourner(profil[i + 1], a0);
                    var q0 = Tourner(profil[i], a1);
                    var q1 = Tourner(profil[i + 1], a1);
                    faces.Add(new[] { p0, p1, q1 });
                    faces.Add(new[] { p0, q1, q0 });
                }
            }
            return MaillageFacettes(faces);
        }

        static Vector3 Tourner(Vector2 p, float angle) =>
            new Vector3(p.x * Mathf.Cos(angle), p.y, p.x * Mathf.Sin(angle));

        // Construit un maillage à facettes. Chaque triangle est donné dans le sens horaire vu de
        // l'extérieur (face avant pour Unity).
        static Mesh MaillageFacettes(List<Vector3[]> faces)
        {
            var sommets = new List<Vector3>();
            var tris = new List<int>();
            foreach (var f in faces)
            {
                if (Vector3.Cross(f[1] - f[0], f[2] - f[0]).sqrMagnitude < 1e-10f)
                    continue;  // triangle plat (pointe du profil tourné)
                int i = sommets.Count;
                sommets.AddRange(f);
                tris.AddRange(new[] { i, i + 1, i + 2 });
            }
            var mesh = new Mesh();
            mesh.SetVertices(sommets);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void CreerDossier(string chemin)
        {
            if (AssetDatabase.IsValidFolder(chemin))
                return;
            var parent = Path.GetDirectoryName(chemin).Replace('\\', '/');
            CreerDossier(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(chemin));
        }
    }
}
