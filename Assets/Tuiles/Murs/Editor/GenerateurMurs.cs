// Génère les murs taillés en 3D à partir de murs.png (repris du projet Godot) :
//   - 3 styles (Roche, Pierre taillée, Givre), 16 blocs par style : un par combinaison de voisins
//     (haut, droite, bas, gauche), comme les terrains « Match Sides » de Godot ;
//   - 12 pentes (rangée du bas de murs.png).
// Chaque bloc est la forme de la tuile extrudée sur 1 unité en Z (de -0,5 à +0,5 autour du plan
// de la Tilemap), avec murs.png plaqué sur la face avant. 1 case = 16 px = 1 unité.
// Collisions 3D : une boîte carrée par case pour les murs (les coins arrondis sont visuels),
// un MeshCollider convexe qui suit la pente pour les pentes.
// Une Rule Tile par style choisit le bon bloc selon les voisins ; une Tile par pente.
//
// Menu : INYS > Murs > Générer les murs. On peut relancer : les fichiers existants sont mis à
// jour sur place (les références dans les scènes restent valables).
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace INYS.Tuiles.Murs
{
    public static class GenerateurMurs
    {
        const string Dossier = "Assets/Tuiles/Murs";
        const string CheminTexture = Dossier + "/murs.png";
        const string DossierGeneres = Dossier + "/Generes";
        const int T = 16;
        const int RimW = 2;

        // Même ordre que les rangées de murs.png (tools/make_murs.py côté Godot)
        static readonly (char code, string nom, string fichier)[] Styles =
        {
            ('r', "Roche", "Roche"),
            ('t', "Pierre taillée", "PierreTaillee"),
            ('g', "Givre", "Givre"),
        };

        // Les pentes, en pixels dans une case de 16 px (y vers le bas), même ordre que la rangée
        // des pentes de murs.png et SLOPE_CHARS côté Godot
        static readonly (char code, string nom, Vector2[] forme)[] Pentes =
        {
            ('j', "Raide, sol qui monte à droite", new[] { V(0, 16), V(16, 0), V(16, 16) }),
            ('k', "Raide, sol qui monte à gauche", new[] { V(0, 0), V(16, 16), V(0, 16) }),
            ('u', "Raide, plafond à droite", new[] { V(0, 0), V(16, 0), V(16, 16) }),
            ('n', "Raide, plafond à gauche", new[] { V(0, 0), V(16, 0), V(0, 16) }),
            ('c', "Douce, sol montant à droite (bas)", new[] { V(0, 16), V(16, 8), V(16, 16) }),
            ('d', "Douce, sol montant à droite (haut)", new[] { V(0, 8), V(16, 0), V(16, 16), V(0, 16) }),
            ('f', "Douce, sol montant à gauche (haut)", new[] { V(0, 0), V(16, 8), V(16, 16), V(0, 16) }),
            ('h', "Douce, sol montant à gauche (bas)", new[] { V(0, 8), V(16, 16), V(0, 16) }),
            ('l', "Douce, plafond montant à droite (bas)", new[] { V(0, 0), V(16, 0), V(16, 8) }),
            ('m', "Douce, plafond montant à droite (haut)", new[] { V(0, 0), V(16, 0), V(16, 16), V(0, 8) }),
            ('o', "Douce, plafond montant à gauche (haut)", new[] { V(0, 0), V(16, 0), V(16, 8), V(0, 16) }),
            ('s', "Douce, plafond montant à gauche (bas)", new[] { V(0, 0), V(16, 0), V(0, 8) }),
        };

        static Vector2 V(float x, float y) => new Vector2(x, y);

        // Voisins dans l'ordre des bits du masque : 0 haut, 1 droite, 2 bas, 3 gauche
        static readonly Vector3Int[] Voisins =
        {
            new Vector3Int(0, 1, 0), new Vector3Int(1, 0, 0), new Vector3Int(0, -1, 0), new Vector3Int(-1, 0, 0),
        };

        [MenuItem("INYS/Murs/Générer les murs")]
        public static void Generer()
        {
            var texture = PreparerTexture();
            if (texture == null)
            {
                Debug.LogError("Murs : texture introuvable : " + CheminTexture);
                return;
            }

            CreerDossier(DossierGeneres);
            CreerDossier(DossierGeneres + "/Maillages");
            CreerDossier(DossierGeneres + "/Sprites");
            CreerDossier(DossierGeneres + "/Prefabs");
            CreerDossier(Dossier + "/Pentes");

            var materiau = PreparerMateriau(texture);

            {
                // Les murs : une Rule Tile par style
                for (int rangee = 0; rangee < Styles.Length; rangee++)
                {
                    var style = Styles[rangee];
                    var regles = new List<RuleTile.TilingRule>();
                    Sprite spriteSeul = null;
                    GameObject prefabSeul = null;
                    for (int masque = 0; masque < 16; masque++)
                    {
                        var lie = new bool[4];
                        for (int b = 0; b < 4; b++)
                            lie[b] = (masque & (1 << b)) != 0;
                        var nom = string.Format("{0}_{1:00}", style.fichier, masque);
                        var contour = FormeMur(style.code, !lie[0], !lie[1], !lie[2], !lie[3]);
                        var maillage = Extruder(contour, masque * T, rangee * T, lie, nom);
                        maillage = Enregistrer(maillage, DossierGeneres + "/Maillages/" + nom + ".asset");
                        var sprite = Enregistrer(CreerSprite(texture, masque, rangee, nom),
                            DossierGeneres + "/Sprites/" + nom + ".asset");
                        var prefab = CreerPrefab(nom, maillage, materiau, false,
                            DossierGeneres + "/Prefabs/" + nom + ".prefab");
                        if (masque == 0)
                        {
                            spriteSeul = sprite;
                            prefabSeul = prefab;
                        }

                        var regle = new RuleTile.TilingRule
                        {
                            m_Id = masque,
                            m_Sprites = new[] { sprite },
                            m_GameObject = prefab,
                            m_ColliderType = Tile.ColliderType.None,
                            m_Output = RuleTile.TilingRuleOutput.OutputSprite.Single,
                            m_RuleTransform = RuleTile.TilingRuleOutput.Transform.Fixed,
                            m_NeighborPositions = new List<Vector3Int>(Voisins),
                            m_Neighbors = new List<int>(),
                        };
                        for (int b = 0; b < 4; b++)
                            regle.m_Neighbors.Add(lie[b]
                                ? RuleTile.TilingRuleOutput.Neighbor.This
                                : RuleTile.TilingRuleOutput.Neighbor.NotThis);
                        regles.Add(regle);
                    }

                    var chemin = Dossier + "/" + style.nom + ".asset";
                    var tuile = AssetDatabase.LoadAssetAtPath<RuleTile>(chemin);
                    if (tuile == null)
                    {
                        tuile = ScriptableObject.CreateInstance<RuleTile>();
                        AssetDatabase.CreateAsset(tuile, chemin);
                    }

                    tuile.m_DefaultSprite = spriteSeul;
                    tuile.m_DefaultGameObject = prefabSeul;
                    tuile.m_DefaultColliderType = Tile.ColliderType.None;
                    tuile.m_TilingRules = regles;
                    EditorUtility.SetDirty(tuile);
                }

                // Les pentes : une Tile par pente, posée à la main
                int rangeePentes = Styles.Length;
                for (int i = 0; i < Pentes.Length; i++)
                {
                    var pente = Pentes[i];
                    var nom = "Pente_" + pente.code;
                    var maillage = Extruder(new List<Vector2>(pente.forme), i * T, rangeePentes * T, null, nom);
                    maillage = Enregistrer(maillage, DossierGeneres + "/Maillages/" + nom + ".asset");
                    var sprite = Enregistrer(CreerSprite(texture, i, rangeePentes, nom),
                        DossierGeneres + "/Sprites/" + nom + ".asset");
                    var prefab = CreerPrefab(nom, maillage, materiau, true,
                        DossierGeneres + "/Prefabs/" + nom + ".prefab");

                    var chemin = Dossier + "/Pentes/" + pente.code + " - " + pente.nom + ".asset";
                    var tuile = AssetDatabase.LoadAssetAtPath<Tile>(chemin);
                    if (tuile == null)
                    {
                        tuile = ScriptableObject.CreateInstance<Tile>();
                        AssetDatabase.CreateAsset(tuile, chemin);
                    }

                    tuile.sprite = sprite;
                    tuile.gameObject = prefab;
                    tuile.colliderType = Tile.ColliderType.None;
                    EditorUtility.SetDirty(tuile);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Murs : 3 styles × 16 blocs et 12 pentes générés dans " + Dossier);
        }

        // --- Texture et matériau ---

        static Texture2D PreparerTexture()
        {
            var importeur = AssetImporter.GetAtPath(CheminTexture) as TextureImporter;
            if (importeur == null)
                return null;
            importeur.textureType = TextureImporterType.Default;
            importeur.filterMode = FilterMode.Point;
            importeur.wrapMode = TextureWrapMode.Clamp;
            importeur.mipmapEnabled = false;
            importeur.sRGBTexture = true;
            importeur.alphaIsTransparency = false; // les couleurs sous les pixels transparents sont voulues
            importeur.npotScale = TextureImporterNPOTScale.None;
            importeur.textureCompression = TextureImporterCompression.Uncompressed;
            importeur.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(CheminTexture);
        }

        static Material PreparerMateriau(Texture2D texture)
        {
            var chemin = DossierGeneres + "/Murs.mat";
            var materiau = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (materiau == null)
            {
                materiau = new Material(shader);
                AssetDatabase.CreateAsset(materiau, chemin);
            }
            else if (shader != null)
            {
                materiau.shader = shader;
            }

            materiau.SetTexture("_BaseMap", texture);
            materiau.SetTexture("_MainTex", texture);
            materiau.SetColor("_BaseColor", Color.white);
            materiau.SetFloat("_Smoothness", 0.1f);
            materiau.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(materiau);
            return materiau;
        }

        static Sprite CreerSprite(Texture2D texture, int colonne, int rangee, string nom)
        {
            // Rangée 0 = haut de l'image ; les rects de sprite partent du bas
            var rect = new Rect(colonne * T, texture.height - (rangee + 1) * T, T, T);
            var sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), T, 0, SpriteMeshType.FullRect);
            sprite.name = nom;
            return sprite;
        }

        // --- Formes (portage de tools/make_murs.py) ---

        // Contour d'un mur en pixels (y vers le bas). haut/droite/bas/gauche : côté exposé (pas de
        // voisin du même style). Seuls les coins saillants sont arrondis (r, g) ou biseautés (t).
        static List<Vector2> FormeMur(char style, bool haut, bool droite, bool bas, bool gauche)
        {
            float rayon = style == 't' ? 4f : 5f;
            bool biseau = style == 't';
            var coins = new[] { haut && gauche, haut && droite, bas && droite, bas && gauche };
            return Forme(0, 0, T, T, coins, rayon, biseau);
        }

        static List<Vector2> Forme(float x0, float y0, float x1, float y1, bool[] coins, float rayon, bool biseau)
        {
            var pts = new List<Vector2>();
            var centres = new[] { V(x0, y0), V(x1, y0), V(x1, y1), V(x0, y1) };
            var dedans = new[] { V(1, 1), V(-1, 1), V(-1, -1), V(1, -1) };
            for (int i = 0; i < 4; i++)
            {
                var c = centres[i];
                if (!coins[i] || rayon <= 0)
                {
                    pts.Add(c);
                    continue;
                }

                var o = c + Vector2.Scale(dedans[i], V(rayon, rayon));
                int pas = biseau ? 1 : 4;
                for (int k = 0; k <= pas; k++)
                {
                    float a = Mathf.PI + i * Mathf.PI / 2 + Mathf.PI / 2 * k / pas;
                    pts.Add(o + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rayon);
                }
            }

            return pts;
        }

        // --- Maillage ---

        // contour : en pixels dans la case (y vers le bas). atlasX/atlasY : coin haut-gauche de la
        // case dans murs.png. lie : côtés collés à un voisin du même style (pas de face latérale :
        // elle serait cachée) ; null pour tout garder.
        static Mesh Extruder(List<Vector2> contour, int atlasX, int atlasY, bool[] lie, string nom)
        {
            // Passage en unités locales : centre de la case en (0, 0), y vers le haut
            var p = new List<Vector2>();
            foreach (var c in contour)
            {
                var q = new Vector2(c.x / T - 0.5f, 0.5f - c.y / T);
                if (p.Count == 0 || (p[p.Count - 1] - q).sqrMagnitude > 1e-8f)
                    p.Add(q);
            }

            if (p.Count > 1 && (p[0] - p[p.Count - 1]).sqrMagnitude < 1e-8f)
                p.RemoveAt(p.Count - 1);

            // Sens trigonométrique (y vers le haut)
            float aire = 0;
            for (int i = 0; i < p.Count; i++)
            {
                var a = p[i];
                var b = p[(i + 1) % p.Count];
                aire += a.x * b.y - b.x * a.y;
            }

            if (aire < 0)
                p.Reverse();

            const float zAvant = -0.5f;
            const float zArriere = 0.5f;
            int n = p.Count;
            var sommets = new List<Vector3>();
            var normales = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            var centre = Vector2.zero;
            foreach (var q in p)
                centre += q;
            centre /= n;

            // Faces avant (vers la caméra, -Z) et arrière (+Z)
            for (int face = 0; face < 2; face++)
            {
                float z = face == 0 ? zAvant : zArriere;
                var normale = face == 0 ? Vector3.back : Vector3.forward;
                int debut = sommets.Count;
                sommets.Add(new Vector3(centre.x, centre.y, z));
                normales.Add(normale);
                uvs.Add(UvAtlas(centre, atlasX, atlasY));
                foreach (var q in p)
                {
                    sommets.Add(new Vector3(q.x, q.y, z));
                    normales.Add(normale);
                    uvs.Add(UvAtlas(q, atlasX, atlasY));
                }

                for (int i = 0; i < n; i++)
                {
                    int a = debut + 1 + i;
                    int b = debut + 1 + (i + 1) % n;
                    if (face == 0)
                        triangles.AddRange(new[] { debut, b, a });
                    else
                        triangles.AddRange(new[] { debut, a, b });
                }
            }

            // Normales des arêtes (vers l'extérieur) et lissage des arrondis
            var normaleArete = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                var d = p[(i + 1) % n] - p[i];
                normaleArete[i] = new Vector2(d.y, -d.x).normalized;
            }

            // Faces latérales
            for (int i = 0; i < n; i++)
            {
                var a = p[i];
                var b = p[(i + 1) % n];
                if (lie != null && AreteCachee(a, b, lie))
                    continue;

                var na = NormaleSommet(normaleArete, i, true);
                var nb = NormaleSommet(normaleArete, (i + 1) % n, false);
                // La couleur du bord : le pixel juste à l'intérieur du contour
                var uvA = UvAtlas(a - (Vector2)normaleArete[i] * (0.6f / T), atlasX, atlasY);
                var uvB = UvAtlas(b - (Vector2)normaleArete[i] * (0.6f / T), atlasX, atlasY);
                int debut = sommets.Count;
                sommets.Add(new Vector3(a.x, a.y, zAvant));
                sommets.Add(new Vector3(b.x, b.y, zAvant));
                sommets.Add(new Vector3(b.x, b.y, zArriere));
                sommets.Add(new Vector3(a.x, a.y, zArriere));
                normales.Add(na);
                normales.Add(nb);
                normales.Add(nb);
                normales.Add(na);
                uvs.Add(uvA);
                uvs.Add(uvB);
                uvs.Add(uvB);
                uvs.Add(uvA);
                triangles.AddRange(new[] { debut, debut + 1, debut + 2, debut, debut + 2, debut + 3 });
            }

            var maillage = new Mesh { name = nom };
            maillage.SetVertices(sommets);
            maillage.SetNormals(normales);
            maillage.SetUVs(0, uvs);
            maillage.SetTriangles(triangles, 0);
            maillage.RecalculateBounds();
            maillage.RecalculateTangents();
            return maillage;
        }

        // Normale d'un sommet pour l'arête i : lissée si l'angle avec l'arête voisine est faible
        // (arrondi), franche sinon (angle droit, biseau, pente).
        static Vector3 NormaleSommet(Vector2[] normaleArete, int sommet, bool debutArete)
        {
            int n = normaleArete.Length;
            int arete = debutArete ? sommet : (sommet - 1 + n) % n;
            int voisine = debutArete ? (sommet - 1 + n) % n : sommet;
            var na = normaleArete[arete];
            var nv = normaleArete[voisine];
            if (Vector2.Angle(na, nv) < 30f)
                na = (na + nv).normalized;
            return new Vector3(na.x, na.y, 0);
        }

        // Une arête posée sur un côté collé à un voisin du même style
        static bool AreteCachee(Vector2 a, Vector2 b, bool[] lie)
        {
            const float e = 1e-4f;
            if (lie[0] && Mathf.Abs(a.y - 0.5f) < e && Mathf.Abs(b.y - 0.5f) < e) return true;
            if (lie[1] && Mathf.Abs(a.x - 0.5f) < e && Mathf.Abs(b.x - 0.5f) < e) return true;
            if (lie[2] && Mathf.Abs(a.y + 0.5f) < e && Mathf.Abs(b.y + 0.5f) < e) return true;
            if (lie[3] && Mathf.Abs(a.x + 0.5f) < e && Mathf.Abs(b.x + 0.5f) < e) return true;
            return false;
        }

        // Point local (centre de case en 0, y vers le haut) -> UV dans murs.png
        static Vector2 UvAtlas(Vector2 q, int atlasX, int atlasY)
        {
            const int largeur = 16 * T;
            int hauteur = (Styles.Length + 1) * T;
            float px = Mathf.Clamp((q.x + 0.5f) * T, 0.5f, T - 0.5f);
            float py = Mathf.Clamp((0.5f - q.y) * T, 0.5f, T - 0.5f);
            return new Vector2((atlasX + px) / largeur, 1f - (atlasY + py) / hauteur);
        }

        // --- Prefabs et fichiers ---

        static GameObject CreerPrefab(string nom, Mesh maillage, Material materiau, bool pente, string chemin)
        {
            var go = new GameObject(nom);
            try
            {
                go.AddComponent<MeshFilter>().sharedMesh = maillage;
                go.AddComponent<MeshRenderer>().sharedMaterial = materiau;
                if (pente)
                {
                    var mc = go.AddComponent<MeshCollider>();
                    mc.sharedMesh = maillage;
                    mc.convex = true;
                }
                else
                {
                    var bc = go.AddComponent<BoxCollider>();
                    bc.center = Vector3.zero;
                    bc.size = Vector3.one;
                }

                return PrefabUtility.SaveAsPrefabAsset(go, chemin);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        // Crée le fichier, ou recopie dans le fichier existant pour garder ses références
        static TObjet Enregistrer<TObjet>(TObjet objet, string chemin) where TObjet : Object
        {
            var existant = AssetDatabase.LoadAssetAtPath<TObjet>(chemin);
            if (existant == null)
            {
                AssetDatabase.CreateAsset(objet, chemin);
                return objet;
            }

            var nom = existant.name;
            EditorUtility.CopySerialized(objet, existant);
            existant.name = nom;
            EditorUtility.SetDirty(existant);
            Object.DestroyImmediate(objet);
            return existant;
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
