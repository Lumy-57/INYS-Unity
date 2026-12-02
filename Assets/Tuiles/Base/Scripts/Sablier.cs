using System.Collections.Generic;
using INYS.Elements;
using UnityEngine;

namespace INYS.Tuiles
{
    /// <summary>
    /// Sablier : quand le fantôme le touche, tous les sabliers du niveau se retournent et les blocs
    /// de sablier (BlocCarillon) s'inversent. Il se réarme quand le fantôme en est sorti et s'est
    /// posé (ou après 0,8 s) : le traverser en montant puis en redescendant ne le retourne qu'une
    /// fois. Zone : 12 × 14 px, comme dans Godot.
    /// </summary>
    public class Sablier : MonoBehaviour
    {
        const float Rearmement = 0.8f;
        const float DureeDemiTour = 0.28f;

        static readonly List<Sablier> Tous = new List<Sablier>();

        [Tooltip("Visuel qui fait le demi-tour (enfant « Visuel » par défaut).")]
        public Transform visuel;

        bool arme = true;
        float depuis;
        float demiTour = -1f;   // avancée du demi-tour (0 à 1), ou -1
        bool retourne;          // visuel tête en bas

        Rect Zone => Contact.Centre(transform.position, 12f, 14f);

        void Awake()
        {
            if (visuel == null) visuel = transform.Find("Visuel");
        }

        void OnEnable()
        {
            Tous.Add(this);
            LienFantome.Reinitialisation += Remettre;
        }

        void OnDisable()
        {
            Tous.Remove(this);
            LienFantome.Reinitialisation -= Remettre;
        }

        void Update()
        {
            bool dedans = LienFantome.Present && Zone.Overlaps(LienFantome.Boite);
            if (arme)
            {
                if (dedans && !LienFantome.Mort)
                {
                    arme = false;
                    depuis = 0f;
                    BlocCarillon.RetournerTous();
                    foreach (Sablier s in Tous) s.Retourner();
                }
            }
            else
            {
                depuis += Time.deltaTime;
                if (!dedans && (LienFantome.AuSol || depuis >= Rearmement || LienFantome.Mort)) arme = true;
            }
            Animer();
        }

        void Retourner()
        {
            if (demiTour >= 0f) FinirDemiTour();
            demiTour = 0f;
        }

        void FinirDemiTour()
        {
            demiTour = -1f;
            retourne = !retourne;
        }

        void Animer()
        {
            if (visuel == null) return;
            float angle = retourne ? 180f : 0f;
            if (demiTour >= 0f)
            {
                demiTour += Time.deltaTime / DureeDemiTour;
                float u = Mathf.Min(demiTour, 1f);
                angle += 180f * u * u * (3f - 2f * u);
                if (demiTour >= 1f) FinirDemiTour();
            }
            visuel.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        // Après une mort : posé, sans animation
        void Remettre()
        {
            demiTour = -1f;
            retourne = false;
            arme = true;
            if (visuel != null) visuel.localRotation = Quaternion.identity;
        }
    }
}
