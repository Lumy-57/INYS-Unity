using UnityEngine;

namespace INYS.Menu
{
    /// <summary>
    /// Cale un Canvas World Space sur le cadre d'un MenuPoint : à « distance » devant le
    /// point, à la bonne échelle pour que la résolution de référence remplisse exactement
    /// l'écran une fois la caméra arrivée. On compose donc l'interface en pixels, comme en
    /// Screen Space (un bouton de 300 px = 300 px à l'écran en 1080p).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Canvas))]
    public class MenuCanvas : MonoBehaviour
    {
        [Tooltip("Point de vue auquel ce canvas appartient (vide = MenuPoint parent).")]
        public MenuPoint point;

        [Tooltip("Distance entre la caméra et l'interface. Plus c'est proche, plus la parallaxe du décor derrière est forte.")]
        [Min(0.5f)] public float distance = 8f;

        [Tooltip("Résolution dans laquelle l'interface est composée.")]
        public Vector2 resolutionReference = new Vector2(1920f, 1080f);

        [Tooltip("Rapport largeur/hauteur de l'écran visé (0 = celui de la caméra principale).")]
        public float formatEcran = 0f;

        RectTransform rect;
        Canvas canvas;

        void OnEnable()
        {
            rect = (RectTransform)transform;
            canvas = GetComponent<Canvas>();
            if (point == null) point = GetComponentInParent<MenuPoint>();
            Caler();
        }

        void LateUpdate() => Caler();

        public void Caler()
        {
            if (point == null || rect == null) return;

            Camera cam = Camera.main;
            if (canvas.renderMode != RenderMode.WorldSpace) canvas.renderMode = RenderMode.WorldSpace;
            if (canvas.worldCamera == null && cam != null) canvas.worldCamera = cam;

            float hauteurMonde = cam != null && cam.orthographic
                ? point.orthographicSize * 2f
                : 2f * distance * Mathf.Tan(point.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float format = formatEcran > 0f ? formatEcran : (cam != null ? cam.aspect : 16f / 9f);

            Vector2 taille = new Vector2(resolutionReference.y * format, resolutionReference.y);
            float echelle = hauteurMonde / resolutionReference.y;
            Vector3 pos = point.transform.position + point.transform.forward * distance;
            Quaternion rot = point.transform.rotation;

            // On n'écrit que si ça change, pour ne pas salir la scène à chaque image.
            if ((rect.sizeDelta - taille).sqrMagnitude > 0.01f) rect.sizeDelta = taille;
            if (Mathf.Abs(rect.lossyScale.x - echelle) > 1e-6f)
            {
                Vector3 parent = rect.parent != null ? rect.parent.lossyScale : Vector3.one;
                rect.localScale = new Vector3(echelle / parent.x, echelle / parent.y, echelle / parent.z);
            }
            if ((rect.position - pos).sqrMagnitude > 1e-6f || Quaternion.Angle(rect.rotation, rot) > 0.01f)
                rect.SetPositionAndRotation(pos, rot);
        }
    }
}
