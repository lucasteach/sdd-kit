# Spécification : SPRINT
**Version** : 1.6 (Brouillon)
**Statut** : Brouillon
**Créée** : 2026-11-02
**Responsable** : responsable du projet

## Historique
- v1.0 (2026-11-02) : Brouillon initial (généré par `sdd new SPRINT`) ; proposition complète
- v1.1 (02/11/2026) : décision D1 ratifiée par le responsable
- v1.2 (02/11/2026) : décision D2 ratifiée par le responsable
- v1.3 (02/11/2026) : décision D3 ratifiée par le responsable
- v1.4 (02/11/2026) : décision D4 ratifiée par le responsable
- v1.5 (02/11/2026) : décision D5 ratifiée par le responsable
- v1.6 (02/11/2026) : décision D6 ratifiée par le responsable
  rédigée par l'agent, decisions ouvertes — à ratifier par le responsable.

## Propos

Ajouter à SDD une **couche d'itération** inspirée de l'agile TFS/Azure DevOps
(Epic → Feature → PBI → Task), sans plateforme ALM : le sprint vit dans le
repo (markdown + git), la priorisation et le goal restent des décisions
humaines, et la CLI fournit structure, arbitre et rendu — jamais la prose.

Le sprint est le conteneur où convergent le **goal-outcome** (résultat
mesurable, non une phase) et les **tâches bornées** existantes :

