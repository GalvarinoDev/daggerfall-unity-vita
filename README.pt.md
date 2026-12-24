# Daggerfall Unity Vita

[English](README.md) | [Deutsch](README.de.md) | [Español](README.es.md) | [Français](README.fr.md) | [Italiano](README.it.md) | Português | [Русский](README.ru.md) | [中文](README.zh.md)

*Este README foi traduzido do inglês com IA. Em caso de dúvida, vale a [versão em inglês](README.md). Só este README foi traduzido com IA: o jogo usa a tradução feita pelos tradutores do Daggerfall Unity, veja [Traduções](#traduções).*

<p align="center"><img src="./.github/images/intro.png"></p>

Este é um port de [Daggerfall Unity](https://github.com/Interkarma/daggerfall-unity), a recriação de código aberto de The Elder Scrolls II: Daggerfall, para o *PS Vita*.

O port roda no próprio player Unity do Vita, então nada é emulado. Passei o código do upstream para o Unity 2018.2.19f1 e compilo com IL2CPP. O jogo roda na resolução nativa de 960x544. Quase todos os dados do jogo são convertidos num PC em pacotes feitos para o Vita e vão dentro do VPK, o que reduz o tempo de carregamento e o uso de memória.

É uma versão alfa, então espere bugs. Faça backup dos seus saves antes de atualizar.

## Novidades

### v.0.5.1-alpha

- Com Tela de toque desligada, um dedo na tela frontal não move mais a câmera e um toque no touchpad traseiro não faz mais você se agachar.
- Você pode ligar e desligar Tela de toque na lista de opções do menu de pausa.
- A música que toca enquanto o jogo inicia voltou a ser uma gravação, porque na 0.5.0 ela podia soar picotada.

<details>
<summary>Versões anteriores</summary>

### v.0.5.0-alpha

- Um só VPK (`DFU.vpk`, cerca de 125 MB) para todos os idiomas. A primeira abertura pergunta o seu, e depois você troca no launcher ou no menu de pausa. Seus saves mudam junto.
- O russo é novo, com a tradução de Jagget. O chinês agora usa a tradução, as imagens e a fonte do Pack Rat, e as imagens dos menus voltaram a ter letreiros em cada idioma.
- Os personagens aleatórios das missões não têm mais todos o mesmo nome, e quem dá a missão te paga quando você volta. Obrigado a DownTriangle e fatherfigure.
- Corrigidos uma tela preta ao sair de um prédio, saves dentro de cidades com mods que não carregavam e uma espera de 5 a 10 minutos na tela inicial em algumas redes. Obrigado a DownTriangle, fatherfigure e Jsjsjdjdusie.
- O estilo do HUD e outras configurações não voltam mais ao padrão a cada abertura. Obrigado a snoman_003 e DownTriangle.
- O teclado do sistema abre no seu idioma, e os enigmas e o guarda do palácio aceitam respostas em todos os idiomas.
- Follow Road no menu de transporte (segure Círculo), com ou sem Dragon Rider.
- Novo mod opcional: Daggerfall Dungeon Variety, de demifiend000.
- Nova configuração Tela sensível ao toque, o console com o teclado do sistema, e o mapa automático gira com L e R.
- A música toca a partir das músicas MIDI do próprio jogo, e o código está em dia com o Daggerfall Unity mais recente.

### v.0.4.3-alpha

- Corrigida a morte logo depois do reinício que o jogo faz para liberar memória. O carregamento seguinte rodava sem pausa, então você podia se afogar antes de a cidade terminar de ser construída. Obrigado ao DownTriangle pelo aviso.
- No reinício por memória, a tela de carregamento continua aparecendo, tirando uma piscada curta. Antes a tela ficava preta por uns 15 segundos.
- A distância do terreno fica limitada a 1 no Vita, porque valores maiores esgotavam a memória com mods. Obrigado ao energy_underthesun pelo relatório do travamento.
- O tema da tela de título toca enquanto o motor carrega.
- Nova opção no menu de pausa: um toque para cima no direcional pode abrir o mapa automático em vez do mapa de viagem. Segurar abre o outro.

### v.0.4.2-alpha

- Corrigido um travamento nas cidades depois de muitas compras: a imagem parava, mas a música continuava. Os menus deixavam texturas pequenas para trás, e liberar mais de mil de uma vez travava o Vita. Obrigado ao DownTriangle pelo aviso.
- O estilo de HUD que você escolhe com Select fica salvo entre as sessões.
- O anel de ações tem uma opção Estado que abre o estado do seu personagem.
- Só a versão da Steam de Daggerfall funciona. As versões da GOG e em CD não.

### v.0.4.1-alpha

- Chinês: o texto pequeno do menu rápido, do anel de ações, da janela de estilo do HUD, da janela de efeitos e da janela de controles não perde mais traços, e as informações do item no inventário agora ficam numa caixa com moldura abaixo do retrato. Os textos de ajuda longos da criação de personagem voltam a caber na tela, e o botão de concluir aparece. Obrigado a Lin pelos avisos.
- As rochas e montanhas do World of Daggerfall voltaram. Estavam faltando desde a 0.3.x.
- SphincterVision Snowless Swamp and Jungle (asphinctersayswhat) substitui a opção sem neve que fiz para o Vita: no inverno, pântanos e selvas mantêm o chão e as construções sem neve, e lá chove em vez de nevar. Se você usava a opção antiga, ative o novo mod em Mods.
- VPK menor: o código de testes não vem mais com o jogo.

### v.0.4.0-alpha

- Controles novos. Segure L para um menu rápido com suas armas, feitiços e itens, e segure baixo no direcional para um anel de ações com Conversar, Info, Agarrar, Roubar, Descansar e os mapas. Esquerda e direita no direcional guardam quatro atalhos. Veja [Controles](#controles). O manual na LiveArea também mostra o novo esquema.
- Os botões do Dragon Rider mudaram para combinar: R dispara um raio, e um toque em L dá uma batida de asas de velocidade. Veja [Controles do Dragon Rider](#controles-do-dragon-rider).
- VPK em português (Brasil, `DFU-pt.vpk`), traduzido pela Equipe Adaga.
- Mais rápido com mods: média de 56 FPS em vez de 49 nas mesmas 46 paradas, e todas as telas de carregamento somadas levam 85 s em vez de 150 s. Veja [Desempenho](#desempenho).
- 50 mudanças do Daggerfall Unity (upstream) incorporadas.
- Corrigido um travamento que acontecia ao lançar os mesmos feitiços várias vezes seguidas com muitos efeitos ativos.
- Dragon Rider: carregar um save feito em pleno voo coloca você de volta na mesma altura acima do chão.
- Árvores longe demais para serem vistas não são mais desenhadas, o que deixa as florestas mais rápidas.
- A sensibilidade da visão é maior por padrão. Dá para mudar no menu de pausa.

### v.0.3.2-alpha

Chinês, dois mods novos, um novo esquema do direcional e algumas correções.

- VPK em chinês (`DFU-zh.vpk`), traduzido por Czy2007.
- Dois mods novos, os dois desligados por padrão: Dragon Rider (relentlessp0sitivity e Kamer) e Travel Options (Hazelnut). Ligue pelo botão Mods na tela de configuração. Eles pesam no Vita e podem baixar a taxa de quadros. Veja [Controles do Dragon Rider](#controles-do-dragon-rider).
- No VPK chinês, as mensagens do Dragon Rider e a missão dele, The Stolen Egg, estão em chinês. As falas que o tradutor não cobriu ficam em inglês.
- Mensagens longas no topo da tela quebram para uma segunda linha em vez de sair pelas duas bordas.
- Direita no direcional abre o mapa de viagem, segurar abre o mapa automático, e baixo agacha ou levanta. Tocar o touchpad traseiro também continua agachando.
- No zoom mais próximo do mapa de viagem, o cursor escolhe o lugar para onde aponta, e não um algumas linhas abaixo.
- Com Dynamic Skies, a caixa clara em volta das luas sumiu, e os morros distantes no horizonte voltam a ser desenhados na frente de uma lua nascendo.

### v.0.3.1-alpha

Correções para as versões traduzidas e uma opção de taxa de quadros.

- Nova opção Taxa de quadros no menu de pausa: trave o jogo em 30 FPS para um ritmo uniforme, ou deixe livre.
- Rápido agora é a velocidade CPU/GPU padrão. Tirei o modo "Rápido, sem Wi-Fi" porque o Wi-Fi podia continuar desligado depois de sair do jogo. Se você tinha escolhido esse modo, agora fica com Rápido.
- Sair no menu de pausa agora sempre volta para a tela de título. Para fechar o jogo, use o botão PS.
- Janelas traduzidas não mostram mais pontos de interrogação perdidos, e linhas longas ficam na tela.
- Letras acentuadas na fonte pequena da interface não ficam mais abaixo da linha.
- Espanhol: imagens de menu refeitas, um título em espanhol no mapa de raças e correções em livros, perguntas de classe e alguns erros de digitação.

### v.0.3.0-alpha

Mods embutidos e mais quatro idiomas.

- Francês, alemão, italiano e espanhol, um VPK por idioma. Menus, livros, missões, diálogos, o mapa, imagens e legendas dos vídeos estão traduzidos.
- 21 mods embutidos no port, todos desligados até você ligar pelo botão Mods na tela de configuração. Veja [Mods](#mods).
- A tela de configuração abre na primeira vez que o jogo roda, para os jogadores novos acharem o botão Mods.
- Rótulos traduzidos longos encolhem para caber na caixa.
- Corrigida uma faixa cor de água em encostas distantes com World of Daggerfall - Terrain ligado.
- A página de configurações de vídeo não coloca mais Taxa de quadros em cima do botão Fechar.

### v.0.2.0-alpha

Principalmente um jogo mais fluido: as cidades são montadas aos poucos enquanto você anda, cidadãos escondidos param de se mexer, as músicas repetem sem travar, menos engasgos da coleta de lixo e uma câmera mais suave.

### v.0.1.0-alpha

- Primeira versão.

</details>

## Aviso

Daggerfall Unity Vita é um projeto de fãs não oficial. Não tem ligação com a Bethesda Softworks, a Sony ou a Unity, nem é endossado por elas.

Você precisa da sua própria cópia de Daggerfall para jogar. O Daggerfall de DOS é grátis na [Steam](https://store.steampowered.com/app/1812390/The_Elder_Scrolls_II_Daggerfall/). Só a versão da Steam funciona. As versões da GOG e em CD não.

Por favor, relate os bugs deste port aqui, não para a equipe do Daggerfall Unity.

## Instalação

Você precisa de um Vita com HENkaku ou Enso e o [VitaShell](https://github.com/TheOfficialFloW/VitaShell/releases) instalado, e cerca de 1 GB livres em `ux0:` para a instalação. O jogo e seus dados ocupam cerca de 0,8 GB depois que você apaga o VPK.

- Baixe `DFU.vpk` da página de [Releases](https://github.com/GalvarinoDev/daggerfall-unity-vita/releases) e instale com o VitaShell. Ele traz todos os idiomas: a primeira abertura pergunta o seu, e o botão de idioma do launcher ou o menu de pausa trocam depois. Se você tinha uma versão anterior, em qualquer idioma, instale por cima: seus saves e configurações ficam.
- Instale o Daggerfall de DOS no seu PC. Na Steam, a pasta de que você precisa é `DF/DAGGER/ARENA2`, dentro da pasta de instalação do jogo.
- Copie a pasta `ARENA2` inteira para o Vita, para ficar assim:

```
ux0:data/DaggerfallUnity/ARENA2
```

- Abra o jogo pela LiveArea. O carregamento do motor pode levar cerca de um minuto.

O manual original de 1996 vem junto. Abra com o botão Manual na tela LiveArea do jogo. Ele também traz as páginas do próprio port em cada idioma e o manual italiano completo.

O jogo guarda os saves e as configurações em `ux0:data/DaggerfallUnity/UserData`.

## Controles

<p align="center"><img src="./.github/images/controls-pt.png"></p>
<p align="center"><img src="./.github/images/menus-pt.png"></p>
<p align="center"><img src="./.github/images/rings-pt.png"></p>

Um jogo novo começa com o HUD escondido. Segure Select para escolher um estilo de HUD, vá para a esquerda ou a direita para escolher um e solte. O jogo lembra a sua escolha. Numa caixa de texto, Triângulo abre o teclado do sistema de novo.

### Menu rápido (segurar L)

Segure L para abrir um anel com suas armas, feitiços e itens. Aponte para uma casa com o analógico direito e aperte R para trocar entre Armas, Feitiços e Itens. Se uma página tiver mais de oito coisas, cima e baixo no direcional mostram o resto. Solte L para fechar.

- Armas: X coloca a arma na mão direita e Quadrado na esquerda. Apertar o mesmo botão de novo tira a arma. A casa Trocar de mão troca as duas.
- Feitiços: X lança o feitiço. Quadrado faz dele o seu feitiço do L, que a partir daí você lança com um toque em L. A casa Livro de feitiços abre o livro de feitiços.
- Itens: X usa uma poção ou item mágico. Quadrado num item mágico coloca o poder dele no L.
- Atalhos: em qualquer página, toque esquerda ou direita no direcional para pôr a casa no atalho 1 ou 2, ou segure para o 3 ou o 4. Jogando, os mesmos toques e segurões usam os atalhos: feitiços são lançados, armas sacadas e poções bebidas.

Por padrão o jogo pausa enquanto o anel está aberto. Dá para mudar para tempo real ou câmera lenta em Menu rápido, no menu de pausa.

### Anel de ações (segurar baixo no direcional)

Segure baixo no direcional para um segundo anel com Conversar, Info, Agarrar, Roubar, Descansar, Ficha do personagem, o mapa de viagem e o mapa automático. Aponte para um com o analógico direito e solte o baixo para escolher. Um toque rápido para baixo continua agachando ou levantando.

### Controles do Dragon Rider

Só valem se você ligar o mod Dragon Rider (ele vem desligado). Sem ele, os botões funcionam como mostrado acima.

- Ative seu dragão no modo Roubar ou Agarrar para montar, ou no modo Conversar para mandar ele seguir, esperar ou pegar uma gema. Também dá para montar e desmontar pelo menu de transporte (segurar Círculo).
- R dispara um raio do elemento do seu dragão. Toque em L para uma batida de asas de velocidade e continue tocando para manter. Segurar L continua abrindo o menu rápido.
- Triângulo sobe e X mergulha.
- Toque baixo no direcional para alternar entre pairar e voar.
- Dê um tranco forte no analógico esquerdo para o lado para desviar. Dois trancos fazem um parafuso.

## Mods

O Vita não consegue carregar os arquivos `.dfmod` de PC, então cada mod é convertido para ele. Ligue os mods pelo botão Mods na tela de configuração, antes de o jogo carregar. A tela de mods, o Dragon Rider, o Travel Options e as estátuas e templos do Finding My Religion estão traduzidos em todos os idiomas. Os outros textos dos mods continuam em inglês.

Se um mod der problema no Vita, o mais provável é que seja um erro meu na conversão. Por favor, relate aqui, não para o autor do mod.

Eu reempacoto cada mod para o Vita e só distribuo dentro das versões deste port, como mod opcional. As texturas vão para a paleta de 256 cores do Daggerfall ou para os formatos de textura do Vita e depois para atlas, e modelos, mapas e outros dados são convertidos para os pacotes do próprio port. Nunca compartilho os arquivos originais dos mods. Os autores mantêm todos os direitos sobre o trabalho deles e deram permissão só para este port (veja Licença).

Dragon Rider e Travel Options pesam no Vita e podem baixar a taxa de quadros.

<details>
<summary>Os 24 mods e seus autores</summary>

| Mod | Version | Por | Links |
|---|---|---|---|
| Basic Roads | 1.3.1 | Hazelnut | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/134), [GitHub](https://github.com/ajrb/dfunity-mods) |
| Beautiful Cities of Daggerfall | 0.5.0 | carademono | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/720) |
| Beautiful Villages of Daggerfall | 1.4.2 | carademono | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/566), [GitHub](https://github.com/drcarademono/beautiful-villages) |
| Daggerfall Dungeon Variety | 1.3 | demifiend000 | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/1341) |
| Daggerfall Expanded Textures | 1.3.0 | Ninelan-Ruinar | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/307) |
| DET Harvestable Crops | 1.0.1 | carademono, Ninelan e TheLacus | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/882) |
| DIEP - Rosy's Resources | 1.1 | AlexanderSig, BenGamey974, PRAEst76 e RosyTheRascal | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/1053) |
| Distant Terrain of the World of Daggerfall | 3.69 | MaoDeVaca, baseado em [Distant Terrain](https://www.nexusmods.com/daggerfallunity/mods/128) de Nystul | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/1284) |
| Dragon Rider | 1.1 | relentlessp0sitivity e Kamer (SquidKamer) | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/1334) |
| Dynamic Skies | 2.3.4 | BadLuckBurt e carademono | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/376), [GitHub](https://github.com/drcarademono/dynamic-skies) |
| Finding My Religion | 1.23 | Cliffworms, com estátuas de King of Worms | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/344) |
| Fixed Desert Architecture | 1.3.7 | Cliffworms | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/333) |
| Fixed Dungeon Exteriors | 1.4.4 | Cliffworms | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/225) |
| Low Poly Trees | 5 | Kamer (SquidKamer) | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/380) |
| Redguards of Hammerfell | 0.6 | WilhelmBlack | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/666) |
| RMB Resource Pack | 0.3.0 | muitos criadores, enviado por Cliffworms e mantido por carademono | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/528), [GitHub](https://github.com/drcarademono/rmb-resource-pack) |
| SphincterVision Snowless Swamp and Jungle | 1.2.1 | asphinctersayswhat | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/735) |
| Travel Options | 1.11 | Hazelnut | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/122), [GitHub](https://github.com/ajrb/dfunity-mods) |
| Vanilla Friendly Loading Screens | 1.1 | WilhelmBlack | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/838) |
| Windmills of Daggerfall | 2.2 | Kamer (SquidKamer) | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/33) |
| World of Daggerfall | 0.4.0 | World of Daggerfall Team: carademono, Cliffworms, JayH e Kamer, com Location Loader de KABoissonneault e UncannyValley | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/249), [GitHub](https://github.com/drcarademono/world-of-daggerfall), [Location Loader](https://github.com/KABoissonneault/DFU-LocationLoader) |
| World of Daggerfall - Biomes | 0.4.0 | carademono e KABoissonneault | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/249), [GitHub](https://github.com/drcarademono/wod-biomes) |
| World of Daggerfall - Terrain | 1.5.0 | carademono, Freak2121, monobelisk e Ninelan | [Nexus](https://www.nexusmods.com/daggerfallunity/mods/249), [GitHub](https://github.com/drcarademono/wod-terrain) |

Pedi permissão ao autor ou responsável de cada mod. Quando não consegui falar com um autor, mas o mod está sob a licença MIT, ele entrou mesmo assim. Se você fez um desses mods e prefere que ele saia do port, abra uma issue e eu tiro.

Um é novo para o Vita: Old Masters of Tamriel, uma coleção de pinturas em domínio público do Wikimedia Commons.

World of Daggerfall - Terrain e Distant Terrain são os que mais custam taxa de quadros.

</details>

## Configurações de luz

<details>
<summary>Luz das masmorras, tochas e cor do fogo</summary>

Ficam na lista suspensa do menu de pausa. Cada clique passa a opção para o próximo valor, e a mudança vale na hora.

| Opção | Valores | Padrão |
|---|---|---|
| Luz das masmorras | 30%, 50%, 70%, 100% | 100% |
| Luz do fogo (tochas e lanternas) | 50%, 75%, 100%, 150%, 200% | 100% |
| Cor do fogo | Branco, Um pouco quente, Quente, Muito quente | Branco |
| Alcance da tocha | 6 m, 9 m, 12 m | 6 m |

Os valores padrão imitam a aparência do Daggerfall Unity no PC.

</details>

## Desempenho

<details>
<summary>Taxa de quadros e tempo de carregamento</summary>

Medido num PCH-1000 com a 0.4.0. Um bot visitou correndo as mesmas 46 paradas: uma masmorra, o campo aberto, e Daggerfall, Wayrest e Sentinel (ruas ao meio-dia e à noite, tavernas, lojas e palácios). Em cada parada vale a melhor de duas rodadas.

| | Sem mods | Todos os mods |
|---|---|---|
| Média | 59 FPS | 56 FPS |
| Tavernas, lojas, palácios, masmorra | 60 FPS | 60 FPS |
| Ruas da cidade | 52-60 FPS | 31-60 FPS |
| Campo aberto | 46-60 FPS | 51-60 FPS |
| Todas as telas de carregamento somadas | 81 s | 85 s |
| Carregamento mais longo | 11 s | 11 s |

Para comparar, a 0.3.2 tinha média de 58 FPS sem mods e 49 FPS com todos, e as telas de carregamento somavam 100 s e 150 s.

Nenhuma rodada travou. A configuração de velocidade padrão sobe a CPU para 444 MHz e o clock da GPU, e limita o brilho da tela. Você pode mudar isso em Velocidade CPU/GPU, no menu de pausa.

</details>

## Problemas conhecidos

- Em chinês, os nomes das pessoas continuam em inglês, como na tradução chinesa para PC. O jogo cria esses nomes a partir de uma lista de nomes em inglês.
- O castelo de Daggerfall ainda dá umas engasgadas em algumas portas.
- O navegador e a PlayStation Store não rodam junto com o jogo, porque ele usa o modo de memória extra do Vita.
- Os vídeos de substituição, o Post Processing e as fontes TextMeshPro do Daggerfall Unity de PC não estão disponíveis. As cenas originais continuam rodando.

## Compilar você mesmo

As instruções estão em inglês no [README em inglês](README.md#building-it-yourself).

## Créditos

- Minha namorada. Comecei o port porque ela ia pegar meu Vita emprestado quando fosse visitar a família neste Dia de Ação de Graças.
- [Interkarma](https://github.com/Interkarma), Daggerfall Workshop e todos que contribuíram com o [Daggerfall Unity](https://github.com/Interkarma/daggerfall-unity).
- Bethesda Softworks por The Elder Scrolls II: Daggerfall.

### Traduções

- Chinês: [Pack Rat (驮鼠汉化组)](https://www.nexusmods.com/daggerfallunity/mods/1523), com as lacunas preenchidas pela [tradução chinesa](https://www.nexusmods.com/daggerfallunity/mods/1418) de [Czy2007](https://www.nexusmods.com/daggerfallunity/users/230972787)
- Francês: [Daneel53](https://www.nexusmods.com/daggerfallunity/users/6838829) ([GitHub](https://github.com/Daneel53)) e Pango, [French Daggerfall](https://www.nexusmods.com/daggerfallunity/mods/456)
- Alemão: [Deepfighter](https://github.com/deepfighter) e Numenorean, [Daggerfall Deutsch](https://www.nexusmods.com/daggerfallunity/mods/826)
- Italiano: [XSpettro101X](https://www.nexusmods.com/profile/XSpettro101X?gameId=2927), com imagens e vídeos de [Rotary00](https://www.nexusmods.com/profile/Rotary00), [Traduzione Italiana](https://www.nexusmods.com/daggerfallunity/mods/1182)
- Português (Brasil): Equipe Adaga (Geavy, NecroBardo e Darkuby), enviado por [Antony827](https://www.nexusmods.com/profile/Antony827?gameId=2927), [Tradução de Daggerfall Unity](https://www.nexusmods.com/daggerfallunity/mods/565)
- Russo: Jagget, com base na tradução de Triplay e no trabalho de VorteX DrAgON, com agradecimentos a Alexium, [Daggerfall in Russian](https://www.nexusmods.com/daggerfallunity/mods/511)
- Espanhol: [raulpuro](https://forums.dfworkshop.net/memberlist.php?mode=viewprofile&u=1633), com algumas falas da [tradução em espanhol](https://www.nexusmods.com/daggerfallunity/mods/1251) de [NarrodRecandriall](https://github.com/Narrod-Dev)

Adiciono outros idiomas com prazer se os tradutores concordarem. Se você fez uma tradução do Daggerfall Unity e gostaria de vê-la no Vita, abra uma issue aqui ou me mande mensagem no Discord Lysandus' Tomb: DFU Fan Server.

### Autores dos mods

Estes autores deixaram seus mods chegarem ao Vita. A página de cada mod está linkada em [Mods](#mods).

[AlexanderSig](https://www.nexusmods.com/profile/alexandersig?gameId=2927), [BadLuckBurt](https://github.com/BadLuckBurt), [BenGamey974](https://en.uesp.net/wiki/User:Bengamey_974), [carademono](https://www.nexusmods.com/daggerfallunity/users/107697598) ([GitHub](https://github.com/drcarademono)), [Cliffworms](https://www.nexusmods.com/daggerfallunity/users/13821) ([GitHub](https://github.com/Cliffworms)), [Freak2121](https://www.nexusmods.com/daggerfallunity/users/1626563) ([GitHub](https://github.com/Freak2121)), [Hazelnut](https://github.com/ajrb), [JayH](https://github.com/JayH2971), [KABoissonneault](https://www.nexusmods.com/daggerfallunity/users/5856175) ([GitHub](https://github.com/KABoissonneault)), [Kamer (SquidKamer)](https://github.com/SquidKamer), [King of Worms](https://www.nexusmods.com/profile/KingOfWormsDFU?gameId=2927), [MaoDeVaca](https://www.nexusmods.com/daggerfallunity/users/98208923), [monobelisk](https://www.nexusmods.com/daggerfallunity/users/14045140) ([GitHub](https://github.com/monobelisk)), [Ninelan-Ruinar](https://www.nexusmods.com/daggerfallunity/users/39888770), [Nystul](https://www.nexusmods.com/daggerfallunity/users/91388288) ([GitHub](https://github.com/Nystul-the-Magician)), [PRAEst76](https://www.nexusmods.com/daggerfallunity/users/56241), [RosyTheRascal](https://www.nexusmods.com/daggerfallunity/users/50021166), [TheLacus](https://github.com/TheLacus), [UncannyValley](https://forums.dfworkshop.net/memberlist.php?mode=viewprofile&u=72) e [WilhelmBlack](https://www.nexusmods.com/profile/WilhelmBlack?gameId=2927).

### Ajuda com o port

- [AJ](https://github.com/AJ170) e o servidor PS Vita Forever.
- [Vwing](https://github.com/Vwing) pelas ideias tiradas do port de Daggerfall Unity para Android que fez.
- [Kenney](https://www.kenney.nl) pelo pacote [Input Prompts](https://kenney.nl/assets/input-prompts) (CC0). Os ícones de botão do menu rápido são baseados nele.
- [shoui520](https://github.com/shoui520) pelo [vita-agent-use](https://github.com/shoui520/vita-agent-use). Ele deixa um assistente de IA controlar o Vita, e usei com um para testes de estresse e diagnóstico de hardware: instalar builds de teste, deixar um bot andando por elas à noite e depois ler os dumps de travamento e os logs de FPS. O jogo tem mais ou menos o tamanho do Reino Unido e não dá para eu visitar cada lugar sozinho, então apareceram muitos travamentos e lugares lentos que eu nunca teria achado à mão.

## Licença

O código do port é MIT, igual ao Daggerfall Unity (upstream). Veja [LICENSE](./LICENSE).

A licença cobre só o código. Não cobre os dados do jogo nem os mods, convertidos ou não, e nenhum dos dois está neste repositório. Os mods pertencem aos autores, que deram permissão só para este port, então quem quiser usá-los num fork ou em qualquer outro lugar tem que pedir aos autores primeiro.
