using INYS.Elements;
using UnityEngine;

namespace INYS.Tuiles
{
    /// <summary>
    /// Cristal de dash : il rend son dash au fantôme qui le touche (s'il l'avait utilisé), disparaît
    /// puis revient 2,5 s plus tard. Il revient aussi tout de suite quand le fantôme meurt.
    /// Zone : un cercle de 9 px de rayon, comme dans Godot.
    /// </summary>
    public class Cristal : MonoBehaviour
    {
        public const float Retour = 2.5f;
        const float Rayon = 9f / 16f;

        [Tooltip("Visuel caché quand le cristal est pris (enfant « Visuel » par défaut).")]
        public Transform visuel;

        public bool Actif { get; private set; } = true;

        float minuteur;
        bool dedans;
        Vector3 placeVisuel;

        void Awake()
        {
            if (visuel == null) visuel = transform.Find("Visuel");
            if (visuel != null) placeVisuel = visuel.localPosition;
        }

        void OnEnable() => LienFantome.Reinitialisation += Remettre;
        void OnDisable() => LienFantome.Reinitialisation -= Remettre;

        void Update()
        {
            if (visuel != null)
                visuel.localPosition = placeVisuel + Vector3.up * Mathf.Sin(Time.time * 2.5f) * (1.5f / 16f);
            bool touche = LienFantome.Present && !LienFantome.Mort && Contact.Cercle(transform.position, Rayon, LienFantome.Boite);
            if (!Actif)
            {
                dedans = touche;
                minuteur -= Time.deltaTime;
                if (minuteur <= 0f) Remettre();
                return;
            }
            // Comme dans Godot, seulement en entrant dans le cristal (pas en restant dedans), et
            // pris seulement si le fantôme n'avait plus son dash
            bool entre = touche && !dedans;
            dedans = touche;
            if (entre && LienFantome.RechargerDash != null && LienFantome.RechargerDash())
            {
                Actif = false;
                minuteur = Retour;
                if (visuel != null) visuel.gameObject.SetActive(false);
            }
        }

        void Remettre()
        {
            Actif = true;
            minuteur = 0f;
            if (visuel != null) visuel.gameObject.SetActive(true);
        }
    }

    /// <summary>Petits calculs de contact avec la boîte du fantôme.</summary>
    public static class Contact
    {
        /// <summary>Vrai si le cercle (centre, rayon) recoupe le rectangle.</summary>
        public static bool Cercle(Vector2 centre, float rayon, Rect r)
        {
            float x = Mathf.Clamp(centre.x, r.xMin, r.xMax), y = Mathf.Clamp(centre.y, r.yMin, r.yMax);
            float dx = centre.x - x, dy = centre.y - y;
            return dx * dx + dy * dy < rayon * rayon;
        }

        /// <summary>Rectangle de cette taille (en px Godot) centré sur ce point.</summary>
        public static Rect Centre(Vector2 centre, float largeurPx, float hauteurPx)
        {
            var taille = new Vector2(largeurPx, hauteurPx) / 16f;
            return new Rect(centre - taille * 0.5f, taille);
        }
    }
}
