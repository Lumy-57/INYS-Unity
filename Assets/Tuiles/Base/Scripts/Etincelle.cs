using INYS.Elements;
using INYS.Hub;
using UnityEngine;

namespace INYS.Tuiles
{
    /// <summary>
    /// Étincelle : objet caché et facultatif, ramassé une fois. Le fantôme qui la touche la prend :
    /// elle grossit et s'efface, et compte dans la progression (une clé par scène et par case).
    /// Elle reste prise même si le fantôme meurt ensuite. Zone : un cercle de 7 px de rayon.
    /// </summary>
    public class Etincelle : MonoBehaviour
    {
        const float Rayon = 7f / 16f;
        const float DureePrise = 0.25f;

        [Tooltip("Visuel (enfant « Visuel » par défaut).")]
        public Transform visuel;

        public bool Prise { get; private set; }

        /// <summary>Clé de sauvegarde : scène et case.</summary>
        public string Cle => $"{gameObject.scene.name}/{Mathf.FloorToInt(transform.position.x)},{Mathf.FloorToInt(transform.position.y)}";

        float prise;
        Vector3 placeVisuel, echelleVisuel;

        void Awake()
        {
            if (visuel == null) visuel = transform.Find("Visuel");
            if (visuel != null)
            {
                placeVisuel = visuel.localPosition;
                echelleVisuel = visuel.localScale;
            }
        }

        void Update()
        {
            if (Prise)
            {
                // Elle grossit et s'efface, comme dans Godot
                prise += Time.deltaTime / DureePrise;
                if (visuel != null)
                {
                    visuel.localScale = echelleVisuel * Mathf.Lerp(1f, 2.2f, prise);
                    if (prise >= 1f) visuel.gameObject.SetActive(false);
                }
                if (prise >= 1f) enabled = false;
                return;
            }
            if (visuel != null)
            {
                visuel.localPosition = placeVisuel + Vector3.up * Mathf.Sin(Time.time * 3f) * (1.5f / 16f);
                visuel.Rotate(0f, 90f * Time.deltaTime, 0f, Space.Self);
            }
            if (LienFantome.Present && !LienFantome.Mort && Contact.Cercle(transform.position, Rayon, LienFantome.Boite))
                Prendre();
        }

        void Prendre()
        {
            Prise = true;
            prise = 0f;
            Progression.DonnerEtincelle(Cle);
        }
    }
}
