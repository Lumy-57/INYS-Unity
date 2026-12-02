using System.Collections.Generic;
using UnityEngine;

namespace INYS.Elements
{
    /// <summary>
    /// Une ombre poursuivante, créée en jeu par l'élément Ombres (shadow_chaser.gd dans Godot).
    /// Elle refait exactement le chemin du fantôme avec un temps de retard. Elle s'éveille dès que
    /// le fantôme quitte son point d'apparition ; la toucher, c'est mourir. La compagne
    /// (épilogue) ne fait pas de mal : elle marche avec le fantôme et s'arrête à côté de lui.
    /// Le chemin est relevé à chaque pas de physique (FixedUpdate), comme dans Godot.
    /// </summary>
    public class OmbrePoursuivante : MonoBehaviour
    {
        const float Px = 1f / 16f;
        const float Contact = 8f * Px;     // distance de contact (HIT)
        const float ACote = 14f * Px;      // la compagne s'arrête à cette distance (BESIDE)
        const float Lever = 0.5f;          // secondes : elle est levée ce temps avant de partir (WAKE)
        const float Eveil = 2f * Px;       // le fantôme doit s'écarter de ça pour l'éveiller

        static readonly Color CorpsOmbre = new Color(0.03f, 0.03f, 0.03f);
        static readonly Color CorpsCompagne = new Color(0.22f, 0.17f, 0.3f);

        [System.NonSerialized] public bool compagne;
        [System.NonSerialized] public float retard = 1.1f;   // secondes
        [System.NonSerialized] public float vitesse = 1f;    // pas de chemin par pas de physique

        readonly List<(Vector2 pos, int regard)> chemin = new List<(Vector2, int)>();
        Vector2 ancre;
        bool ancree, eveillee;
        float tete = -1f;
        int indice;
        Transform visuel;
        Renderer[] rendus;
        Vector3 echelleVisuel = Vector3.one;
        MaterialPropertyBlock bloc;

        int RetardPas => Mathf.RoundToInt(retard / Time.fixedDeltaTime);

        void Start()
        {
            // Le visuel est une copie de celui du fantôme, teinte en noir
            if (LienFantome.Visuel != null)
            {
                visuel = Instantiate(LienFantome.Visuel, transform);
                visuel.name = "Visuel";
                visuel.localPosition = Vector3.zero;
                echelleVisuel = visuel.localScale;
                rendus = visuel.GetComponentsInChildren<Renderer>(true);
                bloc = new MaterialPropertyBlock();
            }
            Reinitialiser();
        }

        /// <summary>Après une mort : l'ombre se rendort et oublie le chemin.</summary>
        public void Reinitialiser()
        {
            chemin.Clear();
            ancree = eveillee = false;
            tete = -1f;
            indice = 0;
            Montrer(false, 0.15f);
        }

        void FixedUpdate()
        {
            if (!LienFantome.Present || LienFantome.Mort) return;
            Vector2 f = LienFantome.Boite.center;
            if (!ancree)
            {
                ancre = f;
                ancree = true;
                return;
            }
            if (!eveillee)
            {
                if (Vector2.Distance(f, ancre) < Eveil) return;
                eveillee = true;
                chemin.Add((ancre, LienFantome.Regard));
            }
            chemin.Add((f, LienFantome.Regard));
            if (compagne)
            {
                Accompagner(f);
                return;
            }
            if (tete < 0f)
            {
                int avance = chemin.Count - 1 - RetardPas;
                if (avance < 0)
                {
                    // Elle se lève là où le fantôme est apparu
                    Placer(chemin[0]);
                    int lever = Mathf.Max(RetardPas - Mathf.RoundToInt(Lever / Time.fixedDeltaTime), 1);
                    Montrer(true, Mathf.Clamp((float)chemin.Count / lever, 0.15f, 1f));
                    return;
                }
                tete = 0f;
            }
            else
                // Elle avance à sa vitesse, sans jamais dépasser le fantôme
                tete = Mathf.Min(tete + vitesse, chemin.Count - 1);
            Montrer(true, 1f);
            int i = (int)tete;
            Placer(chemin[i]);
            // On ne garde que ce qui reste à parcourir
            if (i > 256)
            {
                chemin.RemoveRange(0, i);
                tete -= i;
            }
            if (Vector2.Distance(transform.position, f) < Contact) LienFantome.Tuer?.Invoke();
        }

        void Accompagner(Vector2 f)
        {
            Montrer(true, Mathf.Min(1f, alpha + 0.03f));
            if (Vector2.Distance(transform.position, f) > ACote)
            {
                int derriere = chemin.Count - 1 - indice;
                indice = Mathf.Min(indice + (derriere > RetardPas ? 2 : 1), chemin.Count - 1);
            }
            Placer(chemin[indice]);
            if (indice > 256)
            {
                chemin.RemoveRange(0, indice);
                indice = 0;
            }
        }

        void Placer((Vector2 pos, int regard) p)
        {
            transform.position = new Vector3(p.pos.x, p.pos.y, transform.position.z);
            if (visuel != null)
                visuel.localScale = new Vector3(Mathf.Abs(echelleVisuel.x) * p.regard, echelleVisuel.y, echelleVisuel.z);
        }

        float alpha;

        // Visible ou non ; « a » éclaircit l'ombre pendant qu'elle se lève (Godot : modulate.a)
        void Montrer(bool visible, float a)
        {
            alpha = a;
            if (visuel == null) return;
            if (visuel.gameObject.activeSelf != visible) visuel.gameObject.SetActive(visible);
            if (!visible) return;
            Color corps = compagne ? CorpsCompagne : CorpsOmbre;
            // Pas de transparence sur ces matériaux : une ombre qui se lève est plus pâle
            Color teinte = Color.Lerp(new Color(0.6f, 0.6f, 0.6f), corps, a);
            foreach (Renderer r in rendus)
            {
                r.GetPropertyBlock(bloc);
                // Le corps en noir, les yeux en blanc
                bool yeux = r.transform != visuel;
                Color c = yeux ? Color.white : teinte;
                bloc.SetColor("_BaseColor", c);
                bloc.SetColor("_Color", c);
                r.SetPropertyBlock(bloc);
            }
        }
    }
}
