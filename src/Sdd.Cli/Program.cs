using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace Sdd;

/// <summary>
/// SDD-Kit CLI v1 — doctrine + arbitre + trace (init, new, lint, status,
/// decide, trace, agent-brief, adopt).
/// Frontière dure : la CLI fournit squelette, arbitre et trace ;
/// elle n'écrit jamais de prose de spec. Zéro dépendance NuGet (BCL seul).
/// </summary>
public static class Program
{
    public const string DoctrineVersion = "1.1";

    public static int Main(string[] args)
    {
        try
        {
            return Run(args);
        }
        catch (UnauthorizedAccessException ex)
        {
            Err($"accès refusé : {ex.Message}");
            return 2;
        }
        catch (IOException ex)
        {
            Err($"erreur d'entrée/sortie : {ex.Message}");
            return 3;
        }
        catch (InvalidOperationException ex)
        {
            Err($"opération invalide : {ex.Message}");
            return 4;
        }
        catch (Exception ex)
        {
            // Filet de sécurité final : message sobre sans trace de pile
            Err($"erreur inattendue : {ex.Message}");
            return 5;
        }
    }

    private static int Run(string[] args)
    {
        if (args.Length == 0)
        {
            PrintUsage();
            return 1;
        }

        string root = Directory.GetCurrentDirectory();
        // `sdd <cmd> --help` : usage globale, exit 0 (jamais exécuter l'action)
        if (args.Length > 1 && (args[1] == "--help" || args[1] == "-h"))
        {
            return PrintUsage();
        }

        return args[0] switch
        {
            "init" => Init(args[1..]),
            "adopt" => Adopt.Run(root, args[1..]),
            "new" => New(args[1..]),
            "lint" => LintCmd(root, args[1..]),
            "status" => StatusCmd(root, args[1..]),
            "decide" => Decide.Run(root, args[1..]),
            "trace" => Trace.Run(root, args[1..]),
            "agent-brief" => Brief.Run(root, args[1..]),
            "backlog" => Agile.BacklogRun(root, args[1..]),
            "sprint" => Agile.SprintRun(root, args[1..]),
            "task" => Agile.TaskRun(root, args[1..]),
            "next" => Agile.NextRun(root, args[1..]),
            "harness" => Harness.Run(root, args[1..]),
            "mcp" => McpServer.Run(root),
            "--version" or "-v" => PrintVersion(),
            "help" or "--help" or "-h" => PrintUsage(),
            _ => UnknownCommand(args[0]),
        };
    }

    private static int LintCmd(string root, string[] args)
    {
        var inconnus = args.Where(a => a != "--ci" && a != "--json").ToList();
        if (inconnus.Count > 0)
        {
            Err($"arguments inconnus : {string.Join(' ', inconnus)} — usage : sdd lint [--ci] [--json]");
            return 1;
        }

        return Lint.Run(root, ci: args.Contains("--ci"), json: args.Contains("--json"));
    }

    private static int StatusCmd(string root, string[] args)
    {
        var inconnus = args.Where(a => a != "--json").ToList();
        if (inconnus.Count > 0)
        {
            Err($"argument inconnu : « {inconnus[0]} » — usage : sdd status [--json]");
            return 1;
        }

        return Status.Run(root, json: args.Contains("--json"));
    }

    private static int UnknownCommand(string cmd)
    {
        Err($"commande inconnue : « {cmd} »");
        PrintUsage();
        return 1;
    }

    private static int PrintVersion()
    {
        string v = typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "inconnue";
        Console.WriteLine($"sdd {v} — doctrine v{DoctrineVersion} embarquée");
        return 0;
    }

