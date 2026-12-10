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
    /// Troca o visual da espada base pelo modelo 3D do instrumento (pacote do Unity embutido na DLL) e ajusta a pose
    /// na mão, nas costas, no chão e no suporte de itens.
    /// </summary>
    public static class ItemModels
    {
        private const string BundleResource = "Modelos/instrumentos_modelos";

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

            GameObject instance = BuildInstance(model, modelName, attach, baseMaterial);
            ApplyPose(instance.transform, instrumentId, back: false);

            // O jogo procura "attach_back" antes de "attach", então ele vem como primeiro filho. Desativado: é só molde.
            var backRoot = new GameObject("attach_back");
            backRoot.transform.SetParent(itemPrefab.transform, false);
            backRoot.transform.SetSiblingIndex(0);
            backRoot.layer = attach.gameObject.layer;

            GameObject backInstance = BuildInstance(model, modelName, backRoot.transform, baseMaterial);
            ApplyPose(backInstance.transform, instrumentId, back: true);
            _modelNames[instrumentId] = modelName;

            if (instrumentId == "Drum")
                AddBackStick(backRoot.transform, baseMaterial);

            backRoot.SetActive(false);

            AddDropCollider(itemPrefab, attach);

            var shared = itemPrefab.GetComponent<ItemDrop>()?.m_itemData?.m_shared;
            if (shared != null)
            {
                ApplyHolding(shared, instrumentId);
                ApplyIcon(shared, instrumentId);
                ApplyStandOffsets(shared, attach, instance.transform, instrumentId);
            }
        }

        /// <summary>
        /// O suporte de itens soma m_itemStandOffsets ao giro que o item tem na mão. Aqui a pose da mão é desfeita e
        /// entra a orientação natural do modelo (comprimento para cima) mais o ajuste de InstrumentConfig.
        /// </summary>
        private static void ApplyStandOffsets(
            ItemDrop.ItemData.SharedData shared, Transform attach, Transform model, string instrumentId)
        {
            Quaternion attachRotation = attach.localRotation;
            Quaternion inversePose = Quaternion.Inverse(model.localRotation);
            Quaternion align = AlignLongAxisUp(model);

            var offsets = new List<ItemStand.OrientationSettings>();

            void Add(ItemStand.Orientation orientation, string text)
            {
                if (!TryParsePose(text, out Vector3 move, out Vector3 turn, out float scale))
                {
                    CantigasDeValhallaMod.Log.LogWarning($"Ajuste de suporte do {instrumentId} inválido: uso o padrão");
                    move = Vector3.zero;
                    turn = Vector3.zero;
                    scale = 1f;
                }

                Quaternion wanted = Quaternion.Euler(turn) * align;

                // O jogo calcula: giro do "attach" * m_rotation; por baixo o modelo ainda leva a pose da mão
                Quaternion offset = Quaternion.Inverse(attachRotation) * wanted * inversePose;

                // A origem do modelo vai para o ponto do suporte, mais o ajuste
                Vector3 poseOffset = (attachRotation * offset) * (Vector3.Scale(attach.localScale, model.localPosition) * scale);

                offsets.Add(new ItemStand.OrientationSettings
                {
                    m_position = move - attach.localPosition - poseOffset,
                    m_rotation = offset.eulerAngles,
                    m_scale = Vector3.one * scale, // 1 = mesmo tamanho da mão
                    m_orientations = orientation
                });
            }

            Add(ItemStand.Orientation.Vertical, InstrumentConfig.StandVertical(instrumentId)?.Value);
            Add(ItemStand.Orientation.Horizontal, InstrumentConfig.StandHorizontal(instrumentId)?.Value);

            shared.m_itemStandOffsets = offsets;
        }

        /// <summary>Põe para cima o eixo mais longo do modelo; os mais arredondados (tambor, orbe) não giram.</summary>
        private static Quaternion AlignLongAxisUp(Transform model)
        {
            Bounds bounds = default;
            bool first = true;

            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null)
                    continue;

                Bounds mesh = filter.sharedMesh.bounds;
                Matrix4x4 toModel = model.worldToLocalMatrix * filter.transform.localToWorldMatrix;

                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3(
                        (i & 1) == 0 ? -1f : 1f,
                        (i & 2) == 0 ? -1f : 1f,
                        (i & 4) == 0 ? -1f : 1f);

                    Vector3 point = toModel.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents, corner));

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

            if (first)
                return Quaternion.identity;

            Vector3 size = bounds.size;

            Vector3 longAxis = Vector3.up;
            float longest = size.y;
            float second = Mathf.Max(size.x, size.z);

            if (size.x >= size.y && size.x >= size.z)
            {
                longAxis = Vector3.right;
                longest = size.x;
                second = Mathf.Max(size.y, size.z);
            }
            else if (size.z >= size.y && size.z >= size.x)
            {
                longAxis = Vector3.forward;
                longest = size.z;
                second = Mathf.Max(size.x, size.y);
            }

            if (longAxis == Vector3.up || longest < second * 1.5f)
                return Quaternion.identity;

            return Quaternion.FromToRotation(longAxis, Vector3.up);
        }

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

        /// <summary>A colisão da espada some com o visual dela, e sem colisão o item largado atravessa o chão.</summary>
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

            Vector3 size = first ? new Vector3(0.3f, 0.3f, 0.3f) : Vector3.Max(bounds.size, new Vector3(0.12f, 0.12f, 0.12f));
            Vector3 center = first ? Vector3.zero : bounds.center;

            var box = itemPrefab.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        /// <summary>Material opaco do item base; os de partículas deixariam o modelo transparente.</summary>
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

            Shader creature = Shader.Find("Custom/Creature");
            return creature != null ? new Material(creature) : null;
        }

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

            // Recursos que dependem das texturas da espada ficam desligados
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

            // Peças com mapa de brilho (runas); a pulsação fica em RuneGlow
            Texture glow = ours != null && ours.HasProperty("_EmissionMap") ? ours.GetTexture("_EmissionMap") : null;
            if (glow != null && material.HasProperty("_EmissionMap") && material.HasProperty("_EmissionColor"))
            {
                material.SetTexture("_EmissionMap", glow);
                material.SetColor("_EmissionColor", Playback.RuneGlow.BaseColor);
                material.EnableKeyword("_EMISSION");
            }

            return material;
        }

        private static void ApplyIcon(ItemDrop.ItemData.SharedData shared, string instrumentId)
        {
            Sprite icon = UI.IconLibrary.Get("Cantigas_" + instrumentId);
            if (icon != null)
                shared.m_icons = new[] { icon };
        }

        private static Material _baseMaterial;

        /// <summary>Modelo extra preso a um ponto qualquer (a baqueta). Null se o pacote não estiver pronto.</summary>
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

            if (Playback.ModelAnimator.HasAnimatedParts(instance.transform))
                instance.AddComponent<Playback.ModelAnimator>();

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

        /// <summary>Postura com o item na mão e ponto das costas onde ele aparece guardado (só visual).</summary>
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

        /// <summary>Modelo que está na mão do jogador (não o das costas), ou null.</summary>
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
