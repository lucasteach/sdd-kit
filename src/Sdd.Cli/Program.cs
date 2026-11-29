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
            "--version" or "-v" => PrintVersion(),
            "help" or "--help" or "-h" => PrintUsage(),
            _ => UnknownCommand(args[0]),
        };
    }

    private static int LintCmd(string root, string[] args)
    {
        var inconnus = args.Where(a => a != "--ci").ToList();
        if (inconnus.Count > 0)
        {
            Err($"arguments inconnus : {string.Join(' ', inconnus)} — usage : sdd lint [--ci]");
            return 1;
        }

        return Lint.Run(root, ci: args.Contains("--ci"));
    }

    private static int StatusCmd(string root, string[] args)
    {
        if (args.Length > 0)
        {
            Err($"argument inconnu : « {args[0]} » — usage : sdd status");
            return 1;
        }

        return Status.Run(root);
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
        Console.WriteLine("""
            sdd — SDD-Kit CLI (v1 complète : P1–P4)

            Usage :
              sdd init --projet <nom> [--lang fr|en]
                                         initialise un projet SDD greenfield dans le cwd
                                         (artefacts générés dans la langue du projet ; défaut en)
              sdd adopt --projet <nom> [--lang fr|en]
                                         onramp brownfield : audit → BACKLOG, puis infrastructures SDD
              sdd new <FAMILLE>          crée docs/specs/SPEC-<FAMILLE>.md dans la langue du projet
                                         (Brouillon, placeholders, zéro prose inventée)
              sdd lint [--ci]            arbitre SDD-L001..L008 (--ci : sortie condensée + exit code CI)
              sdd status                 tableau ASCII normatif (Annexe A)
              sdd decide <SPEC> <Dn> "<texte>" --ratifiee
                                         ratifie une décision + Historique + commit atomique
              sdd trace <REQ>            commits, phases, tâches et statut global d'une REQ
              sdd agent-brief <SPEC> <Pn> --pour <agent>
                                         prompt auto-suffisant pour agent borné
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
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--projet" && i + 1 < args.Length)
            {
                nom = args[++i];
            }
            else if (args[i] == "--lang" && i + 1 < args.Length)
            {
                lang = args[++i];
            }
            else
            {
                Err($"argument inconnu : « {args[i]} » — usage : sdd init --projet <nom> [--lang {Locale.Describe()}]");
                return 1;
            }
        }

        if (string.IsNullOrWhiteSpace(nom))
        {
            Err($"usage : sdd init --projet <nom> [--lang {Locale.Describe()}]");
            return 1;
        }

        if (!Locale.IsSupported(lang))
        {
            Err($"langue invalide : « {lang} » (attendu : {Locale.Describe()})");
            return 1;
        }

        lang = Locale.Normalize(lang);

        if (!Regex.IsMatch(nom, @"^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$"))
        {
            Err($"nom de projet invalide : « {nom} » (lettres, chiffres, point, tiret, underscore ; ≤ 64 caractères)");
            return 1;
        }

        string root = Directory.GetCurrentDirectory();
        var files = Scaffold.Build(root, nom, lang);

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

        string specsDir = Path.Combine(root, "docs", "specs");
        Directory.CreateDirectory(specsDir);
        Console.WriteLine($"  créé  {Relative(root, specsDir)}/");

        Console.WriteLine();
        Console.WriteLine($"Projet SDD « {nom} » initialisé (langue {lang}, doctrine v{DoctrineVersion} pin).");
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

        // artefacts générés dans la langue déclarée par le projet (défaut : en)
        string lang = TomlLite.Load(root).EffectiveLang;

        string date = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string target = Path.Combine(root, "docs", "specs", $"SPEC-{famille}.md");
        if (File.Exists(target))
        {
            Err($"{Relative(root, target)} existe déjà — la CLI n'écrase pas une spec en cours de ratification.");
            return 1;
        }

        string content = Resource($"spec-template.{lang}.md")
            .Replace("{{FAMILLE}}", famille)
            .Replace("{{DATE}}", date);

        Write(root, target, content);
        Console.WriteLine($"  créé  {Relative(root, target)}  ({lang})");

        string agentState = Path.Combine(root, "docs", "AGENT_STATE.md");
        if (RegisterInFlight(agentState, famille, date, lang))
        {
            Console.WriteLine($"  mis à jour  {Relative(root, agentState)} (spécification en vol)");
        }

        Console.WriteLine();
        Console.WriteLine("Brouillon squelette : chaque placeholder est du texte à écrire par l'humain, jamais par l'outil.");
        Console.WriteLine($"Prochaine étape : ratification par le responsable, puis commit « docs({famille.ToLowerInvariant()}): ... ».");
        return 0;
    }

    private static bool RegisterInFlight(string agentStatePath, string famille, string date, string lang)
    {
        if (!File.Exists(agentStatePath))
        {
            return false;
        }

        string text = File.ReadAllText(agentStatePath);
        string entry = Scaffold.InFlightEntry(lang, famille, date);
        string marker = Scaffold.EnVolMarker(lang);
        string section = Scaffold.InFlightSection(lang);
        if (text.Contains($"SPEC-{famille}.md —", StringComparison.Ordinal))
        {
            return false; // déjà consignée (Brouillon ou Draft, selon la locale)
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
