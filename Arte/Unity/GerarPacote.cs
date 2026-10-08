// Script de editor do Unity: monta o prefab dos instrumentos e gera o pacote (AssetBundle) que o mod carrega.
// Copie para Assets/Editor/ do projeto Unity (C:\UnityProjetos\CantigasDeValhalla) e rode, sem janela:
//   Unity.exe -batchmode -nographics -quit -projectPath <projeto> -executeMethod GerarPacote.Gerar -logFile <log>
// Saida: <projeto>\Pacotes\instrumentos_modelos
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class GerarPacote
{
    private const string NomePacote = "instrumentos_modelos";

    // Cada modelo: nome do prefab (e do pacote), FBX de origem, e textura de cada peca (parte do nome do objeto -> textura)
    private class Modelo
    {
        public string Prefab;
        public string Fbx;
        // ladrilha: true = a textura se repete (Wrap Mode Repeat); false = usa o UV de 0 a 1 uma vez (Clamp)
        public (string parteDoNome, string textura, float brilho, bool ladrilha)[] Pecas;
        // opcional: mapa de emissao (brilho) de algumas pecas; o mod o acende no jogo (parte do nome -> textura)
        public (string parteDoNome, string textura)[] Emissao;
    }

    private static readonly Modelo[] Modelos =
    {
        new Modelo
        {
            Prefab = "Cantigas_Modelo_Lute",
            Fbx = "Assets/Modelos/Cantigas_Modelo_Lute.fbx",
            Pecas = new[]
            {
                ("Corpo", "Assets/Modelos/Texturas/Alaude_corpo_madeira.png", 0.08f, true),
                ("Ferragens", "Assets/Modelos/Texturas/Alaude_ferragens_couro.png", 0.05f, true)
            }
        },
        new Modelo
        {
            Prefab = "Cantigas_Modelo_Baqueta",
            Fbx = "Assets/Modelos/Cantigas_Modelo_Baqueta.fbx",
            Pecas = new[]
            {
                ("Cabeca", "Assets/Modelos/Texturas/Baqueta_cabeca_osso.png", 0.10f, true),
                ("Cabo", "Assets/Modelos/Texturas/Baqueta_cabo_madeira_couro.png", 0.08f, true)
            }
        },
        new Modelo
        {
            Prefab = "Cantigas_Modelo_Drum",
            Fbx = "Assets/Modelos/Cantigas_Modelo_Drum.fbx",
            Pecas = new[]
            {
                ("Corpo", "Assets/Modelos/Texturas/Tambor_corpo_madeira.png", 0.08f, true),
                ("Aro", "Assets/Modelos/Texturas/Tambor_aro_runas.png", 0.08f, false),
                ("Pele", "Assets/Modelos/Texturas/Tambor_pele_pintada.png", 0.05f, false),
                ("Ferragens", "Assets/Modelos/Texturas/Tambor_ferragens_couro.png", 0.05f, true),
                ("Metal", "Assets/Modelos/Texturas/Tambor_metal_bronze.png", 0.20f, true),
                ("Corvos", "Assets/Modelos/Texturas/Tambor_corvos_penas.png", 0.10f, true),
                ("Osso", "Assets/Modelos/Texturas/Tambor_osso.png", 0.10f, true)
            }
        },
        new Modelo
        {
            Prefab = "Cantigas_Modelo_Flute",
            Fbx = "Assets/Modelos/Cantigas_Modelo_Flute.fbx",
            Pecas = new[]
            {
                // O corpo tem as 24 runas numa textura 256 x 1024 que nao ladrilha: sem reamostrar (npotScale None) e
                // com Repeat so para a volta do tubo fechar sem emenda
                ("Corpo", "Assets/Modelos/Texturas/Flauta_corpo_madeira.png", 0.08f, true),
                ("Cabeca", "Assets/Modelos/Texturas/Flauta_cabeca_escamas.png", 0.08f, true),
                ("Osso", "Assets/Modelos/Texturas/Flauta_osso.png", 0.10f, true),
                ("Ferragens", "Assets/Modelos/Texturas/Flauta_ferragens_couro.png", 0.05f, true),
                ("Metal", "Assets/Modelos/Texturas/Flauta_metal_bronze.png", 0.20f, true)
            }
        },
        new Modelo
        {
            // Conjurador de Canto: pedra runica no centro e pecas que giram e flutuam por codigo (nome com Gira/Flutua).
            // A runa (256 x 512) e o atlas dos simbolos (256 x 768) usam o UV de 0 a 1 uma vez, sem reamostrar: Clamp.
            // Os aneis (2048 x 128) dao a volta no anel: Repeat. Nucleo e Fragmentos dividem a textura da pedra.
            Prefab = "Cantigas_Modelo_Conjurer",
            Fbx = "Assets/Modelos/Cantigas_Modelo_Conjurer.fbx",
            Pecas = new[]
            {
                ("Nucleo", "Assets/Modelos/Texturas/Conjurador_pedra.png", 0.05f, true),
                ("Fragmentos", "Assets/Modelos/Texturas/Conjurador_pedra.png", 0.05f, true),
                ("Runa", "Assets/Modelos/Texturas/Conjurador_runa.png", 0.05f, false),
                ("Anel", "Assets/Modelos/Texturas/Conjurador_aneis.png", 0.20f, true),
                ("Simbolo", "Assets/Modelos/Texturas/Conjurador_simbolos.png", 0.05f, false)
            },
            // O que brilha: a runa Ansuz e os simbolos dos tres instrumentos (mesmo UV da textura principal: Clamp)
            Emissao = new[]
            {
                ("Runa", "Assets/Modelos/Texturas/Conjurador_runa_brilho.png"),
                ("Simbolo", "Assets/Modelos/Texturas/Conjurador_simbolos_brilho.png")
            }
        }
    };

    [MenuItem("Instrumentos/Gerar pacote")]
    public static void Gerar()
    {
        try
        {
            Executar();
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogError("[GerarPacote] FALHA: " + e);
            EditorApplication.Exit(1);
        }
    }

    private static void Executar()
    {
        AssetDatabase.Refresh();

        foreach (Modelo modelo in Modelos)
        {
            // Texturas: ladrilham (UV passa de 0 a 1), cor sRGB, sem compressao para manter o veio nitido
            foreach (var peca in modelo.Pecas)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(peca.textura);
                if (importer == null)
                    throw new Exception("Textura nao encontrada: " + peca.textura);

                importer.wrapMode = peca.ladrilha ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.maxTextureSize = 2048;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.sRGBTexture = true;
                importer.mipmapEnabled = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            // Mapas de emissao: mesmas regras da textura principal da peca (o UV e o mesmo)
            if (modelo.Emissao != null)
            {
                foreach (var brilhoPeca in modelo.Emissao)
                {
                    var importer = (TextureImporter)AssetImporter.GetAtPath(brilhoPeca.textura);
                    if (importer == null)
                        throw new Exception("Mapa de emissao nao encontrado: " + brilhoPeca.textura);

                    bool ladrilha = false;
                    foreach (var peca in modelo.Pecas)
                    {
                        if (peca.parteDoNome == brilhoPeca.parteDoNome)
                            ladrilha = peca.ladrilha;
                    }

                    importer.wrapMode = ladrilha ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                    importer.maxTextureSize = 2048;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.sRGBTexture = true;
                    importer.mipmapEnabled = true;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
            }

            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(modelo.Fbx);
            if (fbx == null)
                throw new Exception("FBX nao encontrado: " + modelo.Fbx);

            var instancia = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            instancia.name = modelo.Prefab;

            var materiais = new Dictionary<string, Material>();
            foreach (var peca in modelo.Pecas)
            {
                string emissao = null;
                if (modelo.Emissao != null)
                {
                    foreach (var brilhoPeca in modelo.Emissao)
                    {
                        if (brilhoPeca.parteDoNome == peca.parteDoNome)
                            emissao = brilhoPeca.textura;
                    }
                }

                Material m = CriarMaterial(modelo.Prefab + "_" + peca.parteDoNome, peca.textura, peca.brilho, emissao);
                materiais[peca.parteDoNome] = m;
            }

            int triangulos = 0;
            var limites = new Bounds();
            bool primeiro = true;

            foreach (var renderer in instancia.GetComponentsInChildren<MeshRenderer>(true))
            {
                string nome = renderer.gameObject.name;
                // O nome da peca contem a palavra da tabela; se mais de uma servir, vale a mais longa
                Material escolhido = null;
                int melhor = 0;
                foreach (var par in materiais)
                {
                    if (par.Key.Length > melhor && nome.IndexOf(par.Key, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        escolhido = par.Value;
                        melhor = par.Key.Length;
                    }
                }

                if (escolhido == null)
                    throw new Exception("Nenhum material para a peca: " + nome);

                var slots = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < slots.Length; i++) slots[i] = escolhido;
                renderer.sharedMaterials = slots;

                var filtro = renderer.GetComponent<MeshFilter>();
                if (filtro != null && filtro.sharedMesh != null)
                    triangulos += filtro.sharedMesh.triangles.Length / 3;

                if (primeiro) { limites = renderer.bounds; primeiro = false; }
                else limites.Encapsulate(renderer.bounds);

                Debug.Log("[GerarPacote] peca " + nome + " -> " + escolhido.name + " | slots " + slots.Length);
            }

            Debug.Log("[GerarPacote] " + modelo.Prefab + ": " + triangulos + " triangulos | tamanho "
                      + limites.size.ToString("F3") + " m | centro " + limites.center.ToString("F3")
                      + " | escala da raiz " + instancia.transform.localScale.ToString("F3")
                      + " | rotacao da raiz " + instancia.transform.localEulerAngles.ToString("F1"));

            string caminhoPrefab = "Assets/Prefabs/" + modelo.Prefab + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(instancia, caminhoPrefab);
            UnityEngine.Object.DestroyImmediate(instancia);

            AssetImporter.GetAtPath(caminhoPrefab).assetBundleName = NomePacote;
        }

        AssetDatabase.SaveAssets();

        string saida = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Pacotes"));
        Directory.CreateDirectory(saida);

        AssetBundleManifest manifesto = BuildPipeline.BuildAssetBundles(
            saida,
            BuildAssetBundleOptions.ChunkBasedCompression,
            BuildTarget.StandaloneWindows64);

        if (manifesto == null)
            throw new Exception("BuildAssetBundles devolveu nulo");

        foreach (string nome in manifesto.GetAllAssetBundles())
            Debug.Log("[GerarPacote] pacote gerado: " + Path.Combine(saida, nome) + " (" + new FileInfo(Path.Combine(saida, nome)).Length + " bytes)");
    }

    private static Material CriarMaterial(string nome, string caminhoTextura, float brilho, string caminhoEmissao = null)
    {
        // O mod troca o shader pelo do proprio jogo na hora de carregar; aqui basta o Standard como reserva
        var material = new Material(Shader.Find("Standard")) { name = nome };
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(caminhoTextura);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Glossiness", brilho);

        // O mapa de brilho vai junto no material; o mod le a textura e acende a peca (cor e intensidade ficam no codigo)
        if (!string.IsNullOrEmpty(caminhoEmissao))
        {
            material.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(caminhoEmissao));
            material.SetColor("_EmissionColor", Color.white);
            material.EnableKeyword("_EMISSION");
        }

        string caminho = "Assets/Materiais/" + nome + ".mat";
        AssetDatabase.DeleteAsset(caminho);
        AssetDatabase.CreateAsset(material, caminho);
        return AssetDatabase.LoadAssetAtPath<Material>(caminho);
    }
}
