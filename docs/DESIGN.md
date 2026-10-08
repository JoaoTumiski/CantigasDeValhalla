# Design do Bardo

As decisões de balanceamento do mod e o porquê delas. Os números são uma **primeira calibragem** e ainda não foram ajustados jogando; todos vivem no código (`Config\InstrumentConfig.cs`, valores fixos iguais para todos os jogadores). O que falta testar está em `CHECKLIST.md`.

## Princípios

- Qualquer jogador pode ser bardo. Tocar uma música dá um **bônus de poção** (curto, com espera) a quem está por perto, inclusive a quem toca.
- **Ouvir e tocar livre não dão bônus.** Só há som, runas e a música de fundo do Valheim sendo silenciada (precisa de 5 notas em 8 s, para uma nota solta não contar). Um descanso passivo, sem esforço nem espera, ficava mais forte que os bônus e os tornava inúteis.
- O jogador novo toca tudo desde o primeiro dia. Quem progride (habilidade, nível do instrumento, banda) fica mais forte, não mais liberado.

## Modo Conjurar

1. 4 ou 5 pistas (pelo nível e pela qualidade do instrumento), com a música original inteira.
2. Durante **20 s** o painel mostra só a porcentagem de acertos e o tempo restante. O bônus é calculado por fora.
3. Aos 20 s o bônus é concedido e a mensagem do jogo mostra "Conjurado!" com os bônus (ou "Em espera", ou "Sem bônus"). Errar depois não muda nada, e a música não precisa terminar.
4. O bardo e todos a até 20 m recebem o bônus.
5. A **espera é por música** e invisível na barra de status (para não poluir quem recebe). Só aparece na roda, para quem toca: relógio no lugar do ícone e tempo no nome. Música em espera não inicia o modo Conjurar.

**Força do bônus:** reta entre 40% de acertos (0%) e 90% (100%). Com menos de 5 notas julgadas, 0.

## Duração, espera e nível do instrumento

| Nível | 1 | 2 | 3 | 4 | 5 | 6 |
|---|---|---|---|---|---|---|
| Duração | 60 s | 66 s | 72 s | 78 s | 84 s | 90 s |
| Espera | 180 s | 172 s | 164 s | 156 s | 148 s | 140 s |
| Tempo com bônus | 33% | 38% | 44% | 50% | 57% | 64% |

- Músicas de **viagem** (Remando para o Norte): 5 min no nível 1 a 7,5 min no nível 6.
- Bônus de tipos diferentes se somam; do mesmo tipo vale o mais forte e só renova a duração. A espera é do bardo que tocou, a partir do momento em que o bônus é concedido.
- Descanso musical (Rei da Montanha, Greensleeves, Ode à Alegria): 2 min fixos, sem nível, com a mesma espera.

## Bônus por música (bônus cheio)

| Música | Nível 1 | 2 | 3 | 4 | 5 | 6 |
|---|---|---|---|---|---|---|
| **Fúria de Berserker**: dano cortante somado por ataque (cerca de +25% do dano típico). Custo: armadura negativa, que aproxima "mais dano recebido" (o jogo não tem isso em %): -2,5 a -13 | +10 | +16 | +22 | +28 | +34 | +40 |
| **Tambores de Guerra**: dano em todos os tipos | +18% | +19% | +20% | +22% | +23% | +24% |
| **Marcha de Valhalla**: armadura (cerca de -20% de dano recebido) | +5 | +9 | +13 | +18 | +22 | +26 |
| **Fogueira do Salão**: cura a cada 5 s | +4 | +6 | +8 | +9 | +11 | +13 |
| **Canto de Odin**: regeneração de stamina | +20% | +24% | +28% | +32% | +36% | +40% |
| **Remando para o Norte**: força de remo e de vela do barco | +20% | +25% | +30% | +35% | +40% | +45% |
| **Manhã** (flauta): regeneração de eitr e cura a cada 5 s | +30%, +1 | +35%, +1,4 | +40%, +1,8 | +45%, +2,2 | +50%, +2,6 | +55%, +3 |
| **Descanso musical**: regeneração de stamina e cura a cada 5 s | +15%, +2 (sem nível) | | | | | |

A cura é periódica (a cada 5 s) porque a regeneração de vida do jogo vem da comida: sem comida, um multiplicador não faz nada.