    private static int PrintUsage()
    {
        string ui = Environment.GetEnvironmentVariable("SDD_LANG") is { Length: > 0 } envLang && Locale.IsSupported(envLang)
            ? Locale.Normalize(envLang)
            : Locale.DisplayLang(TomlLite.Load(Directory.GetCurrentDirectory()).Lang);

        if (ui == "es")
        {
            Console.WriteLine("""
                sdd — SDD-Kit CLI (modos classic y agile · idiomas fr|en|es)

                Uso:
                  sdd init --name <nombre> [--lang fr|en|es] [--mode classic|agile] [--harness agents|claude|cursor|copilot|all]
                                             inicializa un proyecto SDD (alias: --projet / -n ; -y usa el nombre de carpeta)
                  sdd adopt --name <nombre> [--lang fr|en|es] [--mode classic|agile] [--harness ...]
                                             adopta un repo existente: audita → BACKLOG + estructura SDD
                  sdd new <FAMILIA>          crea SPEC-<FAMILIA>.md (classic) o EPIC-<FAMILIA>.md (agile)
                  sdd lint [--ci] [--json]   validador SDD-L001..L008 (classic) o SDD-A001..A004 (agile)
                  sdd status [--json]        tablero ASCII (o JSON) del proyecto
                  sdd decide <SPEC> <Dn> "<texto>" --ratificada [--force]
                                             ratifica una decisión + Historial + commit atómico (alias: --ratifiee/--ratified)
                  sdd trace <REQ>            commits, fases y estado de una REQ
                  sdd agent-brief <SPEC|EPIC> <Pn|T-ID|UC-ID> --para <agente>
                                             prompt compacto y autocontenido para agente IA (alias: --pour/--for)
                  sdd backlog add|list|done|promote ...
                                             gestiona docs/BACKLOG.md (captura, listado, cierre, promoción a épica)
                  sdd sprint start "<objetivo>" | sdd sprint close [--force]
                                             abre o archiva el sprint activo (docs/SPRINT.md)
                  sdd task add|verify|done ...
                                             añade, verifica o cierra tareas (done ejecuta el comando verify: real)
                  sdd next [--json]          muestra la siguiente tarea abierta del sprint y su brief
                  sdd harness <agents|claude|cursor|copilot|all> [--force]
                                             genera archivos de conexión automática para harnesses/editores IA
                  sdd mcp                    inicia el servidor MCP nativo por stdio (JSON-RPC 2.0)
                  sdd --version              versión instalada
                  sdd help                   esta ayuda

                Cero dependencias NuGet ; la CLI nunca inventa prosa de negocio.
                """);
            return 0;
        }

        if (ui == "en")
        {
            Console.WriteLine("""
                sdd — SDD-Kit CLI (classic & agile modes · languages fr|en|es)

                Usage:
                  sdd init --name <name> [--lang fr|en|es] [--mode classic|agile] [--harness agents|claude|cursor|copilot|all]
                                             scaffolds a greenfield SDD project (alias: --projet / -n ; -y uses cwd name)
                  sdd adopt --name <name> [--lang fr|en|es] [--mode classic|agile] [--harness ...]
                                             brownfield on-ramp: audit → BACKLOG + SDD infrastructure
                  sdd new <FAMILY>           creates SPEC-<FAMILY>.md (classic) or EPIC-<FAMILY>.md (agile)
                  sdd lint [--ci] [--json]   rules referee SDD-L001..L008 (classic) or SDD-A001..A004 (agile)
                  sdd status [--json]        ASCII dashboard (or structured JSON)
                  sdd decide <SPEC> <Dn> "<text>" --ratified [--force]
                                             ratifies a decision + History + atomic commit (alias: --ratifiee/--ratificada)
                  sdd trace <REQ>            commits, phases, tasks, and status for a REQ
                  sdd agent-brief <SPEC|EPIC> <Pn|T-ID|UC-ID> --for <agent>
                                             self-contained prompt for a bounded AI agent (alias: --pour/--para)
                  sdd backlog add|list|done|promote ...
                                             manage docs/BACKLOG.md (add, list, close, promote to epic)
                  sdd sprint start "<goal>" | sdd sprint close [--force]
                                             starts or archives the active sprint (docs/SPRINT.md)
                  sdd task add|verify|done ...
                                             add, verify, or close tasks (done executes the real verify: command)
                  sdd next [--json]          prints the next open sprint task and ready-to-run brief command
                  sdd harness <agents|claude|cursor|copilot|all> [--force]
                                             generates auto-discovery instructions for AI editors/harnesses
                  sdd mcp                    starts the built-in stdio MCP server (JSON-RPC 2.0)
                  sdd --version              installed version
                  sdd help                   this help text

                Zero NuGet dependencies; the CLI never invents spec prose.
                """);
            return 0;
        }

        Console.WriteLine("""
            sdd — SDD-Kit CLI (modes classic & agile · langues fr|en|es)

            Usage :
              sdd init --projet <nom> [--lang fr|en|es] [--mode classic|agile] [--harness agents|claude|cursor|copilot|all]
                                         initialise un projet SDD greenfield (alias : --name / -n ; -y = nom du dossier)
              sdd adopt --projet <nom> [--lang fr|en|es] [--mode classic|agile] [--harness ...]
                                         onramp brownfield : audit → BACKLOG, puis infrastructures SDD
              sdd new <FAMILLE>          crée SPEC-<FAMILLE>.md (classic) ou EPIC-<FAMILLE>.md (agile)
                                         dans la langue du projet (zéro prose inventée)
              sdd lint [--ci] [--json]   arbitre SDD-L001..L008 (classic) ou SDD-A001..A004 (agile)
              sdd status [--json]        tableau ASCII normatif ou JSON structuré
              sdd decide <SPEC> <Dn> "<texte>" --ratifiee [--force]
                                         ratifie une décision + Historique + commit atomique
              sdd trace <REQ>            commits, phases, tâches et statut global d'une REQ
              sdd agent-brief <SPEC|EPIC> <Pn|T-ID|UC-ID> --pour <agent>
                                         prompt auto-suffisant pour agent borné
              sdd backlog add|list|done|promote ...
                                         gère docs/BACKLOG.md (ajout, liste, clôture, promotion en épique)
              sdd sprint start "<objectif>" | sdd sprint close [--force]
                                         démarre ou clôture le sprint actif (docs/SPRINT.md)
              sdd task add|verify|done ...
                                         gère les tâches du sprint (done exécute réellement la commande verify:)
              sdd next [--json]          affiche la prochaine tâche ouverte du sprint et son brief
              sdd harness <agents|claude|cursor|copilot|all> [--force]
                                         connecte automatiquement les harnesses IA (AGENTS.md, CLAUDE.md, Cursor, Copilot)
              sdd mcp                    démarre le serveur MCP natif sur stdio (JSON-RPC 2.0)
              sdd --version              version installée
              sdd help                   ce texte

            Zéro dépendance NuGet ; la CLI n'écrit jamais de prose de spec.
            """);
        return 0;
    }

