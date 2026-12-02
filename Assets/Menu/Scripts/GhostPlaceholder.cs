using UnityEngine;

namespace INYS.Menu
{
    /// <summary>
    /// Fantôme provisoire pour le menu : forme générée (dôme + traîne ondulante),
    /// flotte doucement et cligne des yeux. À remplacer par le vrai modèle.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class GhostPlaceholder : MonoBehaviour
    {
        public float largeur = 0.9f;
        public float hauteur = 1.15f;
        [Range(2, 6)] public int ondulations = 3;
        public float amplitudeOnde = 0.07f;
        public float vitesseOnde = 2.2f;

        [Header("Flottement")]
        public float amplitude = 0.18f;
        public float periode = 3.2f;
        public float inclinaison = 4f;

        [Header("Yeux (optionnel)")]
        public Transform[] yeux;
        public Vector2 intervalleClin = new Vector2(2.5f, 6f);

        const int Arc = 18, Bas = 24;
        Mesh mesh;
        Vector3 origine;
        Vector3[] echelleYeux;
        float prochainClin, clin = -1f;

        void OnEnable()
        {
            origine = transform.localPosition;
            if (mesh == null)
            {
                mesh = new Mesh { name = "Fantôme (généré)", hideFlags = HideFlags.DontSave };
                GetComponent<MeshFilter>().sharedMesh = mesh;
            }
            if (yeux != null)
            {
                echelleYeux = new Vector3[yeux.Length];
                for (int i = 0; i < yeux.Length; i++) if (yeux[i] != null) echelleYeux[i] = yeux[i].localScale;
            }
            prochainClin = Random.Range(intervalleClin.x, intervalleClin.y);
            Construire(0f);
        }

        void OnDisable()
        {
            if (Application.isPlaying) transform.localPosition = origine;
        }

        void OnDestroy()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
        }

        void OnValidate()
        {
            if (mesh != null) Construire(0f);
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            float t = Time.unscaledTime;
            float w = Mathf.PI * 2f / Mathf.Max(0.1f, periode);
            transform.localPosition = origine + Vector3.up * Mathf.Sin(t * w) * amplitude;
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * w * 0.5f) * inclinaison);
            Construire(t);
            Cligner(Time.unscaledDeltaTime);
        }

        void Cligner(float dt)
        {
            if (yeux == null || echelleYeux == null) return;
            prochainClin -= dt;
            if (prochainClin <= 0f && clin < 0f) clin = 0f;
            float f = 1f;
            if (clin >= 0f)
            {
                clin += dt / 0.16f;
                f = Mathf.Abs(clin - 0.5f) * 2f; // 1 → 0 → 1
                if (clin >= 1f) { clin = -1f; f = 1f; prochainClin = Random.Range(intervalleClin.x, intervalleClin.y); }
            }
            for (int i = 0; i < yeux.Length && i < echelleYeux.Length; i++)
                if (yeux[i] != null)
                    yeux[i].localScale = new Vector3(echelleYeux[i].x, echelleYeux[i].y * Mathf.Max(0.08f, f), echelleYeux[i].z);
        }

        void Construire(float t)
        {
            float r = largeur * 0.5f;
            float corps = hauteur - r; // hauteur sous le dôme
            int n = Arc + 1 + Bas + 1;
            var v = new Vector3[n + 1];
            v[0] = new Vector3(0f, corps * 0.3f, 0f);
            int k = 1;
            // dôme, de droite à gauche
            for (int i = 0; i <= Arc; i++)
            {
                float a = Mathf.PI * i / Arc;
                v[k++] = new Vector3(Mathf.Cos(a) * r, corps + Mathf.Sin(a) * r, 0f) - Vector3.up * (hauteur * 0.5f);
            }
            // traîne ondulée, de gauche à droite
            for (int i = 0; i <= Bas; i++)
            {
                float u = i / (float)Bas;
                float x = Mathf.Lerp(-r, r, u);
                float onde = Mathf.Abs(Mathf.Sin(u * Mathf.PI * ondulations)) * 0.16f * hauteur;
                float bouge = Mathf.Sin(u * 9f + t * vitesseOnde * 2f) * amplitudeOnde;
                v[k++] = new Vector3(x + bouge * 0.4f, onde + bouge - hauteur * 0.5f, 0f);
            }
            // sens horaire vu de face (le contour est parcouru dans le sens trigonométrique, on inverse)
            var tris = new int[n * 3];
            for (int i = 0; i < n; i++)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1 == n ? 1 : i + 2;
                tris[i * 3 + 2] = i + 1;
            }
            var normales = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++) normales[i] = Vector3.back;
            mesh.Clear();
            mesh.vertices = v;
            mesh.normals = normales;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
        }
    }
}