- **Goal du sprint** = un outcome mesurable nommé par le responsable
- **Contenu** = tâches bornées / items du backlog sélectionnés par le
  responsable (jamais triés par l'outil)
- **Clôture** = validation visuelle du responsable + replanification
  éventuelle via `sdd decide` (mécanisme existant, inchangé)

Mapping sur les artefacts existants (aucun nouveau type d'artefact obligatoire) :

| TFS Agile | SDD existant | Rôle |
|---|---|---|
| Epic | `docs/specs/SPEC-*.md` | le pourquoi + décisions ratifiées |
| Feature | REQ (GWT) de la spec | contrat avec critères d'acceptation |
| PBI | entrées `BUK-*` de `BACKLOG.md` | items ouverts du backlog |
| Task | tâches bornées (`- [ ]`) de `AGENT_STATE` | unité assignable à un agent |
| Sprint | **nouveau** (cette spec) | goal + sélection + clôture |

## Portée

- **Inclus** : `sdd sprint start/close` ; goal-outcome obligatoire fourni par
  l'humain ; sélection manuelle d'items du backlog ; ligne SPRINT dans
  `sdd status` (board + reste-à-faire) ; règle lint de cohérence sprint ;
  dogfooding (la présente spec menée elle-même en sprint).
- **Exclus** : toute plateforme (serveur, work item types, area paths,
  requêtes) ; timeboxing temporel (dates, durées) ; burndown graphique /
  dashboard web v3 ; gestion multi-équipes ; tri automatique du backlog.
- **Frontière dure** : la priorisation du backlog, le goal du sprint et le
  contenu de la sélection sont fournis par le responsable. La CLI n'écrit
  jamais cette prose — elle structure, vérifie et rend.

## Exigences fonctionnelles

### REQ-SPRINT01 : Ouverture de sprint
**Étant donné** un projet SDD initialisé avec un backlog
**Quand** le responsable exécute `sdd sprint start --goal "<outcome>" [--items BUK-001,BUK-003]`
**Alors** l'outil crée l'entrée du sprint courant (identifiant `S-xx` auto,
numérotation sans trou) avec : le goal verbatim, les items sélectionnés
(références `BUK-*` existantes uniquement — référence inconnue → refus),
et l'état des tâches bornées associées
**Et** la section sprint d'`AGENT_STATE` est créée ; les items sélectionnés
restent dans `BACKLOG.md` avec leur statut ouvert (aucune duplication de
vérité : le backlog reste la source, le sprint est une sélection)

### REQ-SPRINT02 : Clôture de sprint
**Étant donné** un sprint courant ouvert
**Quand** le responsable exécute `sdd sprint close`
**Alors** l'outil vérifie chaque item sélectionné : ceux restés ouverts
repartent au backlog (aucune fermeture silencieuse — couche d'honnêteté),
l' historique du sprint (goal, items, clôture) est archivé, et le sprint
courant est retiré d'`AGENT_STATE`
**Et** la clôture affiche le bilan honnête : items clos / items ouverts
restants, sans célébration d'un sprint à items ouverts

### REQ-SPRINT03 : Ligne SPRINT dans le tableau de bord
**Étant donné** un sprint courant ouvert
**Quand** le responsable exécute `sdd status`
**Alors** le tableau ASCII affiche la ligne SPRINT : le goal (tronqué si
long), le compte items/tâches restants, et le jalon de clôture devient
« clôture du sprint S-xx »
**Et** sans sprint courant, la ligne est absente — sortie identique à
l'Annexe A actuelle (aucune ligne vide)

### REQ-SPRINT04 : Arbitre de cohérence sprint
**Étant donné** un projet SDD avec un sprint courant
**Quand** le responsable (ou CI) exécute `sdd lint`
**Alors** l'outil signale en erreur : sprint courant sans goal ; item du
sprint disparu du backlog ; identifiant de sprint dupliqué
**Et** ces vérifications s'ajoutent aux règles SDD-L001..L008 existantes
sans les modifier

## Phases

| Phase | Contenu | Jalon visible | Statut |
|-------|---------|---------------|--------|
| P1 | `sdd sprint start/close` + structure sprint dans AGENT_STATE | premier sprint complet mené sur sdd-kit lui-même | **approuvée 02/11** |
| P2 | Ligne SPRINT dans `sdd status` + bilan de clôture | dashboard étendu testé byte-identique | **approuvée 02/11** |
| P3 | Règles lint REQ-SPRINT04 + dogfooding complet | la présente spec menée elle-même en sprint | **approuvée 02/11** |

## Décisions

- **D1** Lieu de stockage du sprint courant : section dédiée d'AGENT_STATE (mémoire du repo, conforme à la doctrine), avec archivage des sprints clos dans un historique markdown séparé — **RATIFIÉE 02/11**
- **D2** Boxing du sprint : scope-boxed (sélection bornée d'items, pas de dates ni durées) — aligné sur la doctrine « sans durées fixes » — **RATIFIÉE 02/11**
- **D3** Goal-outcome : vérificateur obligatoire (commande, test ou inspection humaine nommée dans le goal) ou goal libre — **RATIFIÉE 02/11**
- **D4** Évolution de l'Annexe A : la ligne SPRINT est une extension rétro-compatible (absente sans sprint) qui préserve le format normatif byte-identique — **RATIFIÉE 02/11**
- **D5** Numérotation : sprints `S-01..`, sans trou, un seul sprint courant à la fois (pas de sprints parallèles en v1) — **RATIFIÉE 02/11**
- **D6** Priorisation : l'humain édite l'ordre de `BACKLOG.md` ; l'outil ne trie jamais — **RATIFIÉE 02/11**

## Impacts

- **Sur `AGENT_STATE`** : nouvelle section sprint courant (attention règle
  doctrine #14 : mémoire volatile — l'historique des sprints clos est
  déporté, l'état courant seul reste).
- **Sur `sdd status`** : extension conditionnelle (Annexe A — décision D4) ;
  les tests byte-identiques existants restent verts sans sprint courant.
- **Sur `sdd decide` / `sdd trace` / `sdd agent-brief`** : aucun changement
  requis ; le goal du sprint devient une entrée naturelle du `agent-brief`
  (option future, hors portée v1).
- **Sur le projet-source / sdd-kit** : dogfooding immédiat — la migration
  du backlog existant en sprints est un cas d'étude, pas une dépendance.

## Notes croisées

- Réflexion amont du responsable : converger l'axe outcome (résultat mesurable)
  et l'agilité TFS (backlog/sprint) sans casser la machine SDD existante.
- SPEC-OUTIL-SDD (v1.2) : Annexe A normative — D4 conditionne la présente
  spec ; les règles SDD-L00x ne sont pas renumérotées.
- Doctrine règles #11–#14 (séparation identifiants, audit avant affirmation,
  mémoire d'agent, taille AGENT_STATE) — directement sollicitées par D1.

## Limitations connues

- Un seul sprint courant à la fois ; pas de sprints parallèles ni
  multi-équipes (v1).
- Pas de timeboxing temporel : la clôture est décidée par le responsable,
  jamais par une date.
- Le burndown reste un compte textuel (items restants) — aucune courbe.
- Le lien goal-outcome ↔ vérificateur (D3) a la précision de ce que l'humain
  nomme ; l'outil ne peut pas prouver qu'un goal est réellement mesurable.
