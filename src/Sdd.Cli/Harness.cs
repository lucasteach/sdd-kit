using System.Text;

namespace Sdd;

/// <summary>
/// Connexion automatique aux harnesses / éditeurs IA (VS Code Copilot, Claude Code,
/// Cursor, Antigravity, Hermes, etc.) : génère des fichiers d'instructions compacts
/// dans la langue et le mode du projet, sans écraser les fichiers existants sauf --force.
/// </summary>
public static class Harness
{
    public static readonly string[] Targets = { "agents", "claude", "cursor", "copilot", "all" };

    public static bool IsSupported(string? target) =>
        target is not null && Targets.Contains(target.ToLowerInvariant(), StringComparer.Ordinal);

    public static string Describe() => string.Join("|", Targets);

    public static int Run(string root, string[] args, TextWriter? writer = null)
    {
        writer ??= Console.Out;
        string? target = null;
        bool force = false;
        foreach (string a in args)
        {
            if (a == "--force")
            {
                force = true;
            }
            else if (a.StartsWith('-'))
            {
                Console.Error.WriteLine($"✖ argument inconnu : « {a} » — usage : sdd harness <{Describe()}> [--force]");
                return 1;
            }
            else if (target is null)
            {
                target = a.ToLowerInvariant();
            }
            else
            {
                Console.Error.WriteLine($"✖ argument inattendu : « {a} »");
                return 1;
            }
        }

        if (string.IsNullOrWhiteSpace(target) || !IsSupported(target))
        {
            Console.Error.WriteLine($"✖ cible harness invalide — usage : sdd harness <{Describe()}> [--force]");
            return 1;
        }

        if (!File.Exists(Path.Combine(root, "sdd.toml")))
        {
            Console.Error.WriteLine("✖ aucun projet SDD ici (sdd.toml absent) — exécutez d'abord `sdd init`.");
            return 1;
        }

        TomlLite.ProjectMeta meta = TomlLite.Load(root);
        return Generate(root, meta.Nom, meta.EffectiveLang, meta.EffectiveMode, target, force, writer);
    }

    public static int Generate(string root, string projectName, string lang, string mode,
        string target, bool force, TextWriter writer)
    {
        string t = target.ToLowerInvariant();
        var files = new List<(string RelPath, string Content)>();
        string body = BuildInstructions(projectName, lang, mode);

        if (t is "agents" or "all")
        {
            files.Add(("AGENTS.md", body));
        }

        if (t is "claude" or "all")
        {
            files.Add(("CLAUDE.md", body));
        }

        if (t is "cursor" or "all")
        {
            string cursor = $"""
                ---
                description: SDD-Kit project rules and agent workflow ({mode}, {lang})
                alwaysApply: true
                ---

                {body}
                """;
            files.Add((".cursor/rules/sdd.mdc", cursor));
        }

        if (t is "copilot" or "all")
        {
            files.Add((".github/copilot-instructions.md", body));
        }

        int created = 0;
        foreach ((string rel, string content) in files)
        {
            string full = Path.Combine(root, rel);
            if (File.Exists(full) && !force)
            {
                writer.WriteLine($"  existant, non écrasé : {rel} (passez `--force` pour régénérer)");
                continue;
            }

            Program.Write(root, full, content);
            writer.WriteLine($"  créé  {rel}");
            created++;
        }

        if (created > 0)
        {
            writer.WriteLine($"  harness « {t} » connecté ({mode}, {lang}).");
        }

        return 0;
    }

