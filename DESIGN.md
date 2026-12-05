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

1. **Lobby** — título, botão INICIAR, melhor colocação salva (PlayerPrefs).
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
- 6 POIs com loot: **Vila do Porto**, **Fazenda**, **Ruínas**,
  **Morro Alto**, **Bosque** e **Posto** (nomes originais).
- Cobertura: casas (caixas + telhado), árvores, pedras, caixas, muros.
- Loot espalhado em ~60 pontos + 3 airdrops durante a partida.

## Armas (originais)

| Arma | Tipo | Dano | Cadência | Pente | Alcance |
|---|---|---|---|---|---|
| Falcon-9 | Pistola (inicial no loot comum) | 18 | 0,25 s | 12 | 40 m |
| Tempestade | Rifle automático | 22 | 0,11 s | 30 | 80 m |
| Trovão | Escopeta (3 projéteis) | 12 ×3 | 0,9 s | 6 | 25 m |
| Vespa | SMG | 14 | 0,08 s | 25 | 45 m |

Munição única (simplificada). Recarga com R / botão.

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
- **Som**: tudo sintetizado por código (AudioManager gera os clips em
  runtime): tiro por arma, recarga, hit, pickup, dano, aviso de zona,
  vitória/derrota. Sem arquivos de áudio externos.
- **Progressão local**: melhor colocação e total de vitórias em PlayerPrefs.

## Controles

- **Teclado/mouse (teste na VM)**: WASD/setas mover, mouse gira a
  câmera, botão esquerdo atirar, Espaço pular, C agachar, R recarregar,
  H curar, Shift correr.
- **Toque (iOS)**: joystick virtual esquerdo (mover), arrastar lado
  direito (mirar), botões ATIRAR / PULAR / AGACHAR / RECARREGAR / CURAR.
- Landscape, iOS 13+, IL2CPP.

## Performance (jogo leve)

- Low-poly procedural: primitivas Unity (cubo, cápsula, esfera, cilindro)
  + 1 material por cor (shared). Sem texturas, sem sombras em tempo real
  (blob shadow opcional desligado), sem pós-processamento.
- 24 combatentes, ~60 loots, ~150 objetos de cenário. Sem física pesada:
  colisão só com chão (CharacterController) e raycast de tiro.
- Orçamento: < 60 MB de IPA, < 150 MB de RAM em jogo, 60 fps em iPhone 8+.
- Build: Unity 2022.3.50f1, IL2CPP, `build/ios` gerado na VM (editor
  licenciado), workflow só-xcodebuild como no Nave Suspeita.

## Assets — origem e licença

**100% procedural por código.** Nenhum asset externo foi usado:

- Tentativa de download Kenney (CC0, kenney.nl): o site responde, mas o
  link de download do zip não é exposto no HTML estático (modal via JS;
  URL adivinhada `media/pages/assets/nature-kit/<hash>/nature-kit.zip`
  redireciona para a página do pacote). Download direto falhou em
  2026-12-05 — registrado, não insistido.
- Modelos: primitivas Unity montadas por código (MeshFactory).
- Sons: sintetizados em runtime (AudioManager). Nenhum arquivo de áudio.
- Nenhum asset do Free Fire ou de qualquer jogo comercial foi usado.
- Nota de build: o `Packages/manifest.json` inclui
  `com.unity.modules.physics` (3D) — o Nave Suspeita não tinha, e sem ele
  o build falha com `error CS1069: CharacterController/Collider ... Enable
  the built in package 'Physics'`. O `packages-lock.json` foi regenerado
  pelo editor (o copiado do Nave Suspeita dava `EPERM chown` na
  resolução de pacotes).
