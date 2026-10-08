using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;
using CantigasDeValhalla.Config;

namespace CantigasDeValhalla.Items
{
    /// <summary>
    /// Modelos 3D dos instrumentos. O pacote do Unity (Arte/Pacotes/instrumentos_modelos) fica embutido na DLL;
    /// aqui ele é carregado uma vez e o modelo entra no filho "attach" do item, que é o que o jogo mostra na mão
    /// e no chão. Todos os níveis de um instrumento usam o mesmo modelo.
    ///
    /// O material usa o shader do próprio jogo (copiado do item que serve de base), com a textura do modelo.
    /// A pose (posição, rotação e tamanho na mão e nas costas) vem de InstrumentConfig, fixa no código.
    /// </summary>
    public static class ItemModels
    {
        private const string BundleResource = "Modelos/instrumentos_modelos";

        /// <summary>Texturas que o material de base do item traz e que não valem para o nosso modelo</summary>
        private static readonly string[] BaseTextures =
        {
            "_BumpMap", "_MetallicGlossMap", "_EmissionMap", "_ChestTex", "_LegsTex", "_ChestBumpMap", "_LegsBumpMap",
            "_ChestMetal", "_LegsMetal", "_DetailAlbedoMap"
        };

        private static AssetBundle _bundle;
        private static bool _bundleTried;

        /// <summary>Nome do modelo 3D de cada instrumento (e da baqueta), para achar as cópias no personagem</summary>
        private static readonly Dictionary<string, string> _modelNames = new();

        public static GameObject Prefab(string name)
        {
            if (!_bundleTried)
            {
                _bundleTried = true;
                _bundle = LoadBundle();
            }

            return _bundle != null ? _bundle.LoadAsset<GameObject>(name) : null;
        }

        private static AssetBundle LoadBundle()
        {
            try
            {
                using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(BundleResource);
                if (stream == null)
                {
                    CantigasDeValhallaMod.Log.LogWarning("Pacote de modelos não encontrado na DLL: os instrumentos ficam com o visual provisório");
                    return null;
                }

                using var memory = new MemoryStream();
                stream.CopyTo(memory);

                AssetBundle bundle = AssetBundle.LoadFromMemory(memory.ToArray());
                if (bundle == null)
                    CantigasDeValhallaMod.Log.LogWarning("O jogo não conseguiu abrir o pacote de modelos");

                return bundle;
            }
            catch (Exception e)
            {
                CantigasDeValhallaMod.Log.LogWarning($"Falha ao carregar o pacote de modelos: {e.Message}");
                return null;
            }
        }

