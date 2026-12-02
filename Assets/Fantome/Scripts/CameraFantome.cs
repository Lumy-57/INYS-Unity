using UnityEngine;

namespace INYS.Joueur
{
    /// <summary>
    /// Caméra de côté (2.5D) qui suit le fantôme en douceur, regarde un peu devant lui et ne sort
    /// pas des limites réglées pour la scène (le château, un niveau…).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFantome : MonoBehaviour
    {
        public Fantome cible;
        [Tooltip("Recul de la caméra devant le plan du fantôme (Z = 0).")]
        public float distance = 13f;
        public Vector2 decalage = new Vector2(0f, 1.2f);
        [Tooltip("La caméra se décale de cette distance du côté où regarde le fantôme.")]
        public float avance = 1.5f;
        public float lissage = 0.22f;
        public float lissageAvance = 0.6f;

        [Header("Limites (dans le plan du fantôme)")]
        public bool limiter = true;
        public Rect limites = new Rect(-2f, -2f, 64f, 31f);

        Camera cam;
        Vector3 vitesse;
        float avanceCourante, vitesseAvance;
        bool calee;

        void Awake() => cam = GetComponent<Camera>();

        void LateUpdate()
        {
            if (cible == null) cible = Fantome.Courant;
            if (cible == null) return;

            avanceCourante = Mathf.SmoothDamp(avanceCourante, cible.Regard * avance, ref vitesseAvance, lissageAvance);
            Vector3 p = cible.transform.position;
            var but = new Vector3(p.x + decalage.x + avanceCourante, p.y + decalage.y, -distance);
            if (limiter) but = Borner(but);

            transform.position = calee ? Vector3.SmoothDamp(transform.position, but, ref vitesse, lissage) : but;
            transform.rotation = Quaternion.identity;
            calee = true;
        }

        Vector3 Borner(Vector3 p)
        {
            float demiH = distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float demiL = demiH * cam.aspect;
            p.x = Borne(p.x, limites.xMin + demiL, limites.xMax - demiL);
            p.y = Borne(p.y, limites.yMin + demiH, limites.yMax - demiH);
            return p;
        }

        static float Borne(float v, float min, float max) => min > max ? (min + max) * 0.5f : Mathf.Clamp(v, min, max);

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            if (!limiter) return;
            Gizmos.color = new Color(1f, 0.8f, 0.4f, 0.8f);
            Gizmos.DrawWireCube(limites.center, limites.size);
        }
#endif
    }
}
