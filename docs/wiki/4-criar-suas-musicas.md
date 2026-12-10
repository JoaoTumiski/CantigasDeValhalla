Suas músicas são arquivos `.mid`. Elas tocam no modo **Ouvir** (o modo Conjurar usa só as do mod). O editor deste tutorial é o [Signal](https://signalmidi.app/edit), grátis, no navegador.

## 1. O que cada instrumento toca

| Instrumento | Papel | Notas |
|---|---|---|
| Flauta | melodia | D4 a C6, teclas brancas |
| Alaúde | acordes e acompanhamento | D4 a C6, teclas brancas |
| Tambor | percussão | faixa de bateria (canal 10) |

**Como o mod divide as faixas:**

- Com duas ou mais faixas de notas, a flauta toca a **mais aguda** e o alaúde toca **todas as outras**. Mantenha a melodia acima dos acordes.
- Com uma faixa só, com acordes, os agudos vão para a flauta e os graves para o alaúde.
- Com uma faixa só, sem acordes, os dois tocam tudo.

## 2. Notas e acordes

| Nota | Ré | Mi | Fá | Sol | Lá | Si | Dó |
|---|---|---|---|---|---|---|---|
| No Signal | D4 | E4 | F4 | G4 | A4 | B4 | C5 |
| Uma oitava acima | D5 | E5 | F5 | G5 | A5 | B5 | C6 |
| Tecla no jogo | L | K | J | H | P | O | I |

Nenhum instrumento tem acordes fixos: um acorde são notas colocadas no mesmo tempo. Estes cabem no mod:

| Acorde | Notas no Signal |
|---|---|
| Ré menor | D4 F4 A4 |
| Mi menor | E4 G4 B4 |
| Fá maior | F4 A4 C5 |
| Sol maior | G4 B4 D5 |
| Lá menor | A4 C5 E5 |
| Dó maior | C5 E5 G5 |
| Si diminuto | B4 D5 F5 |

- Nota fora de D4 a C6 muda de oitava sozinha (C4 vira C5).
- Tecla preta (sustenido ou bemol) é aproximada para uma branca. Usando só brancas, o mod não muda o tom.
- A **duração** da nota não conta: o som toca inteiro. O que vale é onde ela começa.

## 3. Montar a música no Signal

1. Abra o [editor](https://signalmidi.app/edit). A **Track 1** (canal 1) já vem pronta: será a melodia.
2. Ajuste o **BPM** na barra de baixo.
3. Clique na seta ao lado do nome da faixa para ver a lista e em **Add Track** para os acordes.
4. **Add Track** de novo, clique no nome do instrumento no topo, marque **Rhythm Track** e **OK**. A faixa vai para o canal 10: é o tambor.
5. Com o lápis (tecla `1`), clique na grade para pôr uma nota. **Botão direito apaga.** O número no canto superior direito muda o tamanho do passo da grade.
6. `Espaço` toca e pausa. `Enter` para.

## 4. Peças do tambor

| Nome no Signal | Linha | Tecla no jogo |
|---|---|---|
| Bass Drum, Rim Shot, Snare 1 | C2 a D2 | L |
| Claps, Snare 2, Acoustic Tom (F2) | D#2 a F2 | K |
| Acoustic Tom (G2, A2) | G2, A2 | J |
| Acoustic Tom (B2, C3) | B2, C3 | H |
| Acoustic Tom (D3) | D3 | P |

- Cada linha da tabela é **um mesmo som**. Para dois sons diferentes, use por exemplo Bass Drum (C2) e Snare 2 (E2).
- Chimbal e pratos são ignorados, assim como batidas muito fracas (Velocity abaixo de 40).
- Para não virar barulho, o mod tira batidas repetidas rápido demais: o mesmo som a cada 0,25 s no mínimo e até 5 batidas por segundo.

## 5. Exemplo de 4 compassos

BPM 100. Acordes no começo de cada compasso, quatro notas de melodia por compasso.

| Compasso | Alaúde (acorde) | Flauta (uma por tempo) |
|---|---|---|
| 1 | D4 F4 A4 | D5 F5 A5 F5 |
| 2 | F4 A4 C5 | C6 A5 F5 A5 |
| 3 | G4 B4 D5 | B5 G5 D5 G5 |
| 4 | D4 F4 A4 | A5 F5 D5 D5 |

Tambor: Bass Drum nos tempos 1 e 3, Snare 2 nos tempos 2 e 4.

## 6. Salvar e usar no jogo

1. **File → Save** (`Ctrl+S`) gera o `.mid`. Dê ao arquivo o nome que deve aparecer na roda.
2. Coloque em `BepInEx\plugins\<pasta do mod>\Songs\`. No gerenciador de mods, abra a pasta do perfil por **Settings → Browse profile folder**. A pasta `Songs` aparece depois que você abre a roda uma vez.
3. Abra a roda no modo **Ouvir** e escolha a música.

O tambor só mostra músicas que têm faixa de bateria. Para uma música ser de um instrumento só, ponha o arquivo em `Songs\Flute`, `Songs\Lute` ou `Songs\Drum` e use uma faixa só.

## 7. Editar uma música

**File → Open** (`Ctrl+O`) abre qualquer `.mid`. Com a ferramenta de seleção (tecla `2`) você seleciona notas, move com as setas, copia com `Ctrl+C`, cola com `Ctrl+V` e apaga com `Delete`. `Ctrl+Z` desfaz.

Se a música já tocou no jogo, salve com outro nome ou reinicie o jogo para ouvir a mudança.
