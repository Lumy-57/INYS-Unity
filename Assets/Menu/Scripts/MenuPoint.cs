using UnityEngine;
using UnityEngine.Events;

namespace INYS.Menu
{
    /// <summary>
    /// Un point de vue du menu (titre, options, crédits...).
    /// La position et la rotation de cet objet sont celles que prendra la caméra.
    /// Placez-le dans la scène comme une caméra : le cadre est dessiné en gizmo.
    /// </summary>
    [DisallowMultipleComponent]
    public class MenuPoint : MonoBehaviour
    {
        [Tooltip("Identifiant utilisé par MenuCameraRig.GoTo(\"...\") depuis les boutons.")]
        public string id = "titre";

        [Tooltip("Champ de vision de la caméra à ce point (caméra en perspective).")]
        [Range(10f, 100f)] public float fieldOfView = 50f;

        [Tooltip("Taille orthographique à ce point (caméra orthographique).")]
        public float orthographicSize = 6f;

        [Header("Interface")]
        [Tooltip("Panneau d'interface affiché quand la caméra est arrivée ici (optionnel).")]
        public CanvasGroup panneau;

        [Tooltip("Durée du fondu du panneau.")]
        public float dureeFondu = 0.25f;

        [Header("Événements")]
        public UnityEvent onDepart;
        public UnityEvent onArrivee;

        void Awake()
        {
            if (panneau != null)
            {
                panneau.alpha = 0f;
                panneau.interactable = false;
                panneau.blocksRaycasts = false;
            }
        }

        public void AfficherPanneau(bool visible, MonoBehaviour hote)
        {
            if (panneau == null) return;
            if (hote != null && hote.isActiveAndEnabled && dureeFondu > 0f)
                hote.StartCoroutine(Fondu(visible));
            else
                Appliquer(visible ? 1f : 0f, visible);
        }

        System.Collections.IEnumerator Fondu(bool visible)
        {
            float depart = panneau.alpha;
            float cible = visible ? 1f : 0f;
            if (!visible) Appliquer(depart, false);
            for (float t = 0f; t < dureeFondu; t += Time.unscaledDeltaTime)
            {
                panneau.alpha = Mathf.Lerp(depart, cible, t / dureeFondu);
                yield return null;
            }
            Appliquer(cible, visible);
        }

        void Appliquer(float alpha, bool actif)
        {
            panneau.alpha = alpha;
            panneau.interactable = actif;
            panneau.blocksRaycasts = actif;
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.45f, 0.9f);
            Matrix4x4 ancienne = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            float aspect = 16f / 9f;
            Camera cam = Camera.main;
            if (cam != null && cam.orthographic)
            {
                float h = orthographicSize;
                Gizmos.DrawWireCube(new Vector3(0f, 0f, 5f), new Vector3(h * 2f * aspect, h * 2f, 10f));
            }
            else
            {
                Gizmos.DrawFrustum(Vector3.zero, fieldOfView, 12f, 0.3f, aspect);
            }
            Gizmos.matrix = ancienne;
            UnityEditor.Handles.Label(transform.position + Vector3.up * 0.6f, "Menu : " + id);
        }
#endif
    }
}
