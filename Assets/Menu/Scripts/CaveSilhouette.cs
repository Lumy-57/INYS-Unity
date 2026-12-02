using UnityEngine;

namespace INYS.Menu
{
    /// <summary>
    /// Silhouette de grotte générée (provisoire, en attendant les vrais décors) :
    /// plafond à stalactites, sol rocheux ou rocher isolé. Le maillage est recalculé
    /// quand on change un réglage, en jeu comme dans l'éditeur.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class CaveSilhouette : MonoBehaviour
    {
        public enum Forme { Plafond, Sol, Rocher }

        public Forme forme = Forme.Plafond;
        [Min(1f)] public float largeur = 60f;
        [Tooltip("Épaisseur pleine derrière le relief (vers le haut pour un plafond, vers le bas pour un sol).")]
        [Min(0f)] public float epaisseur = 30f;
        [Tooltip("Hauteur moyenne du relief.")]
        public float relief = 3f;
        [Tooltip("Nombre de pics (stalactites / stalagmites).")]
        [Min(0)] public int pics = 12;
        public float hauteurPics = 4f;
        [Range(0.05f, 1f)] public float finessePics = 0.35f;
        [Range(16, 512)] public int segments = 160;
        public int graine = 1;

        Mesh mesh;
        bool sale = true;

        void OnEnable() { sale = true; Reconstruire(); }
        void OnValidate() { sale = true; }

        void Update()
        {
            if (sale) Reconstruire();
        }

        void OnDestroy()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
        }

        public void Reconstruire()
        {
            sale = false;
            if (mesh == null)
            {
                mesh = new Mesh { name = "Silhouette (générée)", hideFlags = HideFlags.DontSave };
                GetComponent<MeshFilter>().sharedMesh = mesh;
            }
            mesh.Clear();
            if (forme == Forme.Rocher) ConstruireRocher(); else ConstruireBande();
            mesh.RecalculateBounds();
        }

        // Bruit de valeur lissé, déterministe selon la graine.
        float[] Valeurs(System.Random r, int n)
        {
            float[] v = new float[n];
            for (int i = 0; i < n; i++) v[i] = (float)r.NextDouble() * 2f - 1f;
            return v;
        }

        static float Echantillon(float[] v, float u)
        {
            float x = Mathf.Repeat(u, 1f) * (v.Length - 1);
            int i = Mathf.FloorToInt(x);
            int j = Mathf.Min(i + 1, v.Length - 1);
            float f = x - i;
            f = f * f * (3f - 2f * f);
            return Mathf.Lerp(v[i], v[j], f);
        }

        void ConstruireBande()
        {
            var r = new System.Random(graine);
            float[] grand = Valeurs(r, 9);
            float[] fin = Valeurs(r, 33);
            float[] posPics = new float[pics];
            float[] hPics = new float[pics];
            float[] lPics = new float[pics];
            for (int k = 0; k < pics; k++)
            {
                posPics[k] = (float)r.NextDouble();
                hPics[k] = hauteurPics * (0.35f + 0.65f * (float)r.NextDouble());
                lPics[k] = finessePics * (0.6f + 0.8f * (float)r.NextDouble()) / Mathf.Max(1f, largeur / 10f);
            }

            float sens = forme == Forme.Plafond ? -1f : 1f; // le relief pousse vers l'intérieur de la grotte
            int n = segments + 1;
            var sommets = new Vector3[n * 2];
            var tris = new int[segments * 6];

            for (int i = 0; i < n; i++)
            {
                float u = i / (float)segments;
                float x = (u - 0.5f) * largeur;
                float h = relief * (0.6f + 0.4f * Echantillon(grand, u)) + relief * 0.25f * Echantillon(fin, u);
                for (int k = 0; k < pics; k++)
                {
                    float d = Mathf.Abs(u - posPics[k]) / Mathf.Max(0.0001f, lPics[k]);
                    if (d < 1f) h += hPics[k] * (1f - d) * (1f - d);
                }
                float bord = sens * h;           // ligne visible du relief
                float fond = -sens * epaisseur;   // côté plein, hors champ
                sommets[i * 2] = new Vector3(x, Mathf.Min(bord, fond), 0f);
                sommets[i * 2 + 1] = new Vector3(x, Mathf.Max(bord, fond), 0f);
            }

            for (int i = 0; i < segments; i++)
            {
                int b0 = i * 2, h0 = b0 + 1, b1 = b0 + 2, h1 = b0 + 3;
                int t = i * 6;
                tris[t] = b0; tris[t + 1] = h0; tris[t + 2] = h1;
                tris[t + 3] = b0; tris[t + 4] = h1; tris[t + 5] = b1;
            }
            Finir(sommets, tris);
        }

        void ConstruireRocher()
        {
            var r = new System.Random(graine);
            float[] v = Valeurs(r, 12);
            v[v.Length - 1] = v[0];
            int n = segments;
            var sommets = new Vector3[n + 1];
            var tris = new int[n * 3];
            sommets[0] = Vector3.zero;
            float rayon = largeur * 0.5f;
            float aplat = epaisseur > 0f ? epaisseur / largeur : 1f; // rocher : épaisseur = hauteur
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float a = -u * Mathf.PI * 2f; // sens horaire
                float rr = rayon * (1f + 0.25f * Echantillon(v, u)) + relief * 0.1f * Mathf.Sin(u * 40f + graine);
                sommets[i + 1] = new Vector3(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr * aplat, 0f);
            }
            for (int i = 0; i < n; i++)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = i + 1 == n ? 1 : i + 2;
            }
            Finir(sommets, tris);
        }

        void Finir(Vector3[] sommets, int[] tris)
        {
            var normales = new Vector3[sommets.Length];
            var uv = new Vector2[sommets.Length];
            for (int i = 0; i < sommets.Length; i++)
            {
                normales[i] = Vector3.back;
                uv[i] = new Vector2(sommets[i].x / Mathf.Max(1f, largeur) + 0.5f, sommets[i].y / Mathf.Max(1f, largeur));
            }
            mesh.vertices = sommets;
            mesh.normals = normales;
            mesh.uv = uv;
            mesh.triangles = tris;
        }
    }
}