### Barco

- Força de remo (`m_backwardForce`) e de vela (`m_sailForceFactor`) crescem juntas. A vela só rende com vento a favor e vela aberta; o remo funciona sempre.
- **Quem pilota só recebe o bônus; os outros a bordo tocam**, ou o grupo toca antes de embarcar.
- **O bônus fica no barco, não no jogador.** Quem calcula a física é o "dono" do barco, que não é necessariamente quem pilota. O barco guarda no próprio dado quanto bônus tem e até quando; quem tem o efeito e está a bordo avisa o barco a cada segundo.
- Dois bardos com forças diferentes: vale o mais forte.

## Banda (grupo)

- Nível do grupo = o maior nível + 25% do nível de cada instrumento **diferente** que se junta + 10% de cada repetido. Teto de **+40%** sobre o bônus de um músico só. A porcentagem de acertos do grupo é a média.
- Sem mínimo de jogadores: o anfitrião pode iniciar sozinho.
- Só quem abriu inicia (tecla `U`; `Backspace` cancela). Todos começam juntos com contagem 3-2-1. Ninguém entra depois do início.
- Aos 20 s todos conjuram ao mesmo tempo.
- Anfitrião sai antes dos 20 s: a sessão acaba, ninguém ganha o bônus nem entra em espera. Sai depois: quem toca continua.
- Quem sai no meio antes do bônus perde o bônus, não entra em espera e não conta na média.
- Todos que estavam tocando no momento do bônus entram em espera daquela música.
- Quem se afasta mais que a distância de saída antes do início sai sozinho. Entrada: até 7 m do anfitrião (o campo desenhado no chão tem esse raio).

## Habilidade Bardo (0 a 100)

- Sobe **só no modo Conjurar** e só quando a conjuração dá bônus, proporcional à força (força 100% vale 1 conjuração cheia). Em banda sobe +25% por outro músico, até +50%. A espera de cada música limita o abuso. Cai um pouco ao morrer (comportamento padrão do jogo).
- Ritmo (40 pontos por conjuração cheia; o jogo gasta `N^1,5 × 0,5 + 0,5` pontos do nível N para N+1): nível 10 ≈ 2 conjurações, 25 ≈ 17, 50 ≈ 90, 75 ≈ 250, 100 ≈ 500.
- **Valor:** +0,15% por nível em todos os bônus (+15% no 100).
- **Marcos:** níveis 25 e 75: +5 s de duração; níveis 50 e 100: +5% de valor. No 100: **+25% de valor** e **+10 s de duração**. A espera e o alcance não mudam.
- Aparece na janela de habilidades do jogo e no texto do instrumento ("Bardo nível N" e o próximo marco). Nada fixo na tela.
- Com a habilidade 100, o tempo com bônus no nível 6 sobe de 64% para 71%. Se os amigos acharem demais, o caminho mais simples é diminuir a duração por nível do instrumento, e não tirar a habilidade.

## Níveis e qualidades dos instrumentos

- Cada nível (1 a 6) é um **item próprio**: a receita gasta o instrumento do nível anterior e o metal do bioma (Bronze, Ferro, Prata, Ferro Negro, Flametal) mais 2 do material do instrumento. A aba de melhorias do jogo exige os mesmos materiais em todos os níveis, então não serve para "um minério por bioma".
- As **qualidades 1 a 4** são as melhorias da bancada: durabilidade (200 + 50 por qualidade) e menos teclas.
- O nível do instrumento e a habilidade são do jogador que conjura (o instrumento na mão).
- Cada conjuração com bônus gasta 10 de durabilidade.
- Flametal: o jogo tem `Flametal` e `FlametalNew`; os textos marcam o primeiro como "old", então usamos `FlametalNew`. Não há metal específico do Deep North.

## Notas técnicas

- Todo efeito de status tem duração (`m_ttl`) e espera (`m_cooldown`). O jogo só deixa passar dois números por efeito na rede: o nível do instrumento e a duração extra da habilidade vão juntos em um, e a força do bônus no outro.
- Efeitos de status somam dano por ataque (`ModifyAttack`), mexem em regeneração de stamina e eitr, armadura e outros.
- Rede: `NetworkCompatibility(EveryoneMustHaveMod, Minor)`. Mudou o formato de uma mensagem de rede, suba a versão menor.
