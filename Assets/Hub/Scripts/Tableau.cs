using System.Collections;
using System.Collections.Generic;
using TMPro;
using INYS.Joueur;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace INYS.Hub
{
    /// <summary>
    /// Tableau du hub : une toile encadrée qui mène à un chapitre. Devant lui, Interagir fait
    /// sauter le fantôme dans la toile, qui ondule comme de l'eau, puis charge la scène du
    /// chapitre. Verrouillé, il reste sombre et dit ce qui manque.
    /// Le point du tableau est posé au sol, au centre, contre le mur du fond.
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public class Tableau : MonoBehaviour
    {
        public static readonly List<Tableau> Tous = new List<Tableau>();

        [Tooltip("Liste des chapitres (ordre et déblocage).")]
        public ListeChapitres liste;
        [Tooltip("Chapitre dans lequel ce tableau fait entrer."), ChoixChapitre]
        public string chapitre;

        [Header("Forme")]
        public Vector2 taille = new Vector2(3f, 4f);
        [Tooltip("Hauteur du bas de la toile au-dessus du sol.")]
        public float hauteur = 1f;
        public float epaisseurCadre = 0.22f;
        [Tooltip("Largeur de la zone, devant le tableau, où l'on peut interagir.")]
        public float largeurZone = 2.4f;

        [Header("Rendu")]
        public Material materiauCadre;
        [Tooltip("Matériau non éclairé : l'image et la teinte du chapitre y sont posées.")]
        public Material materiauToile;
        public TMP_FontAsset police;
        [Tooltip("Teinte du cadre quand le chapitre est terminé.")]
        public Color cadreTermine = new Color(1f, 0.82f, 0.55f);
        [Range(0f, 1f)] public float luminositeVerrouille = 0.15f;

        [Header("Ondulation de la toile")]
        [Range(0f, 0.05f)] public float ondeRepos = 0.012f;
        [Range(0f, 0.3f)] public float ondeEntree = 0.14f;
        public float vitesseOnde = 2.6f;

        const int Colonnes = 18, Lignes = 24;
        const float ZToile = -0.1f;
        const float ProfondeurCadre = 0.26f;

        Transform toile, cadre;
        TextMeshPro titre, invite;
        Mesh mesh;
        Vector3[] repos, sommets;
        readonly List<Vector4> ondes = new List<Vector4>(); // x, y (local toile), départ, force
        MaterialPropertyBlock mpb;
        bool animation;
        float alphaInvite;

        public Chapitre Donnees => liste != null ? liste.Trouver(chapitre) : null;
        public bool Debloque => liste != null && liste.EstDebloque(Donnees);
        public bool Visible
        {
            get
            {
                Chapitre c = Donnees;
                return c != null && (!c.cacheTantQueVerrouille || liste.EstDebloque(c));
            }
        }

        /// <summary>Centre de la toile, dans le monde.</summary>
        public Vector3 CentreToile => transform.TransformPoint(new Vector3(0f, hauteur + taille.y * 0.5f, ZToile));

        /// <summary>Zone devant le tableau où l'on peut interagir (X/Y, monde).</summary>
        public Rect Zone
        {
            get
            {
                Vector3 p = transform.position;
                return new Rect(p.x - largeurZone * 0.5f, p.y - 0.25f, largeurZone, hauteur + taille.y + 0.25f);
            }
        }

        /// <summary>Le tableau visible devant lequel se trouve cette boîte (le plus proche), sinon null.</summary>
        public static Tableau Devant(Rect boite)
        {
            Tableau meilleur = null;
            float ecart = float.MaxValue;
            foreach (Tableau t in Tous)
            {
                if (!t.Visible || !t.Zone.Overlaps(boite)) continue;
                float e = Mathf.Abs(t.transform.position.x - boite.center.x);
                if (e < ecart) { ecart = e; meilleur = t; }
            }
            return meilleur;
        }

        void OnEnable()
        {
            if (!Tous.Contains(this)) Tous.Add(this);
            Rafraichir();
        }

        void OnDisable() => Tous.Remove(this);

        void OnDestroy()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            EditorApplication.delayCall += () => { if (this != null) Rafraichir(); };
        }
#endif

        /// <summary>Crée les morceaux qui manquent et remet tout d'accord avec les réglages.</summary>
        public void Rafraichir()
        {
            Construire();
            Disposer();
            Colorer();
        }

        // ------------------------------------------------------------ construction

        void Construire()
        {
            toile = transform.Find("Toile");
            if (toile == null)
            {
                var go = new GameObject("Toile");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>();
                go.AddComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                toile = go.transform;
            }

            cadre = transform.Find("Cadre");
            if (cadre == null)
            {
                cadre = new GameObject("Cadre").transform;
                cadre.SetParent(transform, false);
                foreach (string nom in new[] { "Haut", "Bas", "Gauche", "Droite" })
                {
                    GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    b.name = nom;
                    Detruire(b.GetComponent<Collider>());
                    b.transform.SetParent(cadre, false);
                }
            }

            titre = Texte("Titre");
            invite = Texte("Invite");

            if (mesh == null)
            {
                mesh = new Mesh { name = "Toile (générée)", hideFlags = HideFlags.DontSave };
                mesh.MarkDynamic();
            }
            toile.GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        TextMeshPro Texte(string nom)
        {
            Transform t = transform.Find(nom);
            if (t == null)
            {
                var go = new GameObject(nom);
                go.transform.SetParent(transform, false);
                var tmp = go.AddComponent<TextMeshPro>();
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 0.1f;
                tmp.fontSizeMax = 50f;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                t = go.transform;
            }
            return t.GetComponent<TextMeshPro>();
        }

        void Disposer()
        {
            float w = taille.x, h = taille.y, e = epaisseurCadre;
            float bas = hauteur, milieu = hauteur + h * 0.5f, z = ZToile - ProfondeurCadre * 0.5f + 0.05f;

            toile.localPosition = new Vector3(0f, milieu, ZToile);
            toile.localRotation = Quaternion.identity;
            toile.localScale = Vector3.one;
            var mr = toile.GetComponent<MeshRenderer>();
            if (materiauToile != null) mr.sharedMaterial = materiauToile;
            ConstruireToile(w, h);

            Barre("Haut", new Vector3(0f, bas + h + e * 0.5f, z), new Vector3(w + 2f * e, e, ProfondeurCadre));
            Barre("Bas", new Vector3(0f, bas - e * 0.5f, z), new Vector3(w + 2f * e, e, ProfondeurCadre));
            Barre("Gauche", new Vector3(-(w + e) * 0.5f, milieu, z), new Vector3(e, h, ProfondeurCadre));
            Barre("Droite", new Vector3((w + e) * 0.5f, milieu, z), new Vector3(e, h, ProfondeurCadre));

            Chapitre c = Donnees;
            if (police != null) { titre.font = police; invite.font = police; }
            titre.text = c != null ? c.titre : "(aucun chapitre)";
            titre.rectTransform.sizeDelta = new Vector2(w + 2f, 0.42f);
            titre.transform.localPosition = new Vector3(0f, bas - e - 0.4f, ZToile - 0.2f);
            invite.rectTransform.sizeDelta = new Vector2(w + 4f, 0.34f);
            invite.transform.localPosition = new Vector3(0f, bas + h + e + 0.45f, ZToile - 0.2f);
            if (!Application.isPlaying) invite.text = "";
        }

        void Barre(string nom, Vector3 position, Vector3 echelle)
        {
            Transform b = cadre.Find(nom);
            if (b == null) return;
            b.localPosition = position;
            b.localRotation = Quaternion.identity;
            b.localScale = echelle;
            var mr = b.GetComponent<MeshRenderer>();
            if (materiauCadre != null) mr.sharedMaterial = materiauCadre;
        }

        void ConstruireToile(float w, float h)
        {
            int n = (Colonnes + 1) * (Lignes + 1);
            repos = new Vector3[n];
            sommets = new Vector3[n];
            var uv = new Vector2[n];
            var normales = new Vector3[n];
            for (int j = 0, k = 0; j <= Lignes; j++)
            for (int i = 0; i <= Colonnes; i++, k++)
            {
                float u = i / (float)Colonnes, v = j / (float)Lignes;
                repos[k] = new Vector3((u - 0.5f) * w, (v - 0.5f) * h, 0f);
                sommets[k] = repos[k];
                uv[k] = new Vector2(u, v);
                normales[k] = Vector3.back;
            }
            var tris = new int[Colonnes * Lignes * 6];
            for (int j = 0, t = 0; j < Lignes; j++)
            for (int i = 0; i < Colonnes; i++)
            {
                int a = j * (Colonnes + 1) + i, b = a + 1, c = a + Colonnes + 1, d = c + 1;
                // sens horaire vu de face (depuis -Z)
                tris[t++] = a; tris[t++] = c; tris[t++] = b;
                tris[t++] = b; tris[t++] = c; tris[t++] = d;
            }
            mesh.Clear();
            mesh.vertices = sommets;
            mesh.uv = uv;
            mesh.normals = normales;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
        }

        // ------------------------------------------------------------ jeu

        void Update()
        {
            if (toile == null || mesh == null) return;
            Colorer();
            if (!Application.isPlaying) return;
            Onduler(Time.time);
            Inviter(Time.deltaTime);
        }

        void Colorer()
        {
            Chapitre c = Donnees;
            bool visible = c != null && (!c.cacheTantQueVerrouille || liste.EstDebloque(c));
            bool ouvert = liste != null && liste.EstDebloque(c);
            bool fini = c != null && Progression.EstTermine(c.id);

            if (toile.gameObject.activeSelf != visible)
            {
                toile.gameObject.SetActive(visible);
                cadre.gameObject.SetActive(visible);
                titre.gameObject.SetActive(visible);
                invite.gameObject.SetActive(visible);
            }
            if (!visible) return;

            mpb ??= new MaterialPropertyBlock();
            Color teinte = c != null ? c.teinte : Color.gray;
            if (!ouvert) teinte = Color.Lerp(Color.black, teinte, luminositeVerrouille);
            teinte.a = 1f;
            Texture image = c != null && c.image != null ? c.image : Texture2D.whiteTexture;
            mpb.Clear();
            mpb.SetTexture("_BaseMap", image);
            mpb.SetColor("_BaseColor", teinte);
            toile.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);

            mpb.Clear();
            if (fini) mpb.SetColor("_BaseColor", cadreTermine);
            foreach (MeshRenderer r in cadre.GetComponentsInChildren<MeshRenderer>())
                r.SetPropertyBlock(mpb);

            titre.color = ouvert ? new Color(0.92f, 0.9f, 0.85f) : new Color(0.45f, 0.45f, 0.5f);
        }

        void Onduler(float t)
        {
            float demiW = taille.x * 0.5f, demiH = taille.y * 0.5f;
            for (int i = 0; i < repos.Length; i++)
            {
                Vector3 b = repos[i];
                float z = ondeRepos * Mathf.Sin(b.x * 2.7f + t * 1.3f) * Mathf.Sin(b.y * 2.1f + t * 0.9f);
                foreach (Vector4 o in ondes)
                {
                    float age = t - o.z;
                    if (age < 0f) continue;
                    float r = Mathf.Sqrt((b.x - o.x) * (b.x - o.x) + (b.y - o.y) * (b.y - o.y));
                    float d = r - age * vitesseOnde;
                    z += o.w * Mathf.Exp(-age * 1.2f) * Mathf.Exp(-d * d * 3f) * Mathf.Cos(d * 7f);
                }
                // Les bords restent tenus par le cadre
                float bord = Mathf.Min(1f - Mathf.Abs(b.x) / demiW, 1f - Mathf.Abs(b.y) / demiH);
                sommets[i] = new Vector3(b.x, b.y, z * Mathf.Clamp01(bord * 6f));
            }
            mesh.vertices = sommets;
            mesh.RecalculateBounds();
            ondes.RemoveAll(o => t - o.z > 4f);
        }

        /// <summary>Lance une onde depuis ce point du monde.</summary>
        public void Onde(Vector3 monde, float force)
        {
            if (toile == null) return;
            Vector3 l = toile.InverseTransformPoint(monde);
            ondes.Add(new Vector4(l.x, l.y, Time.time, force));
        }

        void Inviter(float dt)
        {
            Fantome f = Fantome.Courant;
            bool proche = f != null && f.Controle && !animation && Visible && Devant(f.Boite) == this;
            if (proche)
            {
                string raison = liste != null ? liste.RaisonDuVerrou(Donnees) : "Aucune liste de chapitres";
                invite.text = raison == null ? $"{Touche(f)}  Entrer" : $"Verrouillé · {raison}";
            }
            alphaInvite = Mathf.MoveTowards(alphaInvite, proche ? 1f : 0f, dt * 5f);
            invite.alpha = alphaInvite;
        }

        static string Touche(Fantome f)
        {
            string t = f.interagir.bindings.Count > 0 ? f.interagir.GetBindingDisplayString(0) : "";
            return string.IsNullOrEmpty(t) ? "" : $"[{t}]";
        }

        /// <summary>Le fantôme interagit avec le tableau.</summary>
        public void Interagir(Fantome f)
        {
            if (animation) return;
            Chapitre c = Donnees;
            if (!Debloque)
            {
                // Verrouillé : la toile frémit à peine
                Onde(CentreToile, ondeEntree * 0.25f);
                return;
            }
            if (string.IsNullOrEmpty(c.scene))
            {
                Debug.LogWarning($"[Hub] Le chapitre « {c.titre} » n'a pas de scène.", this);
                Onde(CentreToile, ondeEntree * 0.25f);
                return;
            }
            StartCoroutine(Entrer(f, c));
        }

        /// <summary>Le fantôme ressort de ce tableau (retour d'un chapitre).</summary>
        public void Sortir(Fantome f) => StartCoroutine(SortirDuTableau(f));

        IEnumerator Entrer(Fantome f, Chapitre c)
        {
            animation = true;
            f.Controle = false;
            f.Vitesse = Vector2.zero;

            // 1. Saut en cloche jusque devant le centre de la toile
            Vector3 a = f.transform.position;
            Vector3 centre = CentreToile;
            var b = new Vector3(centre.x, centre.y, a.z);
            f.Regard = b.x >= a.x ? 1 : -1;
            f.Etirer(new Vector2(0.7f, 1.35f));
            const float dureeSaut = 0.45f;
            for (float t = 0f; t < dureeSaut; t += Time.deltaTime)
            {
                float k = t / dureeSaut;
                f.transform.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, k)) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.1f;
                yield return null;
            }

            // 2. Plongeon dans la toile, qui ondule
            Onde(centre, ondeEntree);
            var fond = new Vector3(centre.x, centre.y, centre.z + 0.05f);
            const float dureePlongeon = 0.3f;
            for (float t = 0f; t < dureePlongeon; t += Time.deltaTime)
            {
                float k = t / dureePlongeon;
                f.transform.position = Vector3.Lerp(b, fond, k * k);
                f.echelleAnim = Mathf.Lerp(1f, 0.15f, k);
                yield return null;
            }
            f.Cacher(true);
            yield return new WaitForSeconds(0.2f);
            Transition.EntrerDansChapitre(c);
        }

        IEnumerator SortirDuTableau(Fantome f)
        {
            animation = true;
            f.Controle = false;
            Vector3 centre = CentreToile;
            var depart = new Vector3(centre.x, centre.y, centre.z + 0.05f);
            var arrivee = new Vector3(transform.position.x, transform.position.y + f.taille.y * 0.5f + 0.001f, 0f);
            f.Placer(depart);
            f.echelleAnim = 0.15f;
            f.Cacher(false);
            yield return new WaitForSeconds(0.35f); // le temps du fondu

            Onde(centre, ondeEntree);
            const float duree = 0.5f;
            for (float t = 0f; t < duree; t += Time.deltaTime)
            {
                float k = t / duree;
                f.transform.position = Vector3.Lerp(depart, arrivee, Mathf.SmoothStep(0f, 1f, k)) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.8f;
                f.echelleAnim = Mathf.Lerp(0.15f, 1f, Mathf.Min(1f, k * 1.6f));
                yield return null;
            }
            f.echelleAnim = 1f;
            f.Placer(arrivee);
            f.Etirer(new Vector2(1.35f, 0.7f));
            f.Controle = true;
            animation = false;
        }

        static void Detruire(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Rect z = Zone;
            Gizmos.color = new Color(1f, 0.85f, 0.5f, 0.35f);
            Gizmos.DrawWireCube(new Vector3(z.center.x, z.center.y, 0f), new Vector3(z.width, z.height, 0.1f));
        }
#endif
    }
}
