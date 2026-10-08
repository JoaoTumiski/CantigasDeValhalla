using System.Collections.Generic;
using UnityEngine;

namespace CantigasDeValhalla.Playback
{
    /// <summary>
    /// Brilho das runas de um modelo (o Conjurador de Canto): as peças cujo material tem um mapa de emissão no pacote
    /// (a runa Ansuz e os símbolos dos instrumentos) pulsam devagar, e uma luz roxa suave ao centro ilumina a mão e o
    /// que está em volta. O material em si vem de ItemModels.MakeMaterial, com a emissão ligada.
    ///
    /// O componente fica na raiz do modelo e vai junto quando o jogo copia o modelo para a mão. Os materiais são os
    /// mesmos em todas as cópias, então a pulsação é igual em qualquer uma.
    /// </summary>
    public class RuneGlow : MonoBehaviour
    {
        /// <summary>Cor e intensidade de partida do brilho (roxo claro, como as runas)</summary>
        public static readonly Color BaseColor = new Color(0.62f, 0.38f, 1f) * 1.6f;

        /// <summary>Quanto a intensidade varia em volta da base (0 a 1) e a velocidade da pulsação</summary>
        private const float PulseDepth = 0.35f;
        private const float PulseSpeed = 1.6f;

        private static readonly Color LightColor = new Color(0.6f, 0.35f, 1f);
        private const float LightRange = 2.5f;
        private const float LightIntensity = 0.9f;

        private readonly List<Material> _materials = new();
        private Light _light;

        /// <summary>O modelo tem alguma peça com mapa de emissão?</summary>
        public static bool HasGlowingParts(Transform root)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material != null && material.HasProperty("_EmissionMap") && material.GetTexture("_EmissionMap") != null)
                        return true;
                }
            }

            return false;
        }

        private void Awake()
        {
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material != null && material.HasProperty("_EmissionMap")
                        && material.GetTexture("_EmissionMap") != null && !_materials.Contains(material))
                        _materials.Add(material);
                }
            }

            var lightObject = new GameObject("Cantigas_LuzRunas");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.localPosition = Vector3.zero;
            lightObject.layer = gameObject.layer;

            _light = lightObject.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = LightColor;
            _light.range = LightRange;
            _light.intensity = LightIntensity;
            _light.shadows = LightShadows.None;
        }

        private void Update()
        {
            // 1 = base; sobe e desce um pouco em torno disso
            float pulse = 1f + PulseDepth * Mathf.Sin(Time.time * PulseSpeed);

            foreach (Material material in _materials)
            {
                if (material != null)
                    material.SetColor("_EmissionColor", BaseColor * pulse);
            }

            if (_light != null)
                _light.intensity = LightIntensity * pulse;
        }
    }
}
