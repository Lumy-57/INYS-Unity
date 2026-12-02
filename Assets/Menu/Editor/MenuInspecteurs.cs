using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace INYS.Menu.Edition
{
    [CustomEditor(typeof(MenuCameraRig))]
    public class MenuCameraRigInspecteur : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var rig = (MenuCameraRig)target;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField(Application.isPlaying ? "Aller à (transition)" : "Aperçu dans la vue Jeu",
                                       EditorStyles.boldLabel);

            var points = rig.points.Count > 0
                ? rig.points.ToArray()
                : Object.FindObjectsByType<MenuPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (MenuPoint p in points)
            {
                if (p == null) continue;
                bool actuel = Application.isPlaying && rig.Actuel == p;
                using (new EditorGUI.DisabledScope(actuel))
                {
                    if (GUILayout.Button(p.id + (actuel ? "  (actuel)" : "")))
                    {
                        if (Application.isPlaying) rig.GoTo(p);
                        else PlacerCamera(rig, p);
                    }
                }
            }

            if (Application.isPlaying && GUILayout.Button("← Retour"))
                rig.Retour();
        }

        internal static void PlacerCamera(MenuCameraRig rig, MenuPoint p)
        {
            Camera cam = rig.cam != null ? rig.cam : rig.GetComponent<Camera>();
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            Undo.RecordObjects(new Object[] { cam.transform, cam }, "Aperçu du point de menu");
            cam.transform.SetPositionAndRotation(p.transform.position, p.transform.rotation);
            if (cam.orthographic) cam.orthographicSize = p.orthographicSize;
            else cam.fieldOfView = p.fieldOfView;
        }
    }

    [CustomEditor(typeof(MenuPoint))]
    [CanEditMultipleObjects]
    public class MenuPointInspecteur : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var p = (MenuPoint)target;
            EditorGUILayout.Space();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Caler sur la vue Scène"))
                {
                    SceneView sv = SceneView.lastActiveSceneView;
                    if (sv != null)
                    {
                        Undo.RecordObject(p.transform, "Caler le point sur la vue");
                        p.transform.SetPositionAndRotation(sv.camera.transform.position, sv.camera.transform.rotation);
                    }
                }
                if (GUILayout.Button("Voir depuis ce point"))
                {
                    SceneView sv = SceneView.lastActiveSceneView;
                    if (sv != null) sv.AlignViewToObject(p.transform);
                }
            }

            if (!Application.isPlaying && p.panneau == null && GUILayout.Button("Créer le canvas de ce menu"))
                CreerCanvas(p);

            var rig = Object.FindFirstObjectByType<MenuCameraRig>();
            if (rig != null && !Application.isPlaying && GUILayout.Button("Mettre la caméra du menu ici"))
                MenuCameraRigInspecteur.PlacerCamera(rig, p);
            if (rig != null && Application.isPlaying && GUILayout.Button("Y aller (transition)"))
                rig.GoTo(p);
        }

        /// <summary>Canvas World Space calé sur le point, avec CanvasGroup relié au MenuPoint.</summary>
        internal static void CreerCanvas(MenuPoint p)
        {
            var go = new GameObject("Canvas - " + p.id, typeof(RectTransform), typeof(Canvas),
                                    typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            Undo.RegisterCreatedObjectUndo(go, "Canvas du menu");
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(p.transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Camera.main;
            go.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 4f; // texte net malgré la petite échelle
            go.AddComponent<MenuCanvas>().point = p;

            Undo.RecordObject(p, "Canvas du menu");
            p.panneau = go.GetComponent<CanvasGroup>();
            EditorUtility.SetDirty(p);

            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem),
                                        typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
                Undo.RegisterCreatedObjectUndo(es, "EventSystem");
            }
            Selection.activeGameObject = go;
        }
    }
}