    // ---------- init ----------

    private static int Init(string[] args)
    {
        string? nom = null;
        string lang = Locale.Default;
        string mode = ProjectMode.Default;
        string? harness = null;
        bool useCwdName = false;
        for (int i = 0; i < args.Length; i++)
        {
            if ((args[i] == "--projet" || args[i] == "--name" || args[i] == "-n") && i + 1 < args.Length)
            {
                nom = args[++i];
            }
            else if (args[i] == "--lang" && i + 1 < args.Length)
            {
                lang = args[++i];
            }
            else if (args[i] == "--mode" && i + 1 < args.Length)
            {
                mode = args[++i];
            }
            else if (args[i] == "--harness" && i + 1 < args.Length)
            {
                harness = args[++i];
            }
            else if (args[i] == "--yes" || args[i] == "-y")
            {
                useCwdName = true;
            }
            else
            {
                Err($"argument inconnu : « {args[i]} » — usage : sdd init --projet <nom> [--lang {Locale.Describe()}] [--mode {ProjectMode.Describe()}] [--harness {Harness.Describe()}]");
                return 1;
            }
        }

        string root = Directory.GetCurrentDirectory();
        if (string.IsNullOrWhiteSpace(nom) && useCwdName)
        {
            nom = Path.GetFileName(root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        }

        if (string.IsNullOrWhiteSpace(nom))
        {
            Err($"usage : sdd init --projet <nom> [--lang {Locale.Describe()}] [--mode {ProjectMode.Describe()}] [--harness {Harness.Describe()}]  (ou `-y` pour utiliser le nom du dossier)");
            return 1;
        }

        if (!Locale.IsSupported(lang))
        {
            Err($"langue invalide : « {lang} » (attendu : {Locale.Describe()})");
            return 1;
        }

        if (!ProjectMode.IsSupported(mode))
        {
            Err($"mode invalide : « {mode} » (attendu : {ProjectMode.Describe()})");
            return 1;
        }

        if (harness is not null && !Harness.IsSupported(harness))
        {
            Err($"harness invalide : « {harness} » (attendu : {Harness.Describe()})");
            return 1;
        }

        lang = Locale.Normalize(lang);
        mode = ProjectMode.Normalize(mode);

        if (!Regex.IsMatch(nom, @"^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$"))
        {
            Err($"nom de projet invalide : « {nom} » (lettres, chiffres, point, tiret, underscore ; ≤ 64 caractères)");
            return 1;
        }

        var files = Scaffold.Build(root, nom, lang, mode: mode);

        var conflicts = files.Keys.Where(File.Exists).ToList();
        if (conflicts.Count > 0)
        {
            Err("projet SDD déjà initialisé ou fichiers en collision :");
            foreach (var c in conflicts)
            {
                Console.Error.WriteLine($"  - {Relative(root, c)}");
            }
            Err("`sdd init` n'écrase jamais des fichiers existants (doctrine : tree propre, zéro surprise).");
            return 1;
        }

        foreach (var (path, content) in files)
        {
            Write(root, path, content);
            Console.WriteLine($"  créé  {Relative(root, path)}");
        }

        string itemsDir = Path.Combine(root, "docs", mode == "agile" ? "epics" : "specs");
        Directory.CreateDirectory(itemsDir);
        Console.WriteLine($"  créé  {Relative(root, itemsDir)}/");

        if (harness is not null)
        {
            Harness.Generate(root, nom, lang, mode, harness, force: false, Console.Out);
        }

        Console.WriteLine();
        Console.WriteLine($"Projet SDD « {nom} » initialisé (mode {mode}, langue {lang}, doctrine v{DoctrineVersion} pin).");
        Console.WriteLine("Premier réflexe : commit initial contenant tous ces artefacts, puis `sdd new <FAMILLE>`.");
        return 0;
    }

    // ---------- new ----------

    private static int New(string[] args)
    {
        if (args.Length != 1 || string.IsNullOrWhiteSpace(args[0]))
        {
            Err("usage : sdd new <FAMILLE>  (MAJUSCULES, chiffres, tirets — ex. PORTAIL-CITOYEN)");
            return 1;
        }

        string famille = args[0];
        if (!Regex.IsMatch(famille, @"^[A-Z][A-Z0-9]*(-[A-Z0-9]+)*$"))
        {
            Err($"FAMILLE invalide : « {famille} » (attendu : MAJUSCULES, chiffres et tirets, ex. VIZ-LIGNAGE)");
            return 1;
        }

        string root = Directory.GetCurrentDirectory();
        if (!File.Exists(Path.Combine(root, "sdd.toml")))
        {
            Err("aucun projet SDD ici (sdd.toml absent) — exécutez d'abord `sdd init --projet <nom>`.");
            return 1;
        }

        TomlLite.ProjectMeta meta = TomlLite.Load(root);
        string lang = meta.EffectiveLang;
        string mode = meta.EffectiveMode;
        bool agile = meta.IsAgile;

        string date = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string target = agile
            ? Path.Combine(root, "docs", "epics", $"EPIC-{famille}.md")
            : Path.Combine(root, "docs", "specs", $"SPEC-{famille}.md");
        if (File.Exists(target))
        {
            Err($"{Relative(root, target)} existe déjà — la CLI n'écrase pas un document existant.");
            return 1;
        }

        string template = agile ? $"epic-template.{lang}.md" : $"spec-template.{lang}.md";
        string content = Resource(template)
            .Replace("{{FAMILLE}}", famille)
            .Replace("{{DATE}}", date);

        Write(root, target, content);
        Console.WriteLine($"  créé  {Relative(root, target)}  ({lang}, {mode})");

        string agentState = Path.Combine(root, "docs", "AGENT_STATE.md");
        if (RegisterInFlight(agentState, famille, date, lang, mode))
        {
            Console.WriteLine($"  mis à jour  {Relative(root, agentState)} ({(agile ? "épique en vol" : "spécification en vol")})");
        }

        Console.WriteLine();
        if (agile)
        {
            Console.WriteLine("Épique squelette : complétez l'objectif et les cas d'usage (UC-*), puis lancez `sdd sprint start` / `sdd task add`.");
        }
        else
        {
            Console.WriteLine("Brouillon squelette : chaque placeholder est du texte à écrire par l'humain, jamais par l'outil.");
            Console.WriteLine($"Prochaine étape : ratification par le responsable, puis commit « docs({famille.ToLowerInvariant()}): ... ».");
        }

        return 0;
    }

    private static bool RegisterInFlight(string agentStatePath, string famille, string date, string lang, string mode)
    {
        if (!File.Exists(agentStatePath))
        {
            return false;
        }

        string text = File.ReadAllText(agentStatePath);
        string entry = Scaffold.InFlightEntry(lang, famille, date, mode);
        string marker = Scaffold.EnVolMarker(lang);
        string section = Scaffold.InFlightSection(lang);
        string token = ProjectMode.IsAgile(mode) ? $"EPIC-{famille}.md —" : $"SPEC-{famille}.md —";
        if (text.Contains(token, StringComparison.Ordinal))
        {
            return false; // déjà consignée
        }

        int idx = text.IndexOf(section, StringComparison.Ordinal);
        if (idx < 0)
        {
            File.WriteAllText(agentStatePath, text.TrimEnd() + "\n\n" + section + "\n\n" + entry + "\n", new UTF8Encoding(false));
            return true;
        }

        int markerPos = text.IndexOf(marker, StringComparison.Ordinal);
        if (markerPos >= 0 && markerPos > idx)
        {
            text = text.Replace(marker, entry);
        }
        else
        {
            int after = idx + section.Length;
            int nextSection = text.IndexOf("\n## ", after, StringComparison.Ordinal);
            int insertAt = nextSection < 0 ? text.Length : nextSection;
            string head = text[..insertAt].TrimEnd();
            string tail = nextSection < 0 ? "" : text[insertAt..];
            text = head + "\n\n" + entry + "\n\n" + tail.TrimStart('\n');
        }

        File.WriteAllText(agentStatePath, text, new UTF8Encoding(false));
        return true;
    }

    // ---------- communs ----------

    internal static void Write(string root, string path, string content)
    {
        // Garde-fou path traversal : résoudre le chemin absolu et vérifier l'appartenance au projet
        string absPath = Path.GetFullPath(path);
        string absRoot = Path.GetFullPath(root);
        if (!absPath.StartsWith(absRoot + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            && absPath != absRoot)
        {
            throw new UnauthorizedAccessException(
                $"chemin hors du projet : {Path.GetRelativePath(absRoot, absPath)} — refusé par sécurité");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(absPath)!);
        File.WriteAllText(absPath, content, new UTF8Encoding(false));
    }

    public static string Resource(string suffix) => Resources.Get(suffix);

    internal static string Relative(string root, string path) =>
        Path.GetRelativePath(root, path).Replace('\\', '/');

    private static void Err(string msg) => Console.Error.WriteLine($"✖ {msg}");
}
