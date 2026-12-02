using UnityEngine;

namespace INYS.Menu
{
    /// <summary>
    /// Orbe de lumière provisoire : flotte, pulse et fait vaciller sa lumière.
    /// </summary>
    public class LightOrb : MonoBehaviour
    {
        [Tooltip("Lumière pilotée (vide = celle de l'objet ou d'un enfant).")]
        public Light lumiere;

        public float amplitude = 0.25f;
        public float periode = 4f;
        [Tooltip("Variation de l'intensité (0 = stable).")]
        [Range(0f, 1f)] public float vacillement = 0.25f;
        [Tooltip("Pulsation de la taille (0 = stable).")]
        [Range(0f, 0.5f)] public float pulsation = 0.08f;

        Vector3 origine, echelle;
        float intensite, graine;

        void Start()
        {
            if (lumiere == null) lumiere = GetComponentInChildren<Light>();
            origine = transform.localPosition;
            echelle = transform.localScale;
            intensite = lumiere != null ? lumiere.intensity : 0f;
            graine = Random.value * 100f;
        }

        void Update()
        {
            float t = Time.unscaledTime + graine;
            float w = Mathf.PI * 2f / Mathf.Max(0.1f, periode);
            transform.localPosition = origine + new Vector3(Mathf.Sin(t * w * 0.6f) * amplitude * 0.5f,
                                                            Mathf.Sin(t * w) * amplitude, 0f);
            float bruit = Mathf.PerlinNoise(t * 1.7f, graine);
            transform.localScale = echelle * (1f + (bruit - 0.5f) * 2f * pulsation);
            if (lumiere != null)
                lumiere.intensity = intensite * (1f - vacillement + vacillement * 2f * bruit);
        }
    }
}
