using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace INYS.Elements.Edition
{
    /// <summary>
    /// Crée les prefabs des éléments de niveau dans Assets/Elements/Prefabs, avec des blocs 3D
    /// simples en attendant les vrais modèles. Menu : INYS > Éléments > Générer les prefabs.
    /// On peut relancer : les prefabs sont remplacés (leurs instances dans les niveaux restent
    /// liées) et les matériaux déjà créés sont gardés tels quels.
    /// </summary>
    public static class GenerateurElements
    {
        const string Racine = "Assets/Elements";
        const string DossierPrefabs = Racine + "/Prefabs";
        const string DossierMateriaux = Racine + "/Materiaux";
        const float Px = 1f / 16f; // un pixel Godot, en cases

        [MenuItem("INYS/Éléments/Générer les prefabs")]
        public static void Generer()
        {
            if (!AssetDatabase.IsValidFolder(Racine)) AssetDatabase.CreateFolder("Assets", "Elements");
            if (!AssetDatabase.IsValidFolder(DossierPrefabs)) AssetDatabase.CreateFolder(Racine, "Prefabs");
            if (!AssetDatabase.IsValidFolder(DossierMateriaux)) AssetDatabase.CreateFolder(Racine, "Materiaux");

            if (AssetDatabase.FindAssets("t:Prefab", new[] { DossierPrefabs }).Length > 0
                && !EditorUtility.DisplayDialog("Éléments de niveau",
                    "Des prefabs d'éléments existent déjà. Les remplacer ? Leurs instances dans les niveaux restent liées et gardent leurs réglages.",
                    "Remplacer", "Annuler"))
                return;

            BlocCarillon();
            BlocLumiereOmbre();
            BlocRythme();
            Cle();
            Maree();
            Oeil();
            Ombres();
            PierreFissuree();
            Plateforme();
            Porte();
            Ressort();
            Sortie();
            Vent();
            ZeroGravite();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Éléments] 14 prefabs générés dans " + DossierPrefabs);
            EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<Object>(DossierPrefabs));
        }

        // ---------------------------------------------------------------- éléments

        static void BlocCarillon()
        {
            var go = Nouveau("Bloc Carillon");
            Cube(go.transform, "Visuel", Opaque("Carillon", 0.7f));
            go.AddComponent<BoxCollider>();
            var e = go.AddComponent<INYS.Elements.BlocCarillon>();
            e.materiauPlein = Opaque("Carillon", 0.7f);
            e.materiauPleinVariante = Opaque("Carillon Retourne", 0.55f);
            e.materiauAbsent = Absent();
            Enregistrer(go, e);
        }

        static void BlocLumiereOmbre()
        {
            var go = Nouveau("Bloc Lumiere Ombre");
            Cube(go.transform, "Visuel", Opaque("Lumiere", 0.85f));
            go.AddComponent<BoxCollider>();
            var e = go.AddComponent<INYS.Elements.BlocLumiereOmbre>();
            e.materiauPlein = Opaque("Lumiere", 0.85f);
            e.materiauPleinVariante = Opaque("Ombre", 0.12f);
            e.materiauAbsent = Absent();
            Enregistrer(go, e);
        }

        static void BlocRythme()
        {
            var go = Nouveau("Bloc Rythme");
            Cube(go.transform, "Visuel", Opaque("Rythme Premier Temps", 0.75f));
            go.AddComponent<BoxCollider>();
            var e = go.AddComponent<INYS.Elements.BlocRythme>();
            e.materiauPlein = Opaque("Rythme Premier Temps", 0.75f);
            e.materiauPleinVariante = Opaque("Rythme Second Temps", 0.4f);
            e.materiauAbsent = Absent();
            Enregistrer(go, e);
        }

        static void Cle()
        {
            var go = Nouveau("Cle");
            Material m = Lumineux("Cle", new Color(1.6f, 1.6f, 1.6f));
            var visuel = Vide(go.transform, "Visuel", new Vector3(0.5f, 0.5f, 0f));
            var anneau = Primitive(PrimitiveType.Sphere, visuel, "Anneau", m);
            anneau.localPosition = new Vector3(-0.19f, 0f, 0f);
            anneau.localScale = Vector3.one * 0.32f;
            var tige = Primitive(PrimitiveType.Cube, visuel, "Tige", m);
            tige.localPosition = new Vector3(0.13f, 0f, 0f);
            tige.localScale = new Vector3(0.4f, 0.09f, 0.09f);
            var dent = Primitive(PrimitiveType.Cube, visuel, "Dent", m);
            dent.localPosition = new Vector3(0.27f, -0.08f, 0f);
            dent.localScale = new Vector3(0.09f, 0.16f, 0.09f);
            var zone = go.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            Enregistrer(go, go.AddComponent<INYS.Elements.Cle>());
        }

        static void Maree()
        {
            var go = Nouveau("Maree");
            var t = Cube(go.transform, "Tenebres", Lumineux("Tenebres", new Color(0.01f, 0.01f, 0.015f)));
            t.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Enregistrer(go, go.AddComponent<INYS.Elements.Maree>());
        }

        static void Oeil()
        {
            var go = Nouveau("Oeil");
            var globe = Primitive(PrimitiveType.Sphere, go.transform, "Globe", Lumineux("Oeil Globe", new Color(0.06f, 0.06f, 0.06f)));
            globe.localPosition = new Vector3(0.5f, 0.5f, 0f);
            globe.localScale = Vector3.one * 0.875f;
            var pupille = Primitive(PrimitiveType.Sphere, go.transform, "Pupille", Lumineux("Oeil Pupille", new Color(1.5f, 1.5f, 1.5f)));
            pupille.localPosition = new Vector3(0.5f, 0.5f, -0.38f);
            pupille.localScale = new Vector3(0.25f, 0.25f, 0.1f);
            Enregistrer(go, go.AddComponent<INYS.Elements.Oeil>());
        }

        static void Ombres()
        {
            var go = Nouveau("Ombres");
            Enregistrer(go, go.AddComponent<INYS.Elements.Ombres>());
        }

        static void PierreFissuree()
        {
            var go = Nouveau("Pierre Fissuree");
            Cube(go.transform, "Visuel", Opaque("Pierre Fissuree", 0.45f));
            go.AddComponent<BoxCollider>();
            var e = go.AddComponent<INYS.Elements.PierreFissuree>();
            e.materiauPlein = Opaque("Pierre Fissuree", 0.45f);
            e.materiauAbsent = Absent();
            Enregistrer(go, e);
        }

        static void Plateforme()
        {
            var go = Nouveau("Plateforme");
            var corps = Vide(go.transform, "Corps", Vector3.zero);
            var rb = corps.gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            corps.gameObject.AddComponent<BoxCollider>();
            Cube(corps, "Visuel", Opaque("Plateforme", 0.6f));

            var trace = Vide(go.transform, "Trace", Vector3.zero);
            var ligne = trace.gameObject.AddComponent<LineRenderer>();
            ligne.sharedMaterial = MateriauTrace();
            ligne.textureMode = LineTextureMode.Tile;
            ligne.widthMultiplier = 2f * Px;
            ligne.shadowCastingMode = ShadowCastingMode.Off;
            ligne.receiveShadows = false;
            ligne.useWorldSpace = false;
            Enregistrer(go, go.AddComponent<INYS.Elements.Plateforme>());
        }

        static void Porte()
        {
            var go = Nouveau("Porte");
            Cube(go.transform, "Visuel", Opaque("Porte", 0.35f));
            go.AddComponent<BoxCollider>();
            Enregistrer(go, go.AddComponent<INYS.Elements.Porte>());
        }

        static void Ressort()
        {
            var go = Nouveau("Ressort");
            Bloc(go.transform, "Socle", new Rect(Px, 0f, 14f * Px, 2f * Px), 0.6f, Opaque("Ressort Socle", 0.5f));
            Bloc(go.transform, "Spirale", new Rect(5f * Px, 2f * Px, 6f * Px, 4f * Px), 0.3f, Opaque("Ressort Spirale", 0.75f));
            Bloc(go.transform, "Plateau", new Rect(Px, 6f * Px, 14f * Px, 2f * Px), 0.6f, Opaque("Ressort Plateau", 0.95f));
            var zone = go.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            Enregistrer(go, go.AddComponent<INYS.Elements.Ressort>());
        }

        static void Sortie()
        {
            var go = Nouveau("Sortie");
            var halo = Cube(go.transform, "Halo", Transparent("Sortie Halo", new Color(1f, 1f, 1f, 0.3f)));
            halo.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var lueur = Cube(go.transform, "Lueur", Lumineux("Sortie Lueur", new Color(3f, 3f, 3f)));
            lueur.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var lumiere = Vide(go.transform, "Lumiere", Vector3.zero).gameObject.AddComponent<Light>();
            lumiere.type = LightType.Point;
            lumiere.color = Color.white;
            lumiere.range = 4f;
            lumiere.intensity = 2f;
            var zone = go.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            Enregistrer(go, go.AddComponent<INYS.Elements.Sortie>());
        }

        static void Vent()
        {
            var go = Nouveau("Vent");
            var v = Cube(go.transform, "Visuel", Transparent("Vent", new Color(0.7f, 0.85f, 1f, 0.08f)));
            v.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var zone = go.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            Enregistrer(go, go.AddComponent<INYS.Elements.Vent>());
        }

        static void ZeroGravite()
        {
            var go = Nouveau("Zero Gravite");
            var v = Cube(go.transform, "Visuel", Transparent("Zero Gravite", new Color(1f, 1f, 1f, 0.05f)));
            v.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var zone = go.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            Enregistrer(go, go.AddComponent<INYS.Elements.ZeroGravite>());
        }

        // ---------------------------------------------------------------- outils

        static GameObject Nouveau(string nom) => new GameObject(nom);

        static void Enregistrer(GameObject go, INYS.Elements.ElementNiveau element)
        {
            element.Rafraichir();
            PrefabUtility.SaveAsPrefabAsset(go, $"{DossierPrefabs}/{go.name}.prefab");
            Object.DestroyImmediate(go);
        }

        static Transform Vide(Transform parent, string nom, Vector3 position)
        {
            var t = new GameObject(nom).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            return t;
        }

        /// <summary>Primitive sans sa collision (les collisions sont réglées sur la racine de l'élément).</summary>
        static Transform Primitive(PrimitiveType type, Transform parent, string nom, Material m)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = nom;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static Transform Cube(Transform parent, string nom, Material m) => Primitive(PrimitiveType.Cube, parent, nom, m);

        static void Bloc(Transform parent, string nom, Rect r, float profondeur, Material m)
        {
            var t = Cube(parent, nom, m);
            t.localPosition = new Vector3(r.center.x, r.center.y, 0f);
            t.localScale = new Vector3(r.width, r.height, profondeur);
        }

        // ---------------------------------------------------------------- matériaux

        static Material Charger(string nom, out string chemin)
        {
            chemin = $"{DossierMateriaux}/{nom}.mat";
            return AssetDatabase.LoadAssetAtPath<Material>(chemin);
        }

        /// <summary>Bloc éclairé (URP Lit), en niveau de gris.</summary>
        static Material Opaque(string nom, float gris)
        {
            var m = Charger(nom, out string chemin);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nom };
            m.SetColor("_BaseColor", new Color(gris, gris, gris));
            m.SetFloat("_Smoothness", 0.1f);
            m.SetFloat("_Metallic", 0f);
            AssetDatabase.CreateAsset(m, chemin);
            return m;
        }

        /// <summary>Non éclairé (URP Unlit) ; une couleur au-dessus de 1 brille avec le bloom.</summary>
        static Material Lumineux(string nom, Color couleur)
        {
            var m = Charger(nom, out string chemin);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = nom };
            m.SetColor("_BaseColor", couleur);
            AssetDatabase.CreateAsset(m, chemin);
            return m;
        }

        /// <summary>Non éclairé et transparent (zones, blocs absents).</summary>
        static Material Transparent(string nom, Color couleur, Texture2D texture = null)
        {
            var m = Charger(nom, out string chemin);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = nom };
            m.SetColor("_BaseColor", couleur);
            if (texture != null)
            {
                m.SetTexture("_BaseMap", texture);
                m.SetTextureScale("_BaseMap", new Vector2(4f, 1f)); // 4 points par case, comme dans Godot
            }
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            AssetDatabase.CreateAsset(m, chemin);
            return m;
        }

        /// <summary>Bloc absent : presque invisible, comme le pointillé de Godot.</summary>
        static Material Absent() => Transparent("Absent", new Color(0.7f, 0.7f, 0.7f, 0.12f));

        /// <summary>Ligne de points de la trace des plateformes.</summary>
        static Material MateriauTrace() => Transparent("Trace", new Color(1f, 1f, 1f, 0.35f), TexturePointillee());

        static Texture2D TexturePointillee()
        {
            string chemin = $"{DossierMateriaux}/Pointilles.png";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
            if (tex != null) return tex;

            // Un point blanc puis un vide, répétés le long de la ligne
            var t = new Texture2D(8, 1, TextureFormat.RGBA32, false);
            for (int x = 0; x < 8; x++) t.SetPixel(x, 0, new Color(1f, 1f, 1f, x < 4 ? 1f : 0f));
            File.WriteAllBytes(chemin, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(chemin);
            var import = (TextureImporter)AssetImporter.GetAtPath(chemin);
            import.wrapMode = TextureWrapMode.Repeat;
            import.filterMode = FilterMode.Point;
            import.alphaIsTransparency = true;
            import.mipmapEnabled = false;
            import.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
        }
    }
}