        /// <summary>Troca o visual do item pelo modelo do instrumento. Sem modelo disponível, não mexe em nada.</summary>
        public static void Apply(GameObject itemPrefab, string instrumentId, string modelName)
        {
            if (string.IsNullOrEmpty(modelName))
                return;

            GameObject model = Prefab(modelName);
            if (model == null)
                return;

            Transform attach = itemPrefab.transform.Find("attach");
            if (attach == null)
            {
                CantigasDeValhallaMod.Log.LogWarning($"{itemPrefab.name}: o item base não tem o filho \"attach\"; visual não trocado");
                return;
            }

            Material baseMaterial = FindBaseMaterial(itemPrefab);
            if (baseMaterial == null)
            {
                CantigasDeValhallaMod.Log.LogWarning($"{itemPrefab.name}: não achei o material do item base; visual não trocado");
                return;
            }

            // Tira o visual da espada (malha e filhos do "attach"), mantendo o próprio "attach"
            foreach (var renderer in attach.GetComponents<Renderer>()) UnityEngine.Object.DestroyImmediate(renderer);
            foreach (var filter in attach.GetComponents<MeshFilter>()) UnityEngine.Object.DestroyImmediate(filter);
            for (int i = attach.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(attach.GetChild(i).gameObject);

            // Na mão
            GameObject instance = BuildInstance(model, modelName, attach, baseMaterial);
            ApplyPose(instance.transform, instrumentId, back: false);

            // Nas costas (quando o jogador guarda o instrumento). O jogo procura "attach_back" ANTES de "attach",
            // então ele precisa vir primeiro entre os filhos do item. Fica desativado: serve só de molde para o
            // jogo copiar, e o item no chão continua com o visual normal.
            var backRoot = new GameObject("attach_back");
            backRoot.transform.SetParent(itemPrefab.transform, false);
            backRoot.transform.SetSiblingIndex(0);
            backRoot.layer = attach.gameObject.layer;

            GameObject backInstance = BuildInstance(model, modelName, backRoot.transform, baseMaterial);
            ApplyPose(backInstance.transform, instrumentId, back: true);
            _modelNames[instrumentId] = modelName;

            // O tambor guardado leva a baqueta junto, no mesmo molde, com pose própria
            if (instrumentId == "Drum")
                AddBackStick(backRoot.transform, baseMaterial);

            backRoot.SetActive(false);

            AddDropCollider(itemPrefab, attach);

            // Como o corpo segura (postura), em que ponto das costas fica e o ícone
            var shared = itemPrefab.GetComponent<ItemDrop>()?.m_itemData?.m_shared;
            if (shared != null)
            {
                ApplyHolding(shared, instrumentId);
                ApplyIcon(shared, instrumentId);
            }
        }

        /// <summary>Nome do modelo da baqueta (na mão ela é posta por DrumStickPatch; nas costas, aqui)</summary>
        public const string StickModelName = "Cantigas_Modelo_Baqueta";

        private static void AddBackStick(Transform backRoot, Material baseMaterial)
        {
            GameObject stickModel = Prefab(StickModelName);
            if (stickModel == null)
                return;

            GameObject stick = BuildInstance(stickModel, StickModelName, backRoot, baseMaterial);
            ApplyPose(stick.transform, "Stick", back: true);
            _modelNames["Stick"] = StickModelName;
        }

        /// <summary>
        /// O item largado no chão se apoia na colisão dele. A da espada (o item base) ficava num filho do "attach"
        /// (Viking_Sword), que a troca de visual apaga; sem colisão o item atravessa o chão e cai no vazio. Aqui põe uma
        /// caixa do tamanho do modelo (como ele aparece no chão, com a pose da mão) na raiz do item. Na mão o jogo
        /// copia só o "attach", sem a raiz, então esta colisão não atrapalha o personagem.
        /// </summary>
        private static void AddDropCollider(GameObject itemPrefab, Transform attach)
        {
            if (itemPrefab.GetComponent<Collider>() != null)
                return;

            var bounds = new Bounds();
            bool first = true;

            foreach (MeshFilter filter in attach.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null)
                    continue;

                Bounds mesh = filter.sharedMesh.bounds;
                Matrix4x4 toRoot = itemPrefab.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;

                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3(
                        (i & 1) == 0 ? -1f : 1f,
                        (i & 2) == 0 ? -1f : 1f,
                        (i & 4) == 0 ? -1f : 1f);

                    Vector3 point = toRoot.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents, corner));

