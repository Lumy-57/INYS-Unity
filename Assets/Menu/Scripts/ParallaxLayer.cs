using UnityEngine;

namespace INYS.Menu
{
    /// <summary>
    /// Couche de décor en parallaxe.
    ///
    /// Avec une caméra en perspective, la profondeur (Z) donne déjà une parallaxe naturelle :
    /// laissez « suivi » à 0 et jouez sur la position Z. Le suivi sert à exagérer ou à
    /// corriger l'effet : 0 = la couche reste fixe dans le monde, 1 = elle suit la caméra
    /// (semble infiniment loin), valeurs négatives = premier plan qui file plus vite.
    /// Avec une caméra orthographique, c'est le suivi seul qui crée la parallaxe.
    /// </summary>
    [DefaultExecutionOrder(100)] // après MenuCameraRig
    public class ParallaxLayer : MonoBehaviour
    {
        [Tooltip("Caméra suivie. Vide = Camera.main.")]
        public Camera cam;

        [Tooltip("Part du déplacement de la caméra recopiée par la couche, par axe.")]
        public Vector2 suivi = Vector2.zero;

        [Header("Mouvement propre")]
        [Tooltip("Balancement lent (en unités).")]
        public Vector2 balancement = Vector2.zero;
        public float periode = 12f;
        [Tooltip("Décalage de phase pour que les couches ne bougent pas ensemble.")]
        public float phase = 0f;

        [Tooltip("Dérive continue (unités/s), pour la brume par exemple.")]
        public float derive = 0f;
        [Tooltip("Si > 0, la dérive boucle sur cette largeur (prévoir un décor qui se répète).")]
        public float largeurBoucle = 0f;

        public bool tempsReel = true;

        Vector3 origine;
        Vector3 camOrigine;
        bool init;

        void Start()
        {
            if (cam == null) cam = Camera.main;
            Reinitialiser();
        }

        /// <summary>Reprend la position actuelle comme position de référence.</summary>
        public void Reinitialiser()
        {
            origine = transform.position;
            camOrigine = cam != null ? cam.transform.position : Vector3.zero;
            init = cam != null;
        }

        void LateUpdate()
        {
            if (!init) return;
            float temps = tempsReel ? Time.unscaledTime : Time.time;

            Vector3 dc = cam.transform.position - camOrigine;
            Vector3 p = origine + new Vector3(dc.x * suivi.x, dc.y * suivi.y, 0f);

            if (balancement != Vector2.zero)
            {
                float w = Mathf.PI * 2f / Mathf.Max(0.1f, periode);
                p.x += Mathf.Sin(temps * w + phase) * balancement.x;
                p.y += Mathf.Sin(temps * w * 0.8f + phase * 1.7f) * balancement.y;
            }

            if (derive != 0f)
            {
                float d = temps * derive;
                if (largeurBoucle > 0f) d = Mathf.Repeat(d, largeurBoucle);
                p.x += d;
            }

            transform.position = p;
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.5f, 0.8f, 1f, 0.6f);
            Gizmos.DrawLine(transform.position + Vector3.left * 3f, transform.position + Vector3.right * 3f);
            UnityEditor.Handles.Label(transform.position, $"Z {transform.position.z:0.#}  suivi {suivi.x:0.##}");
        }
#endif
    }
}
