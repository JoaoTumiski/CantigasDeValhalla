# Cantigas de Valhalla

Toque flauta, alaúde e tambor em Valheim, ouça músicas em MIDI e vire o **bardo do grupo**: conjure uma música no ritmo certo e ganhe bônus de poção para você e para quem está por perto.

- Três instrumentos com modelo 3D próprio, seis níveis (um minério por bioma) e quatro qualidades.
- Roda de músicas no lugar da roda de emotes, com o **modo Ouvir** (a música toca sozinha) e o **modo Conjurar** (você aperta as teclas no ritmo, como em Guitar Hero).
- Dez músicas no mod, cada uma com seu bônus, e suporte a **seus próprios arquivos MIDI**.
- Habilidade nova, **Bardo**, que sobe ao conjurar e deixa os bônus mais fortes e mais longos.
- **Banda**: vários jogadores conjuram a mesma música juntos, cada um com seu instrumento, e o grupo ganha mais.
- **Conjurador de Canto**: uma orbe de runas que toca qualquer música por completo, sozinha, para ouvir.

## Requisitos

- Valheim 1.0
- [BepInExPack_Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/) 5.4.2351
- [Jotunn](https://thunderstore.io/c/valheim/p/ValheimModding/Jotunn/) 2.30.2

**Multiplayer:** todos os jogadores (e o servidor, se houver) precisam ter o mod, na mesma versão.

## Como usar

1. Faça um instrumento na bancada de trabalho e equipe na mão.
2. **Tocar livre:** as teclas `L K J H P O I` tocam as notas 1 a 7; `Shift` esquerdo toca a oitava alta. Não vale bônus, é só diversão. As teclas não funcionam enquanto você digita no chat ou está em algum menu.
3. **Roda de músicas:** segure a tecla de emote com o instrumento na mão. A roda tem:
   - **Modo Ouvir / Modo Conjurar**: alterna entre a música tocar sozinha e você tocar apertando as teclas.
   - **Parar**: para a música.
   - **Banda: ligado/desligado** (modo Conjurar): abre uma banda em vez de conjurar sozinho.
   - **Juntar-se**: entra na música ou na banda de alguém por perto.
   - As músicas, com um relógio e o tempo restante nas que estão em espera.

## Modo Ouvir

A música toca sozinha, repetindo até você parar. Cada instrumento toca a sua parte: a flauta fica com a melodia, o alaúde com o acompanhamento e o tambor com a percussão. Quem está por perto escuta. Não dá bônus.

No modo Ouvir você também pode tocar músicas MIDI suas (veja abaixo). Se alguém por perto está tocando uma música do mod, a roda mostra **Juntar-se** e você entra no ponto em que ela está, com o seu instrumento.

## Modo Conjurar e os bônus

Escolha uma música do mod e aperte as teclas quando as notas chegam à linha. Por padrão são `H J K L` (e `P` quando o instrumento usa 5 pistas); dá para trocar em **Configurações → Áudio → Teclas do ritmo**.

1. O painel mostra só a porcentagem de acertos e o tempo que falta.
2. Aos **20 segundos** a música está conjurada: o bônus é concedido a você e a todos num raio de 20 m. A música não precisa terminar.
3. A força do bônus vai de 0% (40% de acertos ou menos) a 100% (90% de acertos ou mais), em linha reta.
4. Cada música entra em **espera** depois do bônus (cerca de 2 a 3 minutos), e cada música tem a sua. A roda mostra o relógio.
5. Bônus de tipos diferentes se somam; do mesmo tipo vale o mais forte.

O instrumento perde 10 de durabilidade a cada conjuração que dá bônus (a durabilidade máxima é 200, mais 50 por qualidade) e pode ser consertado.

### Músicas e bônus (valores no nível 1 do instrumento, bônus cheio)

| Música | Bônus | Instrumentos |
|---|---|---|
| Canto de Odin | +20% de regeneração de stamina | todos |
| Marcha de Valhalla | +5 de armadura | todos |
| Fogueira do Salão | +4 de vida a cada 5 s | todos |
| Fúria de Berserker | +10 de dano cortante por ataque, mas -2,5 de armadura | todos |
| Tambores de Guerra | +18% de dano em todos os tipos | tambor |
| Manhã | +30% de regeneração de eitr e +1 de vida a cada 5 s | flauta |
| Remando para o Norte | +20% de força de remo e de vela do barco | todos |
| Na Sala do Rei da Montanha, Greensleeves, Ode à Alegria | Descanso musical: +15% de regeneração de stamina e +2 de vida a cada 5 s, por 2 minutos | todos (Greensleeves e Ode: alaúde) |

**Remando para o Norte** vale para o barco, não para o jogador: quem pilota só precisa estar a bordo, e os outros tocam. O bônus fica no barco até acabar.

## Níveis e qualidades dos instrumentos

O nível (1 a 6) é um item novo: a receita gasta o instrumento do nível anterior e o metal do bioma. Quanto maior o nível, mais forte o bônus, mais longo e com menos espera: de 60 s de duração e 180 s de espera no nível 1 a 90 s e 140 s no nível 6.

| Nível | Item | Onde faz | Receita |
|---|---|---|---|
| 1 | Flauta, Alaúde, Tambor | Bancada | ver abaixo |
| 2 | ... de Bronze | Forja | nível anterior + 4 Bronze + 2 do material |
| 3 | ... de Ferro | Forja nível 2 | nível anterior + 6 Ferro + 2 do material |
| 4 | ... de Prata | Forja nível 3 | nível anterior + 8 Prata + 2 do material |
| 5 | ... de Ferro Negro | Forja nível 4 | nível anterior + 10 Ferro Negro + 2 do material |
| 6 | ... de Flametal | Forja Negra | nível anterior + 10 Flametal + 2 do material |

O "material" é madeira nobre para a flauta e o alaúde, e restos de couro para o tambor.

**Receitas do nível 1** (bancada de trabalho):

| Instrumento | Receita |
|---|---|
| Flauta | 4 Madeira, 2 Resina |
| Alaúde | 6 Madeira, 4 Madeira nobre, 2 Resina |
| Tambor | 6 Madeira, 2 Couro de veado, 4 Fragmentos de osso |
| Conjurador de Canto | 1 Flauta, 1 Alaúde, 1 Tambor |

As **qualidades 1 a 4** (melhorias na bancada) aumentam a durabilidade e, em alguns níveis, reduzem o número de teclas do modo Conjurar (menos teclas é mais fácil: 5 pistas no início, 4 nas qualidades altas).

## Habilidade Bardo

Sobe a cada conjuração que dá bônus (proporcional à força do bônus; mais rápido em banda). Aparece na janela de habilidades do jogo e cai um pouco ao morrer, como as outras.

- **Valor:** +0,15% por nível em todos os bônus (+15% no nível 100).
- **Marcos:** nível 25 e 75: +5 s de duração; nível 50 e 100: +5% de valor.
- No nível 100: **+25% de valor** e **+10 s de duração**.

Ela não bloqueia nada: um jogador novo toca tudo desde o primeiro dia.

## Banda

No modo Conjurar, ligue **Banda** na roda e escolha uma música: você abre uma banda no chão ao seu redor. Outros jogadores a até 7 m veem **Juntar-se** na roda e entram com o instrumento que têm na mão. Só quem abriu inicia (tecla `U`, `Backspace` cancela), e todos começam juntos com a contagem. Você também pode iniciar sozinho.

- O bônus de um grupo é maior: o nível do grupo é o do melhor instrumento mais 25% do nível de cada instrumento diferente e 10% de cada repetido, com teto de +40% sobre o bônus de um músico só.
- A porcentagem de acertos do grupo é a média dos músicos.
- Quem entra depois do início espera a próxima banda.

## Conjurador de Canto

Um item de mão que reúne flauta, alaúde e tambor. Toca qualquer música (inclusive os seus MIDIs) por completo e sozinho, com um efeito de energia saindo da orbe. Serve só para ouvir: não tem modo Conjurar, bônus nem espera, e não se desgasta. Quem está por perto escuta sem precisar ter o arquivo da música; quem tem o mesmo arquivo vê **Juntar-se** na roda.

## Seus próprios MIDIs

Coloque arquivos `.mid` na pasta `Songs` ao lado da DLL do mod:

```
Valheim\BepInEx\plugins\<pasta do mod>\Songs\
```

Eles aparecem na roda do **modo Ouvir** (o modo Conjurar usa só as músicas do mod). O nome vem do arquivo. Subpastas `Lute`, `Flute` e `Drum` deixam a música exclusiva desse instrumento.

**Dicas:** procure MIDIs com vários instrumentos e, de preferência, com bateria (canal 10). O mod escolhe sozinho a transposição que deixa mais notas nas teclas brancas (os sons vão de D4 a C6, sem sustenidos), reparte as vozes entre flauta e alaúde e simplifica a percussão para tambor de guerra. Por isso o tambor só aparece na roda para MIDIs que tenham bateria.

## Configuração

Depois da primeira execução, o arquivo `BepInEx\config\babayaga.cantigasdevalhalla.cfg` guarda só preferências suas: teclas das notas e do ritmo, tecla da banda, canto do painel, janela de acerto e ajuste de tempo do ritmo, repetição das músicas e volumes. O volume geral e as teclas do ritmo também ficam em **Configurações → Áudio**. O balanceamento dos bônus é fixo, igual para todos.

## Limitações conhecidas

- Só teclas brancas: sustenidos e bemóis são aproximados para a tecla branca mais próxima.
- MIDIs com tempo em SMPTE não são suportados.
- Versão inicial: o multiplayer e o balanceamento ainda estão sendo testados com grupos. Se achar algo estranho, abra uma issue ou avise.
- Para ver o console de BepInEx no jogo, ative-o em `BepInEx\config\BepInEx.cfg`.

## Licença

- **Código-fonte:** MIT (arquivo `LICENSE`).
- **Assets** (modelos 3D, texturas, ícones, sons dos instrumentos e as músicas MIDI originais): todos os direitos reservados (arquivo `LICENSE-ASSETS.md`). Não podem ser copiados, redistribuídos nem reutilizados sem permissão por escrito do autor; instalar e usar o mod é livre.

## Créditos das músicas

| Música | Origem | Licença |
|---|---|---|
| Marcha de Valhalla, Fogueira do Salão, Remando para o Norte, Canto de Odin, Fúria de Berserker, Tambores de Guerra | Composições originais feitas para o mod | |
| Na Sala do Rei da Montanha (Grieg, op. 46 nº 4, 1875) | [Mutopia Project, peça 1888](https://www.mutopiaproject.org/cgibin/piece-info.cgi?id=1888) | Public Domain |
| Greensleeves (tradicional, edição para alaúde) | [Mutopia Project, peça 109](https://www.mutopiaproject.org/cgibin/piece-info.cgi?id=109) | Public Domain |
| Ode à Alegria (Beethoven, 1824) | Escrita para o mod a partir da melodia original | Domínio público |
| Manhã (tema de Grieg, Peer Gynt, 1875) | Escrita para o mod, pode divergir um pouco da partitura | Tema de domínio público |

Os modelos 3D e os ícones do mod foram feitos para ele.
