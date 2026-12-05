# Última Zona — Design

Jogo original de battle royale mobile, inspirado no **gênero** (conceito do
Free Fire / Garena): queda de paraquedas, loot, zona segura que encolhe,
tiro em terceira pessoa, último sobrevivente vence. **Nada é copiado do
Free Fire**: sem assets, nomes, personagens, mapas ou marca dele. Título,
ilha, personagens e armas são originais.

## Referência pesquisada (Free Fire — loop central)

Fontes: gamers.wiki, redgame.net, blog.gameinsiderworld.com, gemopedia.online
(patch OB55, set/2026).

- **50 jogadores** caem de paraquedas numa ilha (~10 min por partida).
- Loop: **Drop → Loot → Engage → Survive → Win**. A zona segura é o
  relógio da partida: cada fechamento força movimento e encontros.
- Fases da partida (OB52–OB55): 0–3 min pouso/loot inicial; ~2:40–7 min
  mid-game com airdrops (a partir de ~160 s, 4 por partida); ~7 min
  airdrops maiores; endgame em círculos finais apertados, pouca cobertura.
- Zona encolhe em estágios; fora dela, dano contínuo que aumenta por fase.
- Controles mobile: stick esquerdo para mover, botões à direita (atirar,
  agachar, deitar, pular), auto-pickup de loot, HUD customizável.
- Mapa compacto (~1.400 × 1.400 m em Solara), zonas com tier de loot
  colorido (vermelho/ouro/roxo), veículos, grama alta como cobertura.
- Leve por design: roda em aparelhos de 1 GB de RAM — a acessibilidade é
  a mecânica principal.

## Visão — Última Zona

Battle royale solo leve e rápido: **24 combatentes** (você + 23 bots),
ilha de 400 × 400 m, partida de **~5–7 minutos**. Visual low-poly
procedural (primitivas + 1–2 materiais), 60 fps em iPhone antigo.
Sem servidor: bots com IA que lootam, rotacionam com a zona e lutam.

## Loop de partida

1. **Lobby** — título, prévia 3D do personagem (gira no pedestal),
   seleção de modo (Solo; DUO/ESQUADRÃO em breve), personagem
   (masculino/feminino) e cor da camisa, sliders de sensibilidade e
   volume, botão INICIAR, melhor colocação salva (PlayerPrefs).
2. **Queda** — avião cruza a ilha; toque em SALTAR (ou automático aos
   5 s). Paraquedas abre, controle de direção no ar, pouso no ponto
   escolhido.
3. **Loot** — andar sobre o item pega automaticamente (arma, munição,
   cura, colete). Começa desarmado: a primeira arma decide o early game.
4. **Zona** — 4 fases de encolhimento com aviso e timer no HUD. Fora da
   zona: dano por segundo crescente (2 → 4 → 8 → 12).
5. **Combate** — tiro em 3ª pessoa (hitscan), 3 armas, recarga, colete
   absorve 30% do dano. Kill feed no HUD.
