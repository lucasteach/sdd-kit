# Changelog

All notable changes to `sdd` (SDD-Kit CLI) are documented here.
Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) · Versioning: [SemVer](https://semver.org/) (decision D5).

## [1.3.0] - 2026-11-29
### Added
- **Vérification exécutable réelle** : `sdd task done <T-ID>` exécute désormais la commande `verify:` déclarée sur la tâche, bloque la clôture si elle échoue et horodate la preuve (`<!-- verified: YYYY-MM-DD -->`) si elle passe (`--no-verify` explicite disponible). Nouvelle commande `sdd task verify <T-ID>` pour tester sans clôturer.
- **Serveur MCP natif intégré (`sdd mcp`)** : JSON-RPC 2.0 sur stdio, zéro dépendance NuGet, compatible NativeAOT — expose `sdd_status`, `sdd_lint`, `sdd_next`, `sdd_brief`, `sdd_backlog_add` et `sdd_task_done` à VS Code, Claude Code, Cursor, Antigravity et Hermes.
- **Connexion automatique aux harnesses (`sdd harness` & `--harness`)** : génère `AGENTS.md`, `CLAUDE.md`, `.cursor/rules/sdd.mdc` et `.github/copilot-instructions.md` dans la langue et le mode du projet (sans écrasement sauf `--force`).
- **Flux quotidien enrichi** : `sdd next [--json]`, `sdd backlog list [--open|--closed] [--json]`, `sdd backlog done <BKL-ID>`, `sdd backlog promote <BKL-ID> --epic <FAMILLE>`, ainsi que `--json` sur `sdd status` et `sdd lint` (modes `classic` et `agile`).
- **Ergonomie & i18n CLI** : `sdd help` localisé FR/EN/ES (selon `sdd.toml` ou `SDD_LANG`), alias multilingues (`--name`/`-n`, `-y`/`--yes` pour déduire le nom du dossier courant, `--for`/`--para`, `--ratified`/`--ratificada`).
- **Workflow de release multi-plateforme** (`.github/workflows/release.yml`) : publie automatiquement sur chaque tag `v*` les binaires autonomes (`osx-arm64`, `linux-x64`, `win-x64`, sans SDK .NET requis) + `.nupkg` + `SHA256SUMS.txt`.
### Changed
- Le workflow CI généré (`Scaffold.Workflow` et `.github/workflows/sdd-lint.yml`) détecte et installe automatiquement `tools/sdd/sdd.*.nupkg` lorsqu'il est présent (et corrige la coquille « vendez » → « vendorez »).
- Suite de tests portée à **393 assertions** (T52–T55 : exécution `verify:`, `next`/backlog/`--json`, `harness`/ergonomie, serveur MCP JSON-RPC).

## [1.2.0] - 2026-11-29
### Added
- **Mode agile (`--mode agile`)** en complément du mode classique (`--mode classic`, défaut rétrocompatible) dans `sdd.toml` (`[projet] mode`) :
  - `sdd init --mode agile` et `sdd adopt --mode agile` créent `docs/epics/` et un sprint actif commité `docs/SPRINT.md`.
  - `sdd new <FAMILLE>` génère `docs/epics/EPIC-<FAMILLE>.md` avec ses cas d'usage (`UC-*`) intégrés (FR/EN/ES).
  - Nouvelles commandes : `sdd backlog add`, `sdd sprint start|close [--force]` (avec archivage séquentiel `docs/SPRINTS-ARCHIVE.md`), `sdd task add|done`.
  - Linter agile (`SDD-A001..A004` + `SDD-L008`), dashboard ASCII agile (honnêteté : 0 tâche = `0 %`), et `sdd agent-brief <EPIC> <T-ID|UC-ID>` ciblé.
- **Support complet de l'espagnol (`--lang es`)** : templates embarqués (`DOCTRINE.es.md`, `spec-template.es.md`, `AGENT_STATE.es.md`, `BACKLOG.es.md`, `epic-template.es.md`, `SPRINT.es.md`), lint trilingue (`Dado/Cuando/Entonces`, `## Decisiones`, `## Fases`, `## Historial`, `## Entradas`) et garde `SDD-L008` adaptée.
- **Dashboard ASCII localisé (FR / EN / ES)** dans les deux modes (`classic` et `agile`) selon `[projet] lang` (les projets pré-v1.1 sans `lang` conservent le rendu normatif FR byte-identique).
- **Manuels utilisateur complets** : `docs/MANUAL.md` (EN), `docs/MANUAL.es.md` (ES), `docs/MANUAL.fr.md` (FR).
- Exemple `hello-sdd` étendu aux 3 langues (`demo.sh [fr|en|es]`) avec `dashboard.en.txt` régénéré en anglais et `dashboard.es.txt` auto-vérifié.
### Fixed
- `Lint.CheckDecisions`/`CheckPhases`/`CheckBacklog` : correction d'un off-by-one sur section absente.
- `Lint.CheckMagicNumbers` (`SDD-L006`) : correction de la parité des clôtures de blocs code.
- `Adopt.ScanFiles` & `DetectFalseConfirmations` : exclusion fiable de `.git`/`node_modules`/`wwwroot/lib` et détection complète par fichier.
- `Decide` : préservation des entrées `## Historique` multilignes ; garde *path traversal* sur `SpecModel.ResolvePath` ; lecture async `stderr` dans `Git.Run`.
- Suite de tests portée à **361 assertions** (T44–T51 : régressions, locale ES, cycle complet mode agile, dashboards trilingues).

## [1.1.0] - 2026-09-21
### Added
- **Locale par projet** : `sdd init --projet <nom> --lang fr|en` et `sdd adopt --projet <nom> --lang fr|en` ; `sdd.toml` porte `[projet] lang`, **défaut `en`**. `sdd new` génère le template de la langue déclarée.
- **Artefacts bilingues embarqués** : `DOCTRINE`, `spec-template`, `AGENT_STATE` et `BACKLOG` existent en `resources/*.fr.md` et `resources/*.en.md` (les deux fichiers sont embarqués dans le `.nupkg`, `WithCulture=false`).
- **Doctrine v1.1** : règles dures #11 (séparation des namespaces `Dn`/`#N`), #12 (audit forensique avant affirmation), #13 (mémoire d'agent = cache), #14 (mémoire volatile, AGENT_STATE < 5 Ko) — dans **les deux langues dès le départ**, chacune avec exemple et anti-pattern.
- **Lint bilingue** : SDD-L001 (`Étant donné/Given`…), L002 (statuts FR/EN), L004 (`origine/origin`, `ouvert/closed`), L007 (`Historique/History`) et L008 (liste noire selon la locale) — une spec EN ne casse pas en projet FR et inversement.
- `README.fr.md` : traduction française complète ; `README.md` reste la version primaire (anglais) avec lien croisé.
- Exemple `hello-sdd` bilingue : `demo.sh [fr|en]` et un dashboard de référence par langue (`dashboard.fr.txt`, `dashboard.en.txt`), toujours auto-vérifiés.
### Changed
- Lecture des artefacts élargie aux intitulés anglais dans `status`, `decide`, `trace` et `agent-brief` (statut, historique, décisions) — les **messages** de la CLI et le dashboard ASCII restent en français (localisation reportée en v1.2).
- Parseur d'identifiant REQ robuste (`### REQ-…01:` sans espace, convention anglaise) dans le lint, `trace` et `agent-brief`.
- Doctrine embarquée : pin passée de `1.0` à `1.1`.
### Fixed
- Les ressources `.fr.md`/`.en.md` étaient traitées comme des cultures par MSBuild et déportées en satellite assemblies (nom logique identique, donc introuvable) ; `WithCulture=false` les ramène dans l'assembly principale.
- Suite de tests portée à **280 assertions** (T40–T43 : locale FR, locale EN, lint croisé, validation de `--lang`).

## [1.0.8] - 2026-09-21
### Added
- Couche d'accueil publique : `CHANGELOG.md`, `SECURITY.md` (divulgation privée via GitHub, accusé ≤ 48 h, divulgation coordonnée), `CONTRIBUTING.md` (issues bienvenues, PRs externes non acceptées pour l'instant).
- `examples/hello-sdd/` : premier projet SDD en 2 minutes. `demo.sh` **auto-vérifie** que `dashboard.txt` correspond à la sortie réelle de `sdd status` ; la suite de tests rejoue ce script (et la CI exécute la suite) — le dashboard documenté ne peut donc pas mentir.
- Suite de tests portée à **231 assertions** (T39 : l'exemple est rejoué et son dashboard vérifié à chaque exécution de la suite).
### Changed
- Distribution **publique, libre et sans authentification** (MIT) : le `.nupkg` est téléchargeable via GitHub Releases. GitHub Packages est écarté comme canal public (un PAT y est requis même pour un paquet public) ; nuget.org reste l'objectif pour l'installation en une commande.
- Identité publique unifiée : auteur des commits, LICENSE et métadonnées du paquet → `lucasteach`.
### Removed
- Journal de développement interne (`AGENT_STATE.md`, `BACKLOG.md`) retiré du dépôt et de tout l'historique — les templates de la CLI continuent de les générer pour les projets qu'elle initialise.
### Fixed
- Le dépôt ne déclenche plus son propre avertissement SDD-L008 (`**Responsable** : Owner` → libellé français).

## [1.0.7] - 2026-09-21
### Fixed
- Le paquet publié n'embarque plus les chemins de build locaux (PDB et Source Link retirés : `DebugType=none`).

## [1.0.6] - 2026-09-21
### Changed
- Anonymisation complète de l'historique : références nominatives du projet-source remplacées par « projet-source », prompts shell génériques (`dev@poste`).

## [1.0.5] - 2026-09-21
### Added
- README bilingue EN/FR.
### Fixed
- Attribution des commits vers le noreply d'identité (`ID+user@users.noreply.github.com`) — protège contre l'accaparement des alias legacy.

## [1.0.4] - 2026-09-18
### Added
- `sdd --version` / `-v`.
- Validation d'arguments : `status foo` et flags inconnus → erreur + exit ≠ 0 ; `<cmd> --help` → usage, exit 0.
- Chaînes multilignes (`"""` / `'''`) dans `sdd.toml`.
### Changed
- Aide honnête : les 8 commandes implémentées, aucune promesse de phase future.
- `sdd adopt` sans constat : message explicite au lieu d'un rang vide `(BUK-001…BUK-000)`.
- DRY : `PhaseMentions` unique dans `SpecModel` (partagée trace/brief).
- Test de version à source unique (assembly) + une assertion anti-dérive.
### Fixed
- Liste noire i18n portée à 6 termes ; corrections mineures DeepSeek (BUK-016…022).

## [1.0.3] - 2026-09-16
### Fixed
- Anglicisme résiduel dans les chaînes FR → « responsable » (conformité D3).

## [1.0.2] - 2026-09-16
### Fixed
- `sdd decide` idempotent : texte identique déjà ratifié → no-op (zéro doublon dans Historique, zéro commit) ; `--force` pour rééditer.

## [1.0.1] - 2026-09-16
### Added
- Règle SDD-L008 : termes non-FR dans `docs/` → AVERTISSEMENT « langue non conforme au pin D3 » (liste noire unique `Lint.LangBlacklist`).
### Fixed
- Spanglish fondateur des templates et ressources embarquées → français (D3).

## [1.0.0] - 2026-09-16
### Added
- **P1** : `sdd init` (doctrine v1.0 embarquée verbatim) + `sdd new` (template canonique GWT, placeholders `[À RATIFIER]`, zéro prose inventée).
- **P2** : `sdd lint` (règles SDD-L001..L007 + registre de waivers) et `sdd status` (tableau ASCII normatif Annexe A, testé byte-identique).
- **P3** : `sdd decide` (ratification + Historique + commit atomique), `sdd trace` (convention commit-msg), `sdd agent-brief` (prompt auto-suffisant pour agent borné).
- **P4** : `sdd adopt` (audit brownfield : routes orphelines, mocks, liens morts HTTP, fausses confirmations, métriques contradictoires → entrées BUK), CI gate `lint --ci` (sortie condensée + annotations GitHub Actions + exit code bloquant) et étape de tests dans le gate.
- Distribution : dotnet tool (voir la section Install du README) ; licence MIT (D7) ; runner d'assertions intégré sans dépendance NuGet.