    private static string BuildInstructions(string project, string lang, string mode)
    {
        bool agile = ProjectMode.IsAgile(mode);
        return Locale.Normalize(lang) switch
        {
            "es" => agile
                ? $"""
                  # Instrucciones para agentes — {project} (SDD-Kit · modo ágil)

                  Este repositorio usa **SDD-Kit** en modo **ágil** (épicas, casos de uso, backlog y sprints verificables).

                  ## Protocolo obligatorio del agente
                  1. **Al iniciar sesión**: lee `docs/SPRINT.md` y `docs/AGENT_STATE.md`, o ejecuta `sdd next --json`.
                  2. **Una tarea a la vez**: obtén contexto exacto con `sdd agent-brief <EPIC> <T-ID> --pour agente`. Respeta la sección **Fuera de alcance** de la épica.
                  3. **Verificación real obligatoria**: no marques una tarea como hecha de palabra — ejecuta `sdd task done <T-ID>`, que corre el comando `verify:` y bloquea el cierre si falla.
                  4. **Regla anti-olvido**: cualquier mejora o bug fuera de alcance se registra al instante con `sdd backlog add "<descripción>" --prio P2`.
                  5. **Antes de commitear**: ejecuta `sdd lint` (debe salir con 0 errores) y actualiza `docs/AGENT_STATE.md`.

                  ## Servidor MCP opcional
                  Este CLI incluye un servidor MCP nativo por stdio: ejecuta `sdd mcp` para exponer `sdd_status`, `sdd_lint`, `sdd_next`, `sdd_brief`, `sdd_backlog_add` y `sdd_task_done`.
                  """
                : $"""
                  # Instrucciones para agentes — {project} (SDD-Kit · modo clásico)

                  Este repositorio usa **SDD-Kit** en modo **clásico** (especificaciones formales en `docs/specs/`).

                  ## Protocolo obligatorio del agente
                  1. **Al iniciar sesión**: lee `docs/AGENT_STATE.md` y verifica la spec de referencia.
                  2. **Brief acotado**: usa `sdd agent-brief <SPEC> <Pn> --pour agente` antes de codear.
                  3. **Sin inventar prosa de negocio**: toda decisión abierta (`Dn`) la ratifica el responsable con `sdd decide`.
                  4. **Regla anti-olvido**: registra ideas diferidas con `sdd backlog add "<descripción>"`.
                  5. **Antes de commitear**: ejecuta `sdd lint` (0 errores) y mantén los tests en verde.
                  """,
            "fr" => agile
                ? $"""
                  # Instructions pour agents — {project} (SDD-Kit · mode agile)

                  Ce dépôt utilise **SDD-Kit** en mode **agile** (épiques, cas d'usage, backlog et sprints vérifiables).

                  ## Protocole obligatoire de l'agent
                  1. **En début de session** : lire `docs/SPRINT.md` et `docs/AGENT_STATE.md`, ou exécuter `sdd next --json`.
                  2. **Une tâche à la fois** : générer le contexte exact avec `sdd agent-brief <EPIC> <T-ID> --pour agent`. Respecter la section **Hors périmètre** de l'épique.
                  3. **Vérification exécutable** : fermer chaque tâche via `sdd task done <T-ID>` (exécute la commande `verify:` réelle et bloque si elle échoue).
                  4. **Règle anti-oubli** : enregistrer immédiatement toute idée hors périmètre avec `sdd backlog add "<description>" --prio P2`.
                  5. **Avant tout commit** : exécuter `sdd lint` (0 erreur) et mettre à jour `docs/AGENT_STATE.md`.

                  ## Serveur MCP intégré
                  Lancer `sdd mcp` (stdio JSON-RPC 2.0) pour exposer `sdd_status`, `sdd_lint`, `sdd_next`, `sdd_brief`, `sdd_backlog_add` et `sdd_task_done`.
                  """
                : $"""
                  # Instructions pour agents — {project} (SDD-Kit · mode classique)

                  Ce dépôt utilise **SDD-Kit** en mode **classique** (spécifications dans `docs/specs/`).

                  ## Protocole obligatoire de l'agent
                  1. **En début de session** : lire `docs/AGENT_STATE.md` et vérifier la spec de référence.
                  2. **Brief borné** : utiliser `sdd agent-brief <SPEC> <Pn> --pour agent` avant d'écrire du code.
                  3. **Décisions humaines** : toute décision ouverte (`Dn`) est ratifiée par le responsable via `sdd decide`.
                  4. **Règle anti-oubli** : consigner toute idée différée avec `sdd backlog add "<description>"`.
                  5. **Avant tout commit** : exécuter `sdd lint` (0 erreur) et vérifier les tests.
                  """,
            _ => agile
                ? $"""
                  # Agent instructions — {project} (SDD-Kit · agile mode)

                  This repository uses **SDD-Kit** in **agile mode** (lightweight epics, inline use cases, backlog, and verifiable sprints).

                  ## Mandatory agent protocol
                  1. **Session start**: read `docs/SPRINT.md` and `docs/AGENT_STATE.md`, or run `sdd next --json`.
                  2. **One task at a time**: generate focused context via `sdd agent-brief <EPIC> <T-ID> --pour agent`. Respect the epic's **Out of scope** section.
                  3. **Real executable verification**: close tasks with `sdd task done <T-ID>` — it runs the task's `verify:` command and refuses to close if verification fails.
                  4. **Anti-forgetting rule**: capture any out-of-scope idea immediately with `sdd backlog add "<description>" --prio P2`.
                  5. **Before committing**: run `sdd lint` (must report 0 errors) and update `docs/AGENT_STATE.md`.

                  ## Built-in MCP server
                  Run `sdd mcp` (JSON-RPC 2.0 over stdio) to expose `sdd_status`, `sdd_lint`, `sdd_next`, `sdd_brief`, `sdd_backlog_add`, and `sdd_task_done`.
                  """
                : $"""
                  # Agent instructions — {project} (SDD-Kit · classic mode)

                  This repository uses **SDD-Kit** in **classic mode** (formal specs under `docs/specs/`).

                  ## Mandatory agent protocol
                  1. **Session start**: read `docs/AGENT_STATE.md` and verify the reference spec.
                  2. **Bounded brief**: run `sdd agent-brief <SPEC> <Pn> --pour agent` before coding.
                  3. **Human decisions**: open decisions (`Dn`) are ratified by the owner via `sdd decide`.
                  4. **Anti-forgetting rule**: record deferred ideas with `sdd backlog add "<description>"`.
                  5. **Before committing**: run `sdd lint` (0 errors) and keep tests green.
                  """,
        };
    }
}
