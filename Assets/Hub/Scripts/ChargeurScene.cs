using UnityEngine;

namespace INYS.Hub
{
    /// <summary>Boutons du menu principal : New Game et Continue mènent au hub.</summary>
    public class ChargeurScene : MonoBehaviour
    {
        [Tooltip("Nom de la scène du hub.")]
        public string sceneHub = Transition.SceneHub;

        /// <summary>Efface la progression puis charge le hub.</summary>
        public void NouvellePartie()
        {
            Progression.Reinitialiser();
            Transition.TableauRetour = null;
            Transition.Charger(sceneHub);
        }

        /// <summary>Charge le hub en gardant la progression.</summary>
        public void Continuer() => Transition.Charger(sceneHub);
    }
}