6. **Vitória** — último vivo: tela "#1 — ÚLTIMA ZONA" + kills + tempo.
   Derrota: tela de colocação (ex.: #7 de 24).

## Mapa — Ilha da Brasa (original, 400 × 400 m)

- Terreno plano verde com colinas baixas, praia ao redor (areia), mar.
- 7 POIs com loot: **Vila do Porto**, **Fazenda**, **Ruínas**,
  **Morro Alto**, **Bosque**, **Posto** e **Praça Central** (nomes originais),
  ligados por estradas.
- Cobertura: casas 3D (Kenney city-kit-suburban, ~3,5 m), 2 galpões com
  interior (paredes + porta de 1,4 m + telhado), torre de vigia no Morro
  Alto, árvores 3D (~3 m), pedras 3D, caixas, muros.
- Loot espalhado em ~60 pontos + 3 airdrops durante a partida.

## Armas (originais)

| Arma | Tipo | Dano | Cadência | Pente | Alcance |
|---|---|---|---|---|---|
| Falcon-9 | Pistola (inicial no loot comum) | 18 | 0,25 s | 12 | 40 m |
| Tempestade | Rifle automático | 22 | 0,11 s | 30 | 80 m |
| Trovão | Escopeta (3 projéteis) | 12 ×3 | 0,9 s | 6 | 25 m |
| Vespa | SMG | 14 | 0,08 s | 25 | 45 m |
| Falcão | Sniper (raro) | 80 | 1,2 s | 5 | 120 m |

Cada arma tem modelo 3D real (Quaternius 50 Low Poly Guns, CC0) preso à
mão do personagem, normalizado para o comprimento real (rifle ~0,9 m,
sniper ~1,2 m, pistola ~0,22 m). Mira (ADS): botão direito do mouse ou
botão MIRA — fecha o FOV (60→42), aproxima a câmera e reduz o
espalhamento. Munição única (simplificada). Recarga com R / botão.

## Sistemas

- **Vida**: 100 HP. Colete (nível 1) absorve 30% do dano até quebrar
  (50 de durabilidade). Cura: Bandagem (+25, 2 s) e Kit Médico (+100, 4 s).
- **Zona segura**: círculo com centro aleatório; fases
  R 200 → 120 → 70 → 35 → 12 m; espera 20 s + encolhimento 15 s por fase.
  Visual: parede cilíndrica translúcida azul + anel no chão.
- **Bots**: 23, com nomes originais. Estados: lootar (vagar até loot),
  engajar (inimigo < 35 m e linha de visão), fugir da zona, curar-se
  quando HP < 40. Mira com erro aleatório; dano de bot reduzido.
- **Kill feed**: últimas 4 eliminações ("Você eliminou X").
- **HUD**: barra de vida, munição/pente, vivos restantes, timer da zona,
  bússola, minimapa (pontos: você, zona, airdrops), botão de cura.
- **Personagem**: modelo 3D real (Quaternius base character, ~1,82 m) com
  animações da Universal Animation Library (idle, andar, correr, pular,
  agachar, mirar, atirar, recarregar, hit, morte). Fallback procedural
  (primitivas + balanço de braços/pernas) se o FBX não existir.
- **Som**: OGG CC0 (Kenney) para clique de UI e passos; o resto é
  sintetizado por código (AudioManager gera os clips em runtime): tiro
  por arma, recarga, hit, pickup, dano, aviso de zona, vitória/derrota.
  Não há SFX de tiro dedicado nos packs Kenney baixados (nenhum OGG com
  "shot"/"laser"/"gun" no nome) — o tiro continua sintetizado.
- **Teste automatizado**: `AutoTest.cs` + `TestRunner.cs` (menu
  `UZ Testes/`): com `-autotest`, o jogo abre o lobby, joga, atira,
  força a zona e gera as telas de vitória/derrota, salvando screenshots
  em `Tests/screenshots/` (01-lobby … 07-hud). Build Linux para teste
  na VM (`build-linux.sh`); build iOS continua sendo o artefato do IPA.
- **Progressão local**: melhor colocação e total de vitórias em PlayerPrefs.

## Controles

- **Teclado/mouse (teste na VM)**: WASD/setas mover, mouse gira a
  câmera, botão esquerdo atirar, botão direito mira (ADS), Espaço pular,
  C agachar, R recarregar, H curar, Shift correr.
- **Toque (iOS)**: joystick virtual esquerdo (mover), arrastar lado
  direito (mirar), botões ATIRAR / MIRA / PULAR / AGACHAR / RECARREGAR /
  CURAR.
- Landscape, iOS 13+, IL2CPP.

## Performance (jogo leve)

- Low-poly: modelos 3D CC0 (Quaternius/Kenney) + primitivas Unity para
  o resto; poucos materiais, texturas comprimidas, sem sombras em tempo
  real, sem pós-processamento. Só os modelos usados vão para
  `Assets/Resources/UZ/` (26 MB); a biblioteca completa fica em
  `Assets/ThirdParty/` (1,5 GB, 32 pacotes) e NÃO é incluída no build —
  atenção no push: decidir se `ThirdParty/` entra no repo (LFS) ou no
  .gitignore, senão o commit fica gigante.
- 24 combatentes, ~60 loots, ~150 objetos de cenário. Sem física pesada:
  colisão só com chão (CharacterController) e raycast de tiro.
- Orçamento: < 60 MB de IPA, < 150 MB de RAM em jogo, 60 fps em iPhone 8+.
- Build: Unity 2022.3.50f1, IL2CPP, `build/ios` gerado na VM (editor
  licenciado), workflow só-xcodebuild como no Nave Suspeita.

## Assets — origem e licença

Modelos 3D e sons reais, todos **CC0 1.0** (verificação nos `License.txt`
dentro de cada pacote). Nada do Free Fire ou de qualquer jogo comercial.
Inventário completo com URLs e medidas em
`Assets/ThirdParty/SOURCES_AND_MEASUREMENTS.txt`.

| Pacote | Fonte | Licença | Uso no jogo |
|---|---|---|---|
| 50 Low Poly Guns | quaternius.itch.io/50-lowpoly-guns | CC0 | 5 armas 3D (rifle, SMG, escopeta, sniper, pistola) |
| Universal Base Characters | quaternius.itch.io/universal-base-characters | CC0 | personagem masculino/feminino (~1,82 m) |
| Universal Animation Library | quaternius.itch.io/universal-animation-library | CC0 | idle/walk/run/jump/aim/shoot/reload/crouch/hit/death |
| city-kit-suburban | kenney.nl/assets/city-kit-suburban | CC0 | casas 3D dos POIs |
| nature-kit | kenney.nl/assets/nature-kit | CC0 | árvores e pedras 3D |
| impact-sounds / interface-sounds | kenney.nl | CC0 | passos (concreto) e clique de UI (OGG) |

Os demais pacotes baixados (KayKit, Kenney city/commercial/industrial,
Quaternius downtown/nature/street) ficam na biblioteca `ThirdParty/`
para uso futuro — não entram no build. Os modelos usados estão copiados
em `Assets/Resources/UZ/` (Chars, Guns, City, Nature, Audio).

### Escala (verificada, não adivinhada)

Cada fonte tem unidade própria e o FBX declara `UnitScaleFactor`
diferente (personagem: 100 = metros; armas/prédios: 1.0 = cm). Por isso
**nada confia na escala de importação**: `AssetRegistry` normaliza todo
modelo em runtime pelos seus bounds reais (`NormalizeToHeight` /
`NormalizeToLength`) e alinha o eixo mais longo da arma com +Z
(`AlignLongestToForward`). Alvos: personagem 1,82 m; rifle 0,9 m;
sniper 1,2 m; pistola 0,22 m; casas 3,5 m; árvores ~3 m; pedras ~1,5 m.

## Causa raiz da tela rosa (v1) e correção

Sintoma: jogo travado numa tela magenta fullscreen, sem lobby.
Causa raiz (confirmada por leitura do código): o projeto usa Built-in RP
e **todos** os materiais 3D eram criados em runtime com
`Shader.Find("Standard")` (`MeshFactory.cs`). O shader Standard não era
referenciado por nenhum material asset, então o Unity o removia do build
(shader stripping); no player, `Shader.Find` retornava null → material
com shader de erro = magenta em tudo. O bootstrap abortava antes de
montar a UI (por isso não aparecia lobby). Agravantes: câmera com clear
`Skybox` sem skybox material e ambiente `Skybox`.

Correção aplicada:
- `MeshFactory.cs`: cadeia de fallback de shader (`Standard` →
  `Mobile/Diffuse` → `Unlit/Color` → `Legacy Shaders/Diffuse` →
  `VertexLit`) + log de erro se todos falharem; nenhum material fica sem
  shader.
- `BuildScript.cs`: `EnsureShadersIncluded()` por reflection (o
  `GraphicsSettings.alwaysIncludedShaders` não existe no CoreModule —
  `CS0117` confirmado) + `BuildLinux()`.
- `GameBootstrap.cs`: câmera com `clearFlags = SolidColor` (azul-céu),
  ambiente `Trilight`, `skybox = null`.
- `Assets/Editor/DiagShaders.cs` (temporário): diagnostica `Shader.Find`
  no editor e cria `Assets/Materials/StandardRef.mat` (material asset que
  força a inclusão do Standard no build).
- `Assets/Scripts/AutoTest.cs` + `Assets/Editor/TestRunner.cs`: teste
  automatizado com screenshots (`Tests/screenshots/`) — a verificação
  visual é obrigatória antes de entregar (nenhuma screenshot pode ter
  magenta).

## Bugs da v1 corrigidos nesta versão

- **Tela rosa**: ver seção acima.
- **`Fighter.Tick()` nunca era chamado** (ninguém chamava o método):
  `Shooting.Tick` (cooldown/recarga) e `Health.TickHeal` (cura) nunca
  avançavam — após a primeira recarga o jogador não atirava mais. Agora
  o próprio `Fighter` se atualiza em `Update()`.
- **Sem lobby**: lobby completo (ver Loop de partida, item 1).
- **Sem modelo 3D**: personagem, armas, casas, árvores e pedras 3D
  (ver Assets).
- **Sem ADS**: mira com botão direito / botão MIRA (FOV 60→42).
- Nota de build: o `Packages/manifest.json` inclui
  `com.unity.modules.physics` (3D) — o Nave Suspeita não tinha, e sem ele
  o build falha com `error CS1069: CharacterController/Collider ... Enable
  the built in package 'Physics'`. O `packages-lock.json` foi regenerado
  pelo editor (o copiado do Nave Suspeita dava `EPERM chown` na
  resolução de pacotes).
