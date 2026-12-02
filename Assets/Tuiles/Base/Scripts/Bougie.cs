using INYS.Elements;
using UnityEngine;

namespace INYS.Tuiles
{
    /// <summary>
    /// Bougie : point de réapparition. Quand le fantôme la touche, elle s'allume, il réapparaîtra
    /// à son pied, et l'état des sabliers est mémorisé. Zone : 16 × 32 px depuis le bas de la
    /// case (la case de la bougie et celle du dessus), comme dans Godot.
    /// </summary>
    public class Bougie : MonoBehaviour
    {
        [Tooltip("Flamme, montrée une fois la bougie allumée (enfant « Flamme » par défaut).")]
        public Transform flamme;
        [Tooltip("Lumière de la bougie (enfant « Lumiere » par défaut).")]
        public Light lumiere;
        public float intensiteEteinte = 0.3f;
        public float intensiteAllumee = 1.2f;

        public bool Allumee { get; private set; }

        /// <summary>Où le fantôme réapparaît : le centre de sa boîte, posé au pied de la bougie.</summary>
        public Vector2 PointDeReapparition => (Vector2)transform.position + new Vector2(0f, -0.5f + 7f / 16f);

        Rect Zone => new Rect(transform.position.x - 0.5f, transform.position.y - 0.5f, 1f, 2f);

        bool dedans;
        float t;
        Vector3 echelleFlamme = Vector3.one;

        void Awake()
        {
            if (flamme == null) flamme = transform.Find("Flamme");
            if (lumiere == null) lumiere = GetComponentInChildren<Light>(true);
            if (flamme != null)
            {
                echelleFlamme = flamme.localScale;
                flamme.gameObject.SetActive(false);
            }
            if (lumiere != null) lumiere.intensity = intensiteEteinte;
        }

        void Update()
        {
            t += Time.deltaTime;
            bool touche = LienFantome.Present && !LienFantome.Mort && Zone.Overlaps(LienFantome.Boite);
            // Comme dans Godot, chaque entrée dans la zone compte (pas chaque image)
            if (touche && !dedans) Toucher();
            dedans = touche;

            if (!Allumee) return;
            if (lumiere != null)
            {
                float cible = intensiteAllumee * (1f + Mathf.Sin(t * 11f) * 0.07f + Mathf.Sin(t * 4.3f) * 0.05f);
                lumiere.intensity = Mathf.Lerp(lumiere.intensity, cible, 1f - Mathf.Exp(-10f * Time.deltaTime));
            }
            if (flamme != null)
                flamme.localScale = Vector3.Scale(echelleFlamme, new Vector3(1f + Mathf.Sin(t * 13f) * 0.1f, 1f + Mathf.Sin(t * 9f) * 0.12f, 1f));
        }

        void Toucher()
        {
            if (!Allumee)
            {
                Allumee = true;
                if (flamme != null) flamme.gameObject.SetActive(true);
            }
            BlocCarillon.Memoriser();
            LienFantome.AllumerBougie?.Invoke(PointDeReapparition);
        }
    }
}