                    if (first)
                    {
                        bounds = new Bounds(point, Vector3.zero);
                        first = false;
                    }
                    else
                    {
                        bounds.Encapsulate(point);
                    }
                }
            }

            // Sem malha para medir: uma caixa pequena ainda segura o item no chão
            Vector3 size = first ? new Vector3(0.3f, 0.3f, 0.3f) : Vector3.Max(bounds.size, new Vector3(0.12f, 0.12f, 0.12f));
            Vector3 center = first ? Vector3.zero : bounds.center;

            var box = itemPrefab.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        /// <summary>
        /// Material da malha do item base (a espada), que usa o shader opaco dos itens do jogo. Os efeitos do item
        /// (brilho de melhoria, rastro) têm material de partículas, translúcido: esses ficam de fora, senão o
        /// instrumento sai claro e transparente.
        /// </summary>
        private static Material FindBaseMaterial(GameObject itemPrefab)
        {
            foreach (var renderer in itemPrefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.GetComponent<MeshFilter>() == null)
                    continue;

                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material != null && material.shader != null
                        && material.shader.name.IndexOf("Particle", StringComparison.OrdinalIgnoreCase) < 0)
                        return material;
                }
            }

            // Reserva: o shader dos itens do jogo, direto pelo nome
            Shader creature = Shader.Find("Custom/Creature");
            return creature != null ? new Material(creature) : null;
        }

        /// <summary>Material do jogo (mesmo shader do item base) com a textura do nosso modelo</summary>
        private static Material MakeMaterial(Material baseMaterial, Material ours)
        {
            var material = new Material(baseMaterial) { name = ours != null ? ours.name : "Cantigas_Material" };

            foreach (string property in BaseTextures)
            {
                if (material.HasProperty(property))
                    material.SetTexture(property, null);
            }

            if (ours != null && ours.mainTexture != null)
                material.mainTexture = ours.mainTexture;

            // Recursos do shader dos itens que dependem das texturas da espada (metálico, normal, estilos de pintura):
            // sem essas texturas, ficam desligados para o alaúde mostrar só a própria cor
            foreach (string keyword in new[] { "_METALLICGLOSSMAP", "_NORMALMAP", "_USESTYLES_ON", "_EMISSION" })
                material.DisableKeyword(keyword);

            if (material.HasProperty("_UseStyles")) material.SetFloat("_UseStyles", 0f);
            if (material.HasProperty("_StyleTex")) material.SetTexture("_StyleTex", null);
            if (material.HasProperty("_UseGlossmap")) material.SetFloat("_UseGlossmap", 0f);
            if (material.HasProperty("_Hue")) material.SetFloat("_Hue", 0f);
            if (material.HasProperty("_Saturation")) material.SetFloat("_Saturation", 0f);
            if (material.HasProperty("_Value")) material.SetFloat("_Value", 0f);
            if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", Color.black);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.1f);

            // Peça com mapa de brilho no pacote (as runas do Conjurador de Canto): acende. A intensidade é animada depois
            // por Playback.RuneGlow; aqui só liga a emissão com a luz de partida
            Texture glow = ours != null && ours.HasProperty("_EmissionMap") ? ours.GetTexture("_EmissionMap") : null;
            if (glow != null && material.HasProperty("_EmissionMap") && material.HasProperty("_EmissionColor"))
            {
                material.SetTexture("_EmissionMap", glow);
                material.SetColor("_EmissionColor", Playback.RuneGlow.BaseColor);
                material.EnableKeyword("_EMISSION");
            }

            return material;
        }

        /// <summary>
        /// Ícone do item (inventário, barra de atalhos, receitas): o PNG "Cantigas_&lt;instrumento&gt;" de Arte/Icones.
        /// Todos os níveis do instrumento usam o mesmo. Sem o arquivo, fica o ícone do item base.
        /// </summary>
        private static void ApplyIcon(ItemDrop.ItemData.SharedData shared, string instrumentId)
        {
            Sprite icon = UI.IconLibrary.Get("Cantigas_" + instrumentId);
            if (icon != null)
                shared.m_icons = new[] { icon };
        }

        private static Material _baseMaterial;

        /// <summary>
        /// Modelo extra que não é o item em si (a baqueta do tambor), pendurado em qualquer ponto (a mão do personagem).
        /// Usa o mesmo material do jogo dos itens. <paramref name="poseKey"/> escolhe a pose.
        /// Devolve null se o pacote ou o material ainda não estiverem prontos.
        /// </summary>
        public static GameObject CreateExtra(string modelName, string poseKey, Transform parent)
        {
            GameObject model = Prefab(modelName);
            if (model == null || _baseMaterial == null || parent == null)
                return null;

            _modelNames[poseKey] = modelName;

            GameObject instance = BuildInstance(model, modelName, parent, _baseMaterial);
            ApplyPose(instance.transform, poseKey, back: false);
            return instance;
        }

        private static GameObject BuildInstance(GameObject model, string modelName, Transform parent, Material baseMaterial)
        {
            _baseMaterial ??= baseMaterial;
            GameObject instance = UnityEngine.Object.Instantiate(model, parent);
            instance.name = modelName;
            SetLayer(instance, parent.gameObject.layer);

            // Peças "Gira" e "Flutua" do modelo se movem por código (ver ModelAnimator)
            if (Playback.ModelAnimator.HasAnimatedParts(instance.transform))
                instance.AddComponent<Playback.ModelAnimator>();

            // Peças com mapa de brilho (runas) pulsam e acendem uma luz suave (ver RuneGlow)
            if (Playback.RuneGlow.HasGlowingParts(instance.transform))
                instance.AddComponent<Playback.RuneGlow>();

            foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    materials[i] = MakeMaterial(baseMaterial, materials[i]);

                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }

            return instance;
        }

        // ---- como segura (postura do corpo) e onde fica nas costas ----

        /// <summary>
        /// Postura que o personagem usa com o item na mão (Torch, Staves, FishingRod, Crossbow...) e o tipo de item
        /// que decide em que ponto das costas ele aparece quando é guardado (Bow, TwoHandedWeapon, Tool,
        /// OneHandedWeapon, Torch, Attach_Atgeir). O segundo só mexe nas costas: o comportamento do item não muda.
        /// </summary>
        private static void ApplyHolding(ItemDrop.ItemData.SharedData shared, string instrumentId)
        {
            string hold = InstrumentConfig.ModelHold(instrumentId)?.Value;
            if (Enum.TryParse(hold, true, out ItemDrop.ItemData.AnimationState state))
                shared.m_animationState = state;
            else
                CantigasDeValhallaMod.Log.LogWarning($"Postura \"{hold}\" do {instrumentId} não existe: uso OneHanded");

            string place = InstrumentConfig.ModelPlace(instrumentId)?.Value;
            if (Enum.TryParse(place, true, out ItemDrop.ItemData.ItemType type))
                shared.m_attachOverride = type;
            else
                CantigasDeValhallaMod.Log.LogWarning($"Ponto das costas \"{place}\" do {instrumentId} não existe: uso o do item");
        }

        private static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayer(child.gameObject, layer);
        }

        // ---- pose (posição, rotação e tamanho na mão e nas costas) ----

        /// <summary>"px py pz rx ry rz escala" (metros, graus), como definido em InstrumentConfig</summary>
        private static bool TryParsePose(string text, out Vector3 position, out Vector3 rotation, out float scale)
        {
            position = Vector3.zero;
            rotation = Vector3.zero;
            scale = 1f;

            string[] parts = (text ?? "").Split(new[] { ' ', ';', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 7)
                return false;

            var v = new float[7];
            for (int i = 0; i < 7; i++)
            {
                if (!float.TryParse(parts[i].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v[i]))
                    return false;
            }

            position = new Vector3(v[0], v[1], v[2]);
            rotation = new Vector3(v[3], v[4], v[5]);
            scale = Mathf.Clamp(v[6], 0.1f, 5f);
            return true;
        }

        private static void ApplyPose(Transform model, string instrumentId, bool back)
        {
            var entry = back ? InstrumentConfig.ModelBackPose(instrumentId) : InstrumentConfig.ModelPose(instrumentId);

            if (!TryParsePose(entry?.Value, out Vector3 position, out Vector3 rotation, out float scale))
            {
                CantigasDeValhallaMod.Log.LogWarning($"Pose {(back ? "das costas" : "da mão")} do {instrumentId} inválida: uso a pose padrão");
                position = Vector3.zero;
                rotation = Vector3.zero;
                scale = 1f;
            }

            model.localPosition = position;
            model.localRotation = Quaternion.Euler(rotation);
            model.localScale = Vector3.one * scale;
        }

        /// <summary>
        /// A cópia do modelo que está agora na mão do jogador dado (padrão: o local; não a das costas), ou null se não houver.
        /// Serve para prender coisas ao modelo (o efeito que sai da orbe do Conjurador) e também para saber, em outro
        /// computador, que aquele jogador está com o Conjurador na mão.
        /// </summary>
        public static Transform FindLiveModel(string instrumentId, Player player = null)
        {
            player ??= Player.m_localPlayer;
            if (player == null || !_modelNames.TryGetValue(instrumentId, out string name))
                return null;

            foreach (Transform t in player.GetComponentsInChildren<Transform>(false))
            {
                if (t.name == name && !IsOnBack(t))
                    return t;
            }

            return null;
        }

        private static bool IsOnBack(Transform t)
        {
            for (Transform a = t.parent; a != null; a = a.parent)
            {
                if (a.name.StartsWith("attach_back"))
                    return true;
            }

            return false;
        }
    }
}
