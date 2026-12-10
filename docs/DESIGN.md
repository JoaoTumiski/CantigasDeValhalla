# Design do Bardo

Decisões de balanceamento do mod. Os valores são fixos, iguais para todos os jogadores, e ficam em `Config\InstrumentConfig.cs`.

## Princípios

- Qualquer jogador pode ser bardo. Tocar uma música dá um bônus de poção (curto e com espera) a quem está por perto, inclusive a quem toca.
- Ouvir e tocar livre não dão bônus, só som, efeito visual e a música do jogo silenciada. Um bônus passivo, sem esforço nem espera, tiraria o sentido dos outros.
- Quem progride (habilidade, nível do instrumento, banda) fica mais forte, mas nada fica bloqueado para o jogador novo.

## Modo Conjurar

1. 4 ou 5 pistas, conforme o nível e a qualidade do instrumento, com a música inteira.
2. Durante 20 s o painel mostra só a porcentagem de acertos e o tempo restante.
3. Aos 20 s o bônus é concedido e o jogo mostra "Conjurado!", "Em espera" ou "Sem bônus". Errar depois não muda nada.
4. Recebem o bônus o bardo e todos a até 20 m.
5. A espera é por música e não aparece na barra de status de quem recebe, só na roda de quem toca.

A força do bônus é uma reta entre 40% de acertos (0%) e 90% (100%). Com menos de 5 notas julgadas, é zero.

## Duração e espera

| Nível | 1 | 2 | 3 | 4 | 5 | 6 |
|---|---|---|---|---|---|---|
| Duração | 60 s | 66 s | 72 s | 78 s | 84 s | 90 s |
| Espera | 180 s | 172 s | 164 s | 156 s | 148 s | 140 s |
| Tempo com bônus | 33% | 38% | 44% | 50% | 57% | 64% |

- Remando para o Norte dura de 5 min (nível 1) a 7,5 min (nível 6).
- Bônus de tipos diferentes se somam. Do mesmo tipo vale o mais forte, e a duração se renova.
- Descanso musical (Rei da Montanha, Greensleeves, Ode à Alegria): 2 min fixos, com a mesma espera.

## Bônus por música (cheio)

| Música | Nível 1 | 2 | 3 | 4 | 5 | 6 |
|---|---|---|---|---|---|---|
| Fúria de Berserker: dano cortante por ataque | +10 | +16 | +22 | +28 | +34 | +40 |
| Tambores de Guerra: dano em todos os tipos | +18% | +19% | +20% | +22% | +23% | +24% |
| Marcha de Valhalla: armadura | +5 | +9 | +13 | +18 | +22 | +26 |
| Fogueira do Salão: vida a cada 5 s | +4 | +6 | +8 | +9 | +11 | +13 |
| Canto de Odin: regeneração de stamina | +20% | +24% | +28% | +32% | +36% | +40% |
| Remando para o Norte: remo e vela | +20% | +25% | +30% | +35% | +40% | +45% |
| Manhã: regeneração de eitr e vida a cada 5 s | +30%, +1 | +35%, +1,4 | +40%, +1,8 | +45%, +2,2 | +50%, +2,6 | +55%, +3 |
| Descanso musical: stamina e vida a cada 5 s | +15%, +2 | | | | | |

- A Fúria de Berserker cobra armadura negativa (de -2,5 a -13), que aproxima "receber mais dano".
- A cura é periódica porque a regeneração de vida do jogo depende de comida: sem comida, um multiplicador não faria nada.

### Barco

- Remo e vela crescem juntos. A vela só rende com vento a favor; o remo funciona sempre.
- O bônus fica gravado no barco, porque a física é calculada pelo dono dele, que nem sempre é quem pilota.
- Com dois bardos, vale o mais forte.

## Banda

- Nível do grupo: o maior nível, mais 25% do nível de cada instrumento diferente e 10% de cada repetido, com teto de +40%. A porcentagem de acertos é a média.
- O anfitrião pode iniciar sozinho. Só ele inicia (tecla `U`, `Backspace` cancela), e ninguém entra depois.
- Se o anfitrião sair antes dos 20 s, a sessão acaba e ninguém ganha nem entra em espera.
- Quem sai antes do bônus fica sem ele, não entra em espera e não conta na média.
- A entrada é até 7 m do anfitrião.

## Habilidade Bardo

- Sobe só no modo Conjurar, quando a conjuração dá bônus, em proporção à força. Em banda sobe 25% mais rápido por músico, até 50%.
- Cada conjuração cheia vale 40 pontos e o jogo pede `N^1,5 × 0,5 + 0,5` pontos do nível N para o seguinte: o nível 25 sai em cerca de 17 conjurações e o 50 em cerca de 90.
- +0,15% de valor por nível, +5 s de duração nos níveis 25 e 75 e +5% de valor nos níveis 50 e 100. A espera e o alcance não mudam.
- Com a habilidade 100, o tempo com bônus no nível 6 vai de 64% para 71%.

## Níveis e qualidades

- Cada nível é um item próprio, porque a aba de melhorias do jogo exige os mesmos materiais em todos os níveis e não permitiria um metal por bioma.
- As qualidades 1 a 4 aumentam a durabilidade (200 + 50 por qualidade) e reduzem o número de teclas.
- Cada conjuração com bônus gasta 10 de durabilidade.
- O nível 6 usa `FlametalNew` (o jogo marca `Flametal` como antigo).

## Notas técnicas

- O jogo transmite só dois números por efeito de status: o nível do instrumento e a duração extra vão juntos em um, e a força do bônus no outro.
- Rede: `NetworkCompatibility(EveryoneMustHaveMod, Minor)`. Mudança no formato de uma mensagem pede nova versão menor.
