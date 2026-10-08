using System.Collections.Generic;
using UnityEngine;

namespace CantigasDeValhalla.Playback
{
    /// <summary>
    /// Anima, por código, as peças de um modelo 3D do mod que tenham um destes pedaços no nome. O modelo do Blender só
    /// precisa ter essas peças separadas, com a origem de cada uma no ponto em torno do qual ela deve girar:
    ///
    ///   "Gira"     gira em torno do eixo Z do Blender (o Y do Unity), 60 graus por segundo
    ///   "GiraX"    em torno do eixo X;  "GiraY" em torno do eixo Y do Blender (o Z do Unity)
    ///   "Rapido"   3 vezes mais rápido;  "Lento"  3 vezes mais devagar;  "Inv"  gira ao contrário
    ///   "Flutua"   sobe e desce uns 2 cm, devagar (pode vir junto com "Gira")
    ///
    /// Exemplos: "Conjurador_AnelGira", "Conjurador_OrbeGiraInv", "Conjurador_AnelGiraXRapido", "Conjurador_CristalFlutua".
    /// O componente fica na raiz do modelo e vai junto quando o jogo copia o modelo para a mão (e para as costas).
    /// </summary>
    public class ModelAnimator : MonoBehaviour
    {
        private const float BaseSpeed = 60f;
        private const float BobMeters = 0.02f;
        private const float BobSpeed = 2f;

        private class Part
        {
            public Transform Transform;
            public Vector3 Axis;
            public float Speed;
            public bool Bob;
            public Vector3 StartPosition;
            public float Phase;
        }

        private readonly List<Part> _parts = new();

        /// <summary>O modelo tem alguma peça para animar?</summary>
        public static bool HasAnimatedParts(Transform root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t != root && (t.name.Contains("Gira") || t.name.Contains("Flutua")))
                    return true;
            }

            return false;
        }

        private void Awake()
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t == transform)
                    continue;

                bool spins = t.name.Contains("Gira");
                bool bobs = t.name.Contains("Flutua");
                if (!spins && !bobs)
                    continue;

                var part = new Part { Transform = t, Bob = bobs, StartPosition = t.localPosition, Phase = Random.value * 6.28f };

                if (spins)
                {
                    // O Z do Blender é o Y do Unity, e o Y do Blender é o Z do Unity (mesmo mapeamento dos outros modelos)
                    part.Axis = t.name.Contains("GiraX") ? Vector3.right : t.name.Contains("GiraY") ? Vector3.forward : Vector3.up;

                    float speed = BaseSpeed;
                    if (t.name.Contains("Rapido")) speed *= 3f;
                    if (t.name.Contains("Lento")) speed /= 3f;
                    if (t.name.Contains("Inv")) speed = -speed;
                    part.Speed = speed;
                }

                _parts.Add(part);
            }
        }

        private void Update()
        {
            foreach (Part part in _parts)
            {
                if (part.Transform == null)
                    continue;

                if (part.Speed != 0f)
                    part.Transform.Rotate(part.Axis, part.Speed * Time.deltaTime, Space.Self);

                if (part.Bob)
                    part.Transform.localPosition = part.StartPosition
                        + Vector3.up * (Mathf.Sin(Time.time * BobSpeed + part.Phase) * BobMeters);
            }
        }
    }
}
