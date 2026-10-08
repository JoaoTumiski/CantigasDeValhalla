# Checklist: o que ainda falta validar

Só entra aqui o que **ainda não foi confirmado**. A v1.0 foi testada no jogo (um jogador e multiplayer) e está aprovada; o resto depende de uso prolongado ou de decisões de publicação.

Legenda: `[ ]` a testar, `[?]` decidir ou validar (não é teste de jogo).

## 1. Calibragem (depois dos testes longos)

Todos os números estão no código (`Config\InstrumentConfig.cs`). O racional está em `docs\DESIGN.md`.

- [ ] Valores de dano, armadura e vida contra o Valheim 1.0; aparar uns 15% nos níveis altos, porque o tempo com bônus passa de 33% para 64% (71% com habilidade 100).
- [ ] Berserker (armadura negativa como custo), Manhã (eitr) e barco (+20% a +45%).
- [ ] Janela de acerto (`HitWindow`), ajuste de tempo (`Offset`) e os limites de 40% e 90% de acertos.
- [ ] Teclas por qualidade (`LanesByQuality`).
- [ ] Ritmo de subida da habilidade Bardo em uso longo (meta: nível 25 em cerca de 17 conjurações cheias, nível 50 em cerca de 90).

## 2. Publicação

- [?] Repositório no GitHub: https://github.com/JoaoTumiski/Cantigas-de-Valhalla (código em MIT, assets com todos os direitos reservados).
- [?] Aprovar a descrição do `Thunderstore\manifest.json`. O `website_url` fica vazio até existir um site.
- [?] Quando for publicar no Thunderstore: rodar `Thunderstore\empacotar.ps1` e conferir a página (ícone, README, dependências).
- [?] Opcional: registrar o programa (e o nome) no INPI.

## Ideias para depois

- Editor/gerador de mapas de ritmo próprios.
- Modo Ensaio (praticar uma música sem bônus). Há um protótipo em `Cantigas_descartados\Ideias` (fora do repositório).
- Mais de 6 níveis, se surgir um metal novo no jogo.
- Comandos de teste de volta, só se forem necessários e fora do pacote publicado.
- Screenshots ou GIFs para o README e para a página do Thunderstore.
