# Arte e modelos 3D

Como os modelos e ícones chegam ao mod. Os arquivos ficam em `Arte\`.

## Fluxo dos modelos

1. **Blender** (`Arte\Modelos\*.blend`): Alaúde, Flauta, Tambor, Baqueta, Conjurador. Texturas em `Arte\Modelos\Texturas` (PNG).
2. **FBX** (`Arte\Modelos\Cantigas_Modelo_*.fbx`): a exportação de cada modelo. O nome do arquivo é o mesmo do prefab dentro do jogo: `Cantigas_Modelo_Lute`, `_Flute`, `_Drum`, `_Baqueta` e `_Conjurer`.
3. **Unity 6000.0.75f1**, sem abrir janela: `Arte\Unity\gerar_pacote.ps1` copia FBX e texturas para o projeto `C:\UnityProjetos\CantigasDeValhalla` (fora do OneDrive, a pasta `Library` pesa muitos GB), roda `GerarPacote.cs` e gera o AssetBundle. Precisa de login no Unity Hub.
4. O pacote vai para `Arte\Pacotes\instrumentos_modelos` e o `dotnet build` o **embute na DLL** (`Modelos/instrumentos_modelos`). Quem só quer compilar o mod não precisa de Blender nem de Unity.

## Convenções dos modelos

- A pose final (posição, rotação, tamanho, postura do corpo, ponto das costas) fica no código, em `Config\InstrumentConfig.cs`, não no modelo.
- Peças cujo nome contém `Gira`, `GiraX`, `GiraY`, `Rapido`, `Lento`, `Inv` ou `Flutua` são animadas em código (`Playback\ModelAnimator.cs`).
- O material é uma cópia do shader padrão do jogo (`ItemModels.MakeMaterial`). O Conjurador usa mapa de emissão (`Conjurador_runa_brilho.png`, `Conjurador_simbolos_brilho.png`) e o brilho pulsa em código (`RuneGlow`).
- Os itens soltos recebem um `BoxCollider` (`AddDropCollider`), senão caem no vazio.

## Ícones

`Arte\Icones\*.png` ficam embutidos na DLL (`Icones/<nome>`): itens (`Cantigas_Lute`, `_Flute`, `_Drum`, `_Conjurer`), roda de músicas (`Cantigas_Roda_*`), status dos bônus (`Cantigas_Buff_*`) e a habilidade (`Cantigas_Skill_Bardo`). O ícone do pacote do Thunderstore é `Thunderstore\icon.png` (256x256).

Os scripts que geravam os modelos e ícones não fazem parte deste repositório; os `.blend` e os PNG são a fonte.
