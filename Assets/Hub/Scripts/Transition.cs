using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace INYS.Hub
{
    /// <summary>
    /// Fondu au noir entre les scènes (menu, hub, chapitres). Créé à la demande et gardé d'une
    /// scène à l'autre ; retient le chapitre en cours pour revenir devant son tableau.
    /// </summary>
    public class Transition : MonoBehaviour
    {
        public const string SceneHub = "Hub";

        /// <summary>Chapitre dont on revient : le fantôme ressort de son tableau.</summary>
        public static string TableauRetour;
        /// <summary>Chapitre en train d'être joué (null dans le hub et le menu).</summary>
        public static string ChapitreEnCours;

        static Transition instance;
        CanvasGroup voile;
        bool enCours;

        public static bool EnCours => instance != null && instance.enCours;

        static Transition Instance
        {
            get
            {
                if (instance == null) Creer();
                return instance;
            }
        }

        static void Creer()
        {
            var go = new GameObject("Transition");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<Transition>();
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            instance.voile = go.AddComponent<CanvasGroup>();
            instance.voile.alpha = 0f;
            instance.voile.blocksRaycasts = false;

            var noir = new GameObject("Voile").AddComponent<Image>();
            noir.transform.SetParent(go.transform, false);
            noir.color = Color.black;
            RectTransform r = noir.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }

        /// <summary>Fondu au noir, chargement de la scène (nom ou chemin), fondu retour.</summary>
        public static void Charger(string scene, float fondu = 0.45f)
        {
            if (EnCours) return;
            Instance.StartCoroutine(Instance.Enchainer(scene, fondu));
        }

        public static void EntrerDansChapitre(Chapitre c)
        {
            ChapitreEnCours = c.id;
            TableauRetour = c.id;
            Charger(c.scene, 0.35f);
        }

        public static void RetourAuHub()
        {
            ChapitreEnCours = null;
            Charger(SceneHub);
        }

        /// <summary>À appeler à la fin d'un chapitre : il compte comme terminé, puis retour au hub.</summary>
        public static void TerminerChapitre()
        {
            Progression.Terminer(ChapitreEnCours);
            RetourAuHub();
        }

        IEnumerator Enchainer(string scene, float fondu)
        {
            enCours = true;
            voile.blocksRaycasts = true;
            yield return Voile(1f, fondu);
            AsyncOperation op = SceneManager.LoadSceneAsync(scene);
            if (op == null)
                Debug.LogError($"[Hub] Scène « {scene} » introuvable : est-elle dans les Build Settings ?");
            else
                while (!op.isDone) yield return null;
            yield return null;
            yield return Voile(0f, 0.5f);
            voile.blocksRaycasts = false;
            enCours = false;
        }

        IEnumerator Voile(float cible, float duree)
        {
            float depart = voile.alpha;
            for (float t = 0f; t < duree; t += Time.unscaledDeltaTime)
            {
                voile.alpha = Mathf.Lerp(depart, cible, t / duree);
                yield return null;
            }
            voile.alpha = cible;
        }

        void Update()
        {
            // Provisoire, tant que les chapitres sont des scènes vides : Échap (ou Start) revient au
            // hub, Entrée (ou Select) termine le chapitre et revient au hub.
            if (enCours || string.IsNullOrEmpty(ChapitreEnCours)) return;
            Keyboard k = Keyboard.current;
            Gamepad p = Gamepad.current;
            if ((k != null && k.enterKey.wasPressedThisFrame) || (p != null && p.selectButton.wasPressedThisFrame))
                TerminerChapitre();
            else if ((k != null && k.escapeKey.wasPressedThisFrame) || (p != null && p.startButton.wasPressedThisFrame))
                RetourAuHub();
        }
    }
}
