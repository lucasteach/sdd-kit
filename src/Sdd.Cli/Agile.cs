using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Sdd;

/// <summary>
/// Mode agile SDD-Kit (<c>[projet] mode = "agile"</c>) :
/// épiques légères (<c>docs/epics/EPIC-*.md</c>) contenant leurs cas d'usage (<c>UC-*</c>),
/// backlog rapide (<c>docs/BACKLOG.md</c>), sprint actif commité (<c>docs/SPRINT.md</c>)
/// et tâches vérifiables (<c>T-XX</c>).
/// </summary>
public static class Agile
{
    private const int Inner = 62;
    private const int ModeCol = 42;
    private const int ProgEndCol = 58;

    private static readonly Regex EpicToken = new(@"EPIC-[A-Z][A-Z0-9-]*", RegexOptions.Compiled);
    private static readonly Regex UcHeaderRx = new(@"^###\s+(UC-[A-Za-z0-9-]+)\b", RegexOptions.Compiled);
    private static readonly Regex TaskLineRx = new(
        @"^- \[(?<done>[ x])\]\s+\*\*(?<id>T-\d+)\*\*\s+\[(?<ref>[^\]]+)\]\s+(?<title>.+?)(?:\s*\|\s*verify:\s*(?<verify>.*?))?(?:\s*<!--.*?-->)?\s*$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex BacklogLineRx = new(
        @"^- \[(?<done>[ x])\]\s+(?:\*\*)?(?<id>[A-Z]+-\d+)(?:\*\*)?\s*(?:\[(?<prio>P[1-3])\])?\s*(?<rest>.+)$",
        RegexOptions.Compiled);

    private static readonly string[] AllowedNonUcTags = { "bug", "chore", "tech" };

    // ---------- sdd backlog ----------

    public static int BacklogRun(string root, string[] args, TextWriter? writer = null)
    {
        writer ??= Console.Out;
        if (args.Length == 0)
        {
            return UsageErr("usage : sdd backlog add \"<desc>\" [--prio P1|P2|P3] | list [--open|--closed] [--json] | done <BKL-ID> | promote <BKL-ID> [--epic <FAMILLE>]");
        }

        return args[0] switch
        {
            "add" => BacklogAdd(root, args[1..], writer),
            "list" => BacklogList(root, args[1..], writer),
            "done" => BacklogDone(root, args[1..], writer),
            "promote" => BacklogPromote(root, args[1..], writer),
            _ => UsageErr($"sous-commande backlog inconnue : « {args[0]} » — attendu : add | list | done | promote"),
        };
    }

    private static int BacklogAdd(string root, string[] args, TextWriter writer)
    {
        if (args.Length < 1)
        {
            return UsageErr("usage : sdd backlog add \"<description>\" [--prio P1|P2|P3] [--origin <origine>]");
        }

        string backlogPath = Path.Combine(root, "docs", "BACKLOG.md");
        if (!File.Exists(backlogPath))
        {
            return UsageErr("docs/BACKLOG.md absent — exécutez d'abord `sdd init`.");
        }

        string? desc = null;
        string prio = "P2";
        string origin = "cli";
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--prio" && i + 1 < args.Length)
            {
                prio = args[++i].ToUpperInvariant();
            }
            else if (args[i] == "--origin" && i + 1 < args.Length)
            {
                origin = args[++i].Trim();
            }
            else if (args[i].StartsWith('-'))
            {
                return UsageErr($"argument inconnu : « {args[i]} » — usage : sdd backlog add \"<description>\" [--prio P1|P2|P3] [--origin <origine>]");
            }
            else if (desc is null)
            {
                desc = args[i].Trim();
            }
            else
            {
                return UsageErr($"argument inattendu : « {args[i]} »");
            }
        }

        if (string.IsNullOrWhiteSpace(desc))
        {
            return UsageErr("description vide — usage : sdd backlog add \"<description>\" [--prio P1|P2|P3]");
        }

        if (prio is not ("P1" or "P2" or "P3"))
        {
            return UsageErr($"priorité invalide : « {prio} » (attendu : P1, P2 ou P3)");
        }

        TomlLite.ProjectMeta meta = TomlLite.Load(root);
        string lang = meta.EffectiveLang;
        string text = File.ReadAllText(backlogPath).Replace("\r\n", "\n");
        int nextId = NextNumber(text, @"BKL-(\d+)");
        string id = $"BKL-{nextId:D3}";
        string date = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        string entry = lang switch
        {
            "fr" => $"- [ ] **{id}** [{prio}] ({date}, origine : {origin}) {desc} — ouvert",
            "es" => $"- [ ] **{id}** [{prio}] ({date}, origen : {origin}) {desc} — abierto",
            _ => $"- [ ] **{id}** [{prio}] ({date}, origin: {origin}) {desc} — open",
        };

        string[] emptyMarkers = { "_(vide)_", "_(empty)_", "_(vacío)_" };
        bool replaced = false;
        foreach (string marker in emptyMarkers)
        {
            if (text.Contains(marker, StringComparison.Ordinal))
            {
                text = text.Replace(marker, entry);
                replaced = true;
                break;
            }
        }

        if (!replaced)
        {
            text = text.TrimEnd() + "\n" + entry + "\n";
        }

        Program.Write(root, backlogPath, text.TrimEnd() + "\n");
        writer.WriteLine($"  ajouté  {id} [{prio}] → docs/BACKLOG.md");
        return 0;
    }

    private static int BacklogList(string root, string[] args, TextWriter writer)
    {
        bool onlyOpen = false, onlyClosed = false, json = false;
        foreach (string a in args)
        {
            if (a == "--open") onlyOpen = true;
            else if (a == "--closed") onlyClosed = true;
            else if (a == "--json") json = true;
            else return UsageErr($"argument inconnu : « {a} » — usage : sdd backlog list [--open|--closed] [--json]");
        }

        string backlogPath = Path.Combine(root, "docs", "BACKLOG.md");
        if (!File.Exists(backlogPath))
        {
            return UsageErr("docs/BACKLOG.md absent.");
        }

        var items = new List<(string Id, string Prio, bool Done, string Text)>();
        foreach (string line in File.ReadAllLines(backlogPath))
        {
            Match m = BacklogLineRx.Match(line);
            if (!m.Success) continue;
            bool done = m.Groups["done"].Value == "x";
            if (onlyOpen && done) continue;
            if (onlyClosed && !done) continue;
            items.Add((m.Groups["id"].Value, m.Groups["prio"].Value, done, m.Groups["rest"].Value.Trim()));
        }

        if (json)
        {
            writer.WriteLine(WriteJson(w =>
            {
                w.WriteStartObject();
                w.WriteNumber("count", items.Count);
                w.WritePropertyName("items");
                w.WriteStartArray();
                foreach (var it in items)
                {
                    w.WriteStartObject();
                    w.WriteString("id", it.Id);
                    w.WriteString("prio", it.Prio);
                    w.WriteBoolean("done", it.Done);
                    w.WriteString("text", it.Text);
                    w.WriteEndObject();
                }

                w.WriteEndArray();
                w.WriteEndObject();
            }));
            return 0;
        }

        if (items.Count == 0)
        {
            writer.WriteLine("  (aucune entrée correspondante dans docs/BACKLOG.md)");
            return 0;
        }

        foreach (var it in items)
        {
            string mark = it.Done ? "x" : " ";
            string prioTag = it.Prio.Length > 0 ? $" [{it.Prio}]" : "";
            writer.WriteLine($"  [{mark}] {it.Id}{prioTag}  {it.Text}");
        }

        return 0;
    }

    private static int BacklogDone(string root, string[] args, TextWriter writer)
    {
        if (args.Length != 1 || string.IsNullOrWhiteSpace(args[0]))
        {
            return UsageErr("usage : sdd backlog done <BKL-ID>");
        }

        string id = args[0].Trim().ToUpperInvariant();
        string backlogPath = Path.Combine(root, "docs", "BACKLOG.md");
        if (!File.Exists(backlogPath))
        {
            return UsageErr("docs/BACKLOG.md absent.");
        }

        string[] lines = File.ReadAllLines(backlogPath);
        bool found = false, already = false;
        for (int i = 0; i < lines.Length; i++)
        {
            Match m = BacklogLineRx.Match(lines[i]);
            if (m.Success && m.Groups["id"].Value.Equals(id, StringComparison.OrdinalIgnoreCase))
            {
                found = true;
                if (m.Groups["done"].Value == "x")
                {
                    already = true;
                }
                else
                {
                    lines[i] = "- [x]" + lines[i][5..];
                }

                break;
            }
        }

        if (!found) return UsageErr($"entrée introuvable dans docs/BACKLOG.md : « {id} »");
        if (already)
        {
            writer.WriteLine($"  no-op   {id} est déjà close.");
            return 0;
        }

        Program.Write(root, backlogPath, string.Join("\n", lines) + "\n");
        writer.WriteLine($"  clos    {id} → [x] dans docs/BACKLOG.md");
        return 0;
    }

    private static int BacklogPromote(string root, string[] args, TextWriter writer)
    {
        string? id = null;
        string? epicFamille = null;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--epic" && i + 1 < args.Length)
            {
                epicFamille = args[++i].Trim().ToUpperInvariant();
            }
            else if (args[i].StartsWith('-'))
            {
                return UsageErr($"argument inconnu : « {args[i]} » — usage : sdd backlog promote <BKL-ID> --epic <FAMILLE>");
            }
            else if (id is null)
            {
                id = args[i].Trim().ToUpperInvariant();
            }
        }

        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(epicFamille))
        {
            return UsageErr("usage : sdd backlog promote <BKL-ID> --epic <FAMILLE>");
        }

        if (!Regex.IsMatch(epicFamille, @"^[A-Z][A-Z0-9]*(-[A-Z0-9]+)*$"))
        {
            return UsageErr($"FAMILLE invalide : « {epicFamille} »");
        }

        string backlogPath = Path.Combine(root, "docs", "BACKLOG.md");
        if (!File.Exists(backlogPath)) return UsageErr("docs/BACKLOG.md absent.");

        string[] lines = File.ReadAllLines(backlogPath);
        int idx = -1;
        string summary = "";
        for (int i = 0; i < lines.Length; i++)
        {
            Match m = BacklogLineRx.Match(lines[i]);
            if (m.Success && m.Groups["id"].Value.Equals(id, StringComparison.OrdinalIgnoreCase))
            {
                idx = i;
                summary = Regex.Replace(m.Groups["rest"].Value, @"^\([^)]*\)\s*", "").Trim();
                summary = Regex.Replace(summary, @"\s*—\s*(ouvert|open|abierto|clos|closed|cerrado)\s*$", "", RegexOptions.IgnoreCase).Trim();
                break;
            }
        }

        if (idx < 0) return UsageErr($"entrée introuvable : « {id} »");

        TomlLite.ProjectMeta meta = TomlLite.Load(root);
        string lang = meta.EffectiveLang;
        string target = Path.Combine(root, "docs", "epics", $"EPIC-{epicFamille}.md");
        if (File.Exists(target))
        {
            return UsageErr($"docs/epics/EPIC-{epicFamille}.md existe déjà.");
        }

        string date = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string placeholder = lang switch { "fr" => "[À RATIFIER]", "es" => "[POR RATIFICAR]", _ => "[TO RATIFY]" };
        string epicContent = Program.Resource($"epic-template.{lang}.md")
            .Replace("{{FAMILLE}}", epicFamille)
            .Replace("{{DATE}}", date);
        // Remplace uniquement le premier placeholder (section Objectif/Goal/Objetivo) par l'origine backlog
        int firstPh = epicContent.IndexOf(placeholder, StringComparison.Ordinal);
        if (firstPh >= 0)
        {
            epicContent = epicContent[..firstPh] + $"{summary} (promu depuis {id})" + epicContent[(firstPh + placeholder.Length)..];
        }

        Program.Write(root, target, epicContent);
        lines[idx] = "- [x]" + lines[idx][5..] + $" → EPIC-{epicFamille}";
        Program.Write(root, backlogPath, string.Join("\n", lines) + "\n");
        writer.WriteLine($"  promu   {id} → docs/epics/EPIC-{epicFamille}.md");
        return 0;
    }

    // ---------- sdd sprint ----------

    public static int SprintRun(string root, string[] args, TextWriter? writer = null)
    {
        writer ??= Console.Out;
        if (args.Length == 0)
        {
            Console.Error.WriteLine("✖ usage : sdd sprint start \"<objectif>\" | sdd sprint close [--force]");
            return 1;
        }

        if (!File.Exists(Path.Combine(root, "sdd.toml")))
        {
            Console.Error.WriteLine("✖ aucun projet SDD ici (sdd.toml absent) — exécutez d'abord `sdd init --projet <nom> --mode agile`.");
            return 1;
        }

        return args[0] switch
        {
            "start" => SprintStart(root, args[1..], writer),
            "close" => SprintClose(root, args[1..], writer),
            _ => UsageErr($"sous-commande sprint inconnue : « {args[0]} » — usage : sdd sprint start \"<objectif>\" | sdd sprint close [--force]"),
        };
    }

    private static int SprintStart(string root, string[] args, TextWriter writer)
    {
        if (args.Length != 1 || string.IsNullOrWhiteSpace(args[0]))
        {
            return UsageErr("usage : sdd sprint start \"<objectif>\"");
        }

        string goal = args[0].Trim();
        TomlLite.ProjectMeta meta = TomlLite.Load(root);
        string lang = meta.EffectiveLang;
        string sprintPath = Path.Combine(root, "docs", "SPRINT.md");
        string archivePath = Path.Combine(root, "docs", "SPRINTS-ARCHIVE.md");

        SprintState current = LoadSprint(sprintPath);
        if (current.IsActive)
        {
            return UsageErr($"sprint {current.Id} déjà actif (« {current.Goal} ») — clôturez-le d'abord avec `sdd sprint close`.");
        }

        int maxArchive = File.Exists(archivePath) ? NextNumber(File.ReadAllText(archivePath), @"S-(\d+)") - 1 : 0;
        int maxCurrent = File.Exists(sprintPath) ? NextNumber(File.ReadAllText(sprintPath), @"S-(\d+)") - 1 : 0;
        string id = $"S-{Math.Max(maxArchive, maxCurrent) + 1:D2}";
        string date = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        string content = lang switch
        {
            "fr" => $"""
                # SPRINT — {meta.Nom}

                ## Sprint actif

                - **ID** : {id}
                - **Objectif** : {goal}
                - **Statut** : Actif
                - **Démarré** : {date}

                ## Tâches

                _(aucune — lancer `sdd task add <UC-ID|bug|chore> "<titre>" --verify "<commande>"`)_

                """,
            "es" => $"""
                # SPRINT — {meta.Nom}

                ## Sprint activo

                - **ID**: {id}
                - **Objetivo**: {goal}
                - **Estado**: Activo
                - **Iniciado**: {date}

                ## Tareas

                _(ninguna — ejecutar `sdd task add <UC-ID|bug|chore> "<título>" --verify "<comando>"`)_

                """,
            _ => $"""
                # SPRINT — {meta.Nom}

                ## Active sprint

                - **ID**: {id}
                - **Goal**: {goal}
                - **Status**: Active
                - **Started**: {date}

                ## Tasks

                _(none — run `sdd task add <UC-ID|bug|chore> "<title>" --verify "<command>"`)_

                """,
        };

        Program.Write(root, sprintPath, content);
        writer.WriteLine($"  sprint  {id} démarré — {goal}");
        return 0;
    }

    private static int SprintClose(string root, string[] args, TextWriter writer)
    {
        bool force = args.Contains("--force");
        var unknown = args.Where(a => a != "--force").ToList();
        if (unknown.Count > 0)
        {
            return UsageErr($"argument inconnu : « {unknown[0]} » — usage : sdd sprint close [--force]");
        }

        string sprintPath = Path.Combine(root, "docs", "SPRINT.md");
        SprintState current = LoadSprint(sprintPath);
        if (!current.IsActive)
        {
            return UsageErr("aucun sprint actif à clôturer.");
        }

        int openCount = current.Tasks.Count(t => !t.Done);
        int doneCount = current.Tasks.Count(t => t.Done);
        if (openCount > 0 && !force)
        {
            return UsageErr($"sprint {current.Id} contient {openCount} tâche(s) ouverte(s) — terminez-les (`sdd task done`) ou passez `--force`.");
        }

        TomlLite.ProjectMeta meta = TomlLite.Load(root);
        string archivePath = Path.Combine(root, "docs", "SPRINTS-ARCHIVE.md");
        string date = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        var sb = new StringBuilder();
        if (File.Exists(archivePath))
        {
            sb.Append(File.ReadAllText(archivePath).Replace("\r\n", "\n").TrimEnd());
            sb.Append("\n\n");
        }
        else
        {
            sb.Append($"# SPRINTS ARCHIVE — {meta.Nom}\n\n");
        }

        sb.Append($"## {current.Id} — {current.Goal} ({date})\n\n");
        sb.Append($"- **Résultat** : {doneCount}/{current.Tasks.Count} tâches terminées{(openCount > 0 ? $" ({openCount} reportée(s))" : "")}\n");
        foreach (SprintTask t in current.Tasks)
        {
            string mark = t.Done ? "x" : " ";
            sb.Append($"- [{mark}] **{t.Id}** [{t.Ref}] {t.Title} | verify: {t.Verify}\n");
        }

        Program.Write(root, archivePath, sb.ToString());
        Program.Write(root, sprintPath, Scaffold.Sprint(meta.Nom, meta.EffectiveLang));
        writer.WriteLine($"  clôturé {current.Id} ({doneCount}/{current.Tasks.Count} tâches) → docs/SPRINTS-ARCHIVE.md");
        return 0;
    }

    // ---------- sdd task ----------

    public static int TaskRun(string root, string[] args, TextWriter? writer = null)
    {
        writer ??= Console.Out;
        if (args.Length == 0)
        {
            return UsageErr("usage : sdd task add <UC-ID|bug|chore|tech> \"<titre>\" --verify \"<cmd>\" | sdd task verify <T-ID> | sdd task done <T-ID> [--no-verify]");
        }

        return args[0] switch
        {
            "add" => TaskAdd(root, args[1..], writer),
            "verify" => TaskVerify(root, args[1..], writer),
            "done" => TaskDone(root, args[1..], writer),
            _ => UsageErr($"sous-commande task inconnue : « {args[0]} » — attendu : add | verify | done"),
        };
    }

    private static int TaskAdd(string root, string[] args, TextWriter writer)
    {
        string? refTag = null;
        string? title = null;
        string? verify = null;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--verify" && i + 1 < args.Length)
            {
                verify = args[++i].Trim();
            }
            else if (args[i].StartsWith('-'))
            {
                return UsageErr($"argument inconnu : « {args[i]} » — usage : sdd task add <UC-ID|bug|chore|tech> \"<titre>\" --verify \"<cmd>\"");
            }
            else if (refTag is null)
            {
                refTag = args[i].Trim();
            }
            else if (title is null)
            {
                title = args[i].Trim();
            }
            else
            {
                return UsageErr($"argument inattendu : « {args[i]} »");
            }
        }

        if (string.IsNullOrWhiteSpace(refTag) || string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(verify))
        {
            return UsageErr("usage : sdd task add <UC-ID|bug|chore|tech> \"<titre>\" --verify \"<cmd>\"");
        }

        string sprintPath = Path.Combine(root, "docs", "SPRINT.md");
        SprintState sprint = LoadSprint(sprintPath);
        if (!sprint.IsActive)
        {
            return UsageErr("aucun sprint actif — démarrez-en un avec `sdd sprint start \"<objectif>\"`.");
        }

        if (!IsValidTaskRef(root, refTag, out string? refErr))
        {
            return UsageErr(refErr!);
        }

        string text = File.ReadAllText(sprintPath).Replace("\r\n", "\n");
        int nextId = NextNumber(text, @"T-(\d+)");
        string taskId = $"T-{nextId:D2}";
        string line = $"- [ ] **{taskId}** [{refTag}] {title} | verify: {verify}";

        string[] emptyPatterns =
        {
            "_(aucune — lancer `sdd task add <UC-ID|bug|chore> \"<titre>\" --verify \"<commande>\"`)_",
            "_(none — run `sdd task add <UC-ID|bug|chore> \"<title>\" --verify \"<command>\"`)_",
            "_(ninguna — ejecutar `sdd task add <UC-ID|bug|chore> \"<título>\" --verify \"<comando>\"`)_",
        };

        bool replaced = false;
        foreach (string marker in emptyPatterns)
        {
            if (text.Contains(marker, StringComparison.Ordinal))
            {
                text = text.Replace(marker, line);
                replaced = true;
                break;
            }
        }

        if (!replaced)
        {
            text = text.TrimEnd() + "\n" + line + "\n";
        }

        Program.Write(root, sprintPath, text.TrimEnd() + "\n");
        writer.WriteLine($"  tâche   {taskId} [{refTag}] ajoutée au sprint {sprint.Id}");
        return 0;
    }

    private static int TaskVerify(string root, string[] args, TextWriter writer)
    {
        if (args.Length != 1 || string.IsNullOrWhiteSpace(args[0]))
        {
            return UsageErr("usage : sdd task verify <T-ID>");
        }

        string taskId = args[0].Trim().ToUpperInvariant();
        SprintState sprint = LoadSprint(Path.Combine(root, "docs", "SPRINT.md"));
        SprintTask? task = sprint.Tasks.FirstOrDefault(t => t.Id.Equals(taskId, StringComparison.OrdinalIgnoreCase));
        if (task is null)
        {
            return UsageErr($"tâche introuvable dans docs/SPRINT.md : « {taskId} »");
        }

        if (string.IsNullOrWhiteSpace(task.Verify))
        {
            return UsageErr($"tâche {taskId} sans commande `verify:` définie.");
        }

        var (exit, output) = RunShell(root, task.Verify);
        if (exit == 0)
        {
            writer.WriteLine($"  ✔ verify OK ({taskId}) : `{task.Verify}`");
            return 0;
        }

        writer.WriteLine($"  ✖ verify ÉCHEC ({taskId}, exit {exit}) : `{task.Verify}`");
        EmitTail(writer, output);
        return exit;
    }

    private static int TaskDone(string root, string[] args, TextWriter writer)
    {
        string? rawId = null;
        bool noVerify = false;
        foreach (string a in args)
        {
            if (a == "--no-verify")
            {
                noVerify = true;
            }
            else if (a.StartsWith('-'))
            {
                return UsageErr($"argument inconnu : « {a} » — usage : sdd task done <T-ID> [--no-verify]");
            }
            else if (rawId is null)
            {
                rawId = a;
            }
            else
            {
                return UsageErr($"argument inattendu : « {a} »");
            }
        }

        if (string.IsNullOrWhiteSpace(rawId))
        {
            return UsageErr("usage : sdd task done <T-ID> [--no-verify]");
        }

        string taskId = rawId.Trim().ToUpperInvariant();
        string sprintPath = Path.Combine(root, "docs", "SPRINT.md");
        if (!File.Exists(sprintPath))
        {
            return UsageErr("docs/SPRINT.md absent.");
        }

        string[] lines = File.ReadAllLines(sprintPath);
        int foundIdx = -1;
        bool alreadyDone = false;
        string verifyCmd = "";
        for (int i = 0; i < lines.Length; i++)
        {
            Match m = TaskLineRx.Match(lines[i]);
            if (m.Success && m.Groups["id"].Value.Equals(taskId, StringComparison.OrdinalIgnoreCase))
            {
                foundIdx = i;
                alreadyDone = m.Groups["done"].Value == "x";
                verifyCmd = m.Groups["verify"].Value.Trim();
                break;
            }
        }

        if (foundIdx < 0)
        {
            return UsageErr($"tâche introuvable dans docs/SPRINT.md : « {taskId} »");
        }

        if (alreadyDone)
        {
            writer.WriteLine($"  no-op   {taskId} est déjà marquée terminée.");
            return 0;
        }

        // Couche d'honnêteté : exécuter réellement la commande `verify:` avant de cocher [x]
        string evidence = "";
        if (!noVerify)
        {
            if (string.IsNullOrWhiteSpace(verifyCmd))
            {
                return UsageErr($"tâche {taskId} sans commande `verify:` — ajoutez-en une ou passez `--no-verify`.");
            }

            var (vExit, vOut) = RunShell(root, verifyCmd);
            if (vExit != 0)
            {
                writer.WriteLine($"  ✖ verify ÉCHEC ({taskId}, exit {vExit}) : `{verifyCmd}`");
                EmitTail(writer, vOut);
                writer.WriteLine($"  → {taskId} reste OUVERTE ([ ]) dans docs/SPRINT.md (corrigez ou utilisez `--no-verify`).");
                return 1;
            }

            string date = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            evidence = $" <!-- verified: {date} -->";
            writer.WriteLine($"  ✔ verify OK ({taskId}) : `{verifyCmd}`");
        }
        else
        {
            writer.WriteLine($"  ⚠ verify ignoré (--no-verify) pour {taskId}");
        }

        string baseLine = Regex.Replace(lines[foundIdx], @"\s*<!--\s*verified:.*?-->\s*$", "");
        lines[foundIdx] = "- [x]" + baseLine[5..] + evidence;
        Program.Write(root, sprintPath, string.Join("\n", lines) + "\n");
        writer.WriteLine($"  terminé {taskId} → [x] dans docs/SPRINT.md");
        return 0;
    }

    // ---------- sdd next ----------

    public static int NextRun(string root, string[] args, TextWriter? writer = null)
    {
        writer ??= Console.Out;
        bool json = false;
        foreach (string a in args)
        {
            if (a == "--json") json = true;
            else return UsageErr($"argument inconnu : « {a} » — usage : sdd next [--json]");
        }

        SprintState sprint = LoadSprint(Path.Combine(root, "docs", "SPRINT.md"));
        SprintTask? next = sprint.IsActive ? sprint.Tasks.FirstOrDefault(t => !t.Done) : null;
        Dictionary<string, string> ucs = CollectUseCases(root);
        string epic = next is not null && ucs.TryGetValue(next.Ref, out string? ep) ? ep : "";

        if (json)
        {
            writer.WriteLine(WriteJson(w =>
            {
                w.WriteStartObject();
                w.WriteBoolean("hasNext", next is not null);
                w.WriteBoolean("sprintActive", sprint.IsActive);
                w.WriteString("sprintId", sprint.Id);
                w.WriteString("sprintGoal", sprint.Goal);
                if (next is not null)
                {
                    w.WritePropertyName("task");
                    w.WriteStartObject();
                    w.WriteString("id", next.Id);
                    w.WriteString("ref", next.Ref);
                    w.WriteString("epic", epic);
                    w.WriteString("title", next.Title);
                    w.WriteString("verify", next.Verify);
                    w.WriteEndObject();
                }

                w.WriteEndObject();
            }));
            return 0;
        }

        if (!sprint.IsActive)
        {
            writer.WriteLine("  aucun sprint actif — lancez `sdd sprint start \"<objectif>\"`.");
            return 0;
        }

        if (next is null)
        {
            writer.WriteLine($"  ✔ toutes les tâches du sprint {sprint.Id} sont terminées — lancez `sdd sprint close`.");
            return 0;
        }

        writer.WriteLine($"  SPRINT  {sprint.Id} — {sprint.Goal}");
        writer.WriteLine($"  NEXT    {next.Id} [{next.Ref}] {next.Title}");
        if (epic.Length > 0)
        {
            writer.WriteLine($"  EPIC    docs/epics/{epic}.md");
            writer.WriteLine($"  BRIEF   sdd agent-brief {epic} {next.Id} --pour agent");
        }

        writer.WriteLine($"  VERIFY  {next.Verify}");
        return 0;
    }

    // ---------- sdd lint (mode agile) ----------

    public static int LintRun(string root, TomlLite.ProjectMeta meta, TextWriter writer, bool ci, bool json = false)
    {
        var findings = new List<Finding>();
        int checks = 0;

        string epicsDir = Path.Combine(root, "docs", "epics");
        var existingEpics = new HashSet<string>(
            Directory.Exists(epicsDir)
                ? Directory.GetFiles(epicsDir, "EPIC-*.md").Select(f => Path.GetFileName(f)!)
                : Array.Empty<string>(),
            StringComparer.Ordinal);

        Dictionary<string, string> knownUcs = CollectUseCases(root);
        var docsFiles = CollectDocsFiles(root);

        foreach ((string relPath, string[] lines) in docsFiles)
        {
            bool[] fences = FencedRanges(lines);
            bool isEpic = relPath.StartsWith("epics/EPIC-", StringComparison.Ordinal);

            if (isEpic)
            {
                CheckEpicUseCases(relPath, lines, fences, findings, ref checks);
                CheckEpicDecisions(relPath, lines, fences, findings, ref checks);
            }

            if (relPath.Equals("SPRINT.md", StringComparison.Ordinal))
            {
                CheckSprintTasks(relPath, lines, fences, knownUcs, findings, ref checks);
            }

            CheckEpicRefs(relPath, lines, fences, existingEpics, findings, ref checks);
            CheckLanguage(relPath, lines, fences, findings, ref checks, meta.EffectiveLang);
        }

        // waivers
        var waived = new List<Finding>();
        var kept = new List<Finding>();
        var waiverUsed = new bool[meta.Waivers.Count];
        foreach (Finding f in findings)
        {
            int wi = -1;
            for (int k = 0; k < meta.Waivers.Count; k++)
            {
                if (MatchWaiver(meta.Waivers[k], f))
                {
                    wi = k;
                    break;
                }
            }

            if (wi >= 0)
            {
                waived.Add(f);
                waiverUsed[wi] = true;
            }
            else
            {
                kept.Add(f);
            }
        }

        for (int k = 0; k < meta.Waivers.Count; k++)
        {
            if (!waiverUsed[k])
            {
                Waiver w = meta.Waivers[k];
                kept.Add(new Finding(Sev.Warning, "SDD-W001", "waiver inutilisé dans sdd.toml",
                    [$"sdd.toml:{w.Line} règle {w.Regle} ({w.Portee}) — ne correspond à aucun constat actif"]));
            }
        }

        int errors = kept.Count(f => f.Severity == Sev.Error);
        int warnings = kept.Count(f => f.Severity == Sev.Warning);

        if (json)
        {
            writer.WriteLine(WriteJson(w =>
            {
                w.WriteStartObject();
                w.WriteString("mode", "agile");
                w.WriteNumber("checks", checks);
                w.WriteNumber("errors", errors);
                w.WriteNumber("warnings", warnings);
                w.WriteNumber("waivers", waived.Count);
                w.WritePropertyName("findings");
                w.WriteStartArray();
                foreach (Finding f in kept)
                {
                    w.WriteStartObject();
                    w.WriteString("severity", f.Severity == Sev.Error ? "error" : "warning");
                    w.WriteString("rule", f.Rule);
                    w.WriteString("title", f.Title);
                    w.WritePropertyName("details");
                    w.WriteStartArray();
                    foreach (string d in f.Details) w.WriteStringValue(d);
                    w.WriteEndArray();
                    w.WriteEndObject();
                }

                w.WriteEndArray();
                w.WriteEndObject();
            }));
            return errors > 0 ? 1 : 0;
        }

        if (ci)
        {
            foreach (Finding f in kept)
            {
                string level = f.Severity == Sev.Error ? "error" : "warning";
                writer.WriteLine($"::{level} title={f.Rule} {f.Title}::{string.Join(" | ", f.Details)}");
            }

            writer.WriteLine($"sdd lint --ci (agile) : {checks} règles · {errors} erreurs · {warnings} warnings · {waived.Count} waivers");
            return errors > 0 ? 1 : 0;
        }

        if (kept.Count == 0)
        {
            writer.WriteLine($"✔ {checks} règles OK · 0 erreurs · {waived.Count} waivers");
            return 0;
        }

        foreach (Finding f in kept.Where(f => f.Severity == Sev.Error))
        {
            writer.WriteLine($"✖ {f.Rule}  {f.Title}");
            foreach (string d in f.Details)
            {
                writer.WriteLine($"  → {d}");
            }

            writer.WriteLine();
        }

        foreach (Finding f in kept.Where(f => f.Severity == Sev.Warning))
        {
            writer.WriteLine($"⚠ {f.Rule}  {f.Title}");
            foreach (string d in f.Details)
            {
                writer.WriteLine($"  → {d}");
            }

            writer.WriteLine();
        }

        writer.WriteLine($"— {errors} erreurs, {warnings} warnings ({checks} règles vérifiées, {waived.Count} waivers) —");
        return errors > 0 ? 1 : 0;
    }

    private static void CheckEpicUseCases(string rel, string[] lines, bool[] fences, List<Finding> findings, ref int checks)
    {
        for (int i = 0; i < lines.Length; i++)
        {
            if (fences[i])
            {
                continue;
            }

            Match m = UcHeaderRx.Match(lines[i]);
            if (!m.Success)
            {
                continue;
            }

            int end = i + 1;
            while (end < lines.Length && !lines[end].StartsWith("###", StringComparison.Ordinal)
                   && !lines[end].StartsWith("## ", StringComparison.Ordinal))
            {
                end++;
            }

            string block = string.Join('\n', lines[i..end]);
            checks++;
            var missing = new List<string>();
            if (!block.Contains("**Étant donné**", StringComparison.Ordinal)
                && !block.Contains("**Given**", StringComparison.Ordinal)
                && !block.Contains("**Dado**", StringComparison.Ordinal))
            {
                missing.Add("Étant donné/Given/Dado");
            }

            if (!block.Contains("**Quand**", StringComparison.Ordinal)
                && !block.Contains("**When**", StringComparison.Ordinal)
                && !block.Contains("**Cuando**", StringComparison.Ordinal))
            {
                missing.Add("Quand/When/Cuando");
            }

            if (!block.Contains("**Alors**", StringComparison.Ordinal)
                && !block.Contains("**Then**", StringComparison.Ordinal)
                && !block.Contains("**Entonces**", StringComparison.Ordinal))
            {
                missing.Add("Alors/Then/Entonces");
            }

            if (missing.Count > 0)
            {
                findings.Add(new Finding(Sev.Error, "SDD-A001", "cas d'usage sans Given/When/Then",
                    [$"{rel}:{i + 1} {m.Groups[1].Value} — manque « {string.Join(", ", missing)} »"]));
            }
        }
    }

    private static void CheckEpicDecisions(string rel, string[] lines, bool[] fences, List<Finding> findings, ref int checks)
    {
        string epicStatus = "";
        foreach (string line in lines)
        {
            if (line.StartsWith("**Statut**", StringComparison.Ordinal)
                || line.StartsWith("**Status**", StringComparison.Ordinal)
                || line.StartsWith("**Estado**", StringComparison.Ordinal))
            {
                int colon = line.IndexOf(':');
                if (colon >= 0)
                {
                    epicStatus = line[(colon + 1)..].Trim();
                }

                break;
            }
        }

        bool isClosed = epicStatus.Contains("close", StringComparison.OrdinalIgnoreCase)
            || epicStatus.Contains("ferm", StringComparison.OrdinalIgnoreCase)
            || epicStatus.Contains("cerrad", StringComparison.OrdinalIgnoreCase);

        int hdr = Md.FirstHeaderAny(lines, fences, "## Décisions", "## Decisions", "## Decisiones");
        if (hdr < 0)
        {
            return;
        }

        string epicName = Path.GetFileNameWithoutExtension(rel);
        string[] statusWords =
        {
            "ratifiée", "ratifiee", "différée", "différee", "ouverte", "à ratifier", "en attente", "approuvée",
            "ratified", "deferred", "opened", "open", "to ratify", "pending", "approved",
            "ratificada", "diferida", "pospuesta", "abierta", "por ratificar", "pendiente", "aprobada",
        };

        for (int i = hdr + 1; i < lines.Length && !lines[i].StartsWith("## ", StringComparison.Ordinal); i++)
        {
            if (fences[i] || !Regex.IsMatch(lines[i], @"^-\s+\*\*D\d+\*\*"))
            {
                continue;
            }

            checks++;
            string d = Regex.Match(lines[i], @"\*\*(D\d+)\*\*").Groups[1].Value;
            bool hasStatus = statusWords.Any(w => lines[i].Contains(w, StringComparison.OrdinalIgnoreCase));
            if (!hasStatus)
            {
                findings.Add(new Finding(Sev.Error, "SDD-A003", "décision d'épique sans statut",
                    [$"{rel}:{i + 1} {d} ({epicName})"]));
                continue;
            }

            bool isOpen = lines[i].Contains("à ratifier", StringComparison.OrdinalIgnoreCase)
                || lines[i].Contains("to ratify", StringComparison.OrdinalIgnoreCase)
                || lines[i].Contains("por ratificar", StringComparison.OrdinalIgnoreCase)
                || lines[i].Contains("ouverte", StringComparison.OrdinalIgnoreCase)
                || lines[i].Contains("open", StringComparison.OrdinalIgnoreCase)
                || lines[i].Contains("abierta", StringComparison.OrdinalIgnoreCase);
            if (isClosed && isOpen)
            {
                findings.Add(new Finding(Sev.Error, "SDD-A003", "épique close avec décision non ratifiée",
                    [$"{rel}:{i + 1} {d} ({epicName}) — ratifier ou rouvrir l'épique"]));
            }
        }
    }

    private static void CheckSprintTasks(string rel, string[] lines, bool[] fences,
        Dictionary<string, string> knownUcs, List<Finding> findings, ref int checks)
    {
        int hdr = Md.FirstHeaderAny(lines, fences, "## Tâches", "## Tasks", "## Tareas");
        if (hdr < 0)
        {
            return;
        }

        for (int i = hdr + 1; i < lines.Length && !lines[i].StartsWith("## ", StringComparison.Ordinal); i++)
        {
            if (fences[i] || !(lines[i].StartsWith("- [ ]", StringComparison.Ordinal) || lines[i].StartsWith("- [x]", StringComparison.Ordinal)))
            {
                continue;
            }

            checks++;
            Match m = TaskLineRx.Match(lines[i]);
            if (!m.Success)
            {
                findings.Add(new Finding(Sev.Error, "SDD-A002", "tâche sprint mal formée",
                    [$"{rel}:{i + 1} format attendu : - [ ] **T-01** [UC-ID|bug|chore] titre | verify: <cmd>"]));
                continue;
            }

            string taskId = m.Groups["id"].Value;
            string refTag = m.Groups["ref"].Value.Trim();
            string verify = m.Groups["verify"].Value.Trim();

            if (verify.Length == 0)
            {
                findings.Add(new Finding(Sev.Error, "SDD-A002", "tâche sprint sans critère verify",
                    [$"{rel}:{i + 1} {taskId} — ajouter « | verify: <commande/test> »"]));
            }

            if (refTag.StartsWith("UC-", StringComparison.OrdinalIgnoreCase))
            {
                if (!knownUcs.ContainsKey(refTag))
                {
                    findings.Add(new Finding(Sev.Error, "SDD-A002", "tâche liée à un cas d'usage introuvable",
                        [$"{rel}:{i + 1} {taskId} cite {refTag} — absent de docs/epics/"]));
                }
            }
            else if (!AllowedNonUcTags.Contains(refTag, StringComparer.OrdinalIgnoreCase))
            {
                findings.Add(new Finding(Sev.Error, "SDD-A002", "étiquette de tâche invalide",
                    [$"{rel}:{i + 1} {taskId} [{refTag}] — attendu : UC-..., bug, chore ou tech"]));
            }
        }
    }

    private static void CheckEpicRefs(string rel, string[] lines, bool[] fences, HashSet<string> existingEpics,
        List<Finding> findings, ref int checks)
    {
        string selfName = Path.GetFileNameWithoutExtension(rel) + ".md";
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < lines.Length; i++)
        {
            if (fences[i])
            {
                continue;
            }

            foreach (Match m in EpicToken.Matches(lines[i]))
            {
                string fileName = m.Value + ".md";
                if (fileName == selfName || !seen.Add($"{i}:{fileName}"))
                {
                    continue;
                }

                checks++;
                if (!existingEpics.Contains(fileName))
                {
                    findings.Add(new Finding(Sev.Error, "SDD-A004", "référence d'épique fantôme",
                        [$"{rel}:{i + 1} cite {fileName} — absente de docs/epics/"]));
                }
            }
        }
    }

    private static void CheckLanguage(string rel, string[] lines, bool[] fences,
        List<Finding> findings, ref int checks, string lang)
    {
        checks++;
        string label = Locale.Normalize(lang);
        foreach (string term in Lint.BlacklistFor(label))
        {
            var rx = new Regex($@"\b{Regex.Escape(term)}\b", RegexOptions.IgnoreCase);
            for (int i = 0; i < lines.Length; i++)
            {
                if (!fences[i] && rx.IsMatch(lines[i]))
                {
                    findings.Add(new Finding(Sev.Warning, "SDD-L008", "langue non conforme à la locale du projet",
                        [$"{rel}:{i + 1} terme « {term} » — projet « {label} » : écrire dans la langue déclarée"]));
                    break;
                }
            }
        }
    }

    // ---------- sdd status (mode agile) ----------

    public static int StatusRun(string root, TomlLite.ProjectMeta meta, TextWriter writer, bool json = false)
    {
        string project = meta.Nom.Length > 0 ? meta.Nom : "(sans sdd.toml)";
        string doctrine = meta.Doctrine.Length > 0 ? meta.Doctrine : "?";

        int epicsTotal = 0, epicsActive = 0, epicsIdea = 0, epicsClosed = 0;
        int ucTotal = 0;
        string epicsDir = Path.Combine(root, "docs", "epics");
        if (Directory.Exists(epicsDir))
        {
            foreach (string f in Directory.GetFiles(epicsDir, "EPIC-*.md").OrderBy(x => x, StringComparer.Ordinal))
            {
                epicsTotal++;
                string[] lines = File.ReadAllLines(f);
                bool[] fences = FencedRanges(lines);
                string status = "";
                for (int i = 0; i < lines.Length; i++)
                {
                    if (fences[i]) continue;
                    if (lines[i].StartsWith("**Statut**", StringComparison.Ordinal)
                        || lines[i].StartsWith("**Status**", StringComparison.Ordinal)
                        || lines[i].StartsWith("**Estado**", StringComparison.Ordinal))
                    {
                        int colon = lines[i].IndexOf(':');
                        if (colon >= 0) status = lines[i][(colon + 1)..].Trim();
                    }

                    if (UcHeaderRx.IsMatch(lines[i]))
                    {
                        ucTotal++;
                    }
                }

                if (status.Contains("close", StringComparison.OrdinalIgnoreCase)
                    || status.Contains("ferm", StringComparison.OrdinalIgnoreCase)
                    || status.Contains("cerrad", StringComparison.OrdinalIgnoreCase))
                {
                    epicsClosed++;
                }
                else if (status.Contains("id", StringComparison.OrdinalIgnoreCase)
                         || status.Contains("brouillon", StringComparison.OrdinalIgnoreCase)
                         || status.Contains("draft", StringComparison.OrdinalIgnoreCase)
                         || status.Contains("borrador", StringComparison.OrdinalIgnoreCase))
                {
                    epicsIdea++;
                }
                else
                {
                    epicsActive++;
                }
            }
        }

        int backTotal = 0, backOpen = 0, backClosed = 0;
        string backlogPath = Path.Combine(root, "docs", "BACKLOG.md");
        if (File.Exists(backlogPath))
        {
            foreach (string line in File.ReadAllLines(backlogPath))
            {
                if (line.StartsWith("- [ ]", StringComparison.Ordinal)) { backTotal++; backOpen++; }
                else if (line.StartsWith("- [x]", StringComparison.Ordinal)) { backTotal++; backClosed++; }
            }
        }

        SprintState sprint = LoadSprint(Path.Combine(root, "docs", "SPRINT.md"));
        int taskTotal = sprint.Tasks.Count;
        int taskDone = sprint.Tasks.Count(t => t.Done);
        int taskOpen = taskTotal - taskDone;
        // Règle #9 (honnêteté) : 0 tâches = 0 %, jamais 100 %
        int pct = taskTotal == 0 ? 0 : (int)Math.Round(100.0 * taskDone / taskTotal);

        string ui = Locale.DisplayLang(meta.Lang);
        var alerts = new List<string>();
        int lintErrors = 0;
        var lintBuf = new StringWriter();
        int lintExit = LintRun(root, meta, lintBuf, ci: false);
        if (lintExit != 0)
        {
            lintErrors = lintBuf.ToString().Split('\n').Count(l => l.StartsWith("✖", StringComparison.Ordinal));
            alerts.Add(ui switch
            {
                "en" => $"lint: {lintErrors} error(s) — run `sdd lint`",
                "es" => $"lint: {lintErrors} error(es) — ver `sdd lint`",
                _ => $"lint : {lintErrors} erreur(s) — voir `sdd lint`",
            });
        }

        if (json)
        {
            writer.WriteLine(WriteJson(w =>
            {
                w.WriteStartObject();
                w.WriteString("project", project);
                w.WriteString("mode", "agile");
                w.WriteString("lang", meta.EffectiveLang);
                w.WriteString("doctrine", doctrine);
                w.WritePropertyName("epics");
                w.WriteStartObject();
                w.WriteNumber("total", epicsTotal);
                w.WriteNumber("active", epicsActive);
                w.WriteNumber("ideas", epicsIdea);
                w.WriteNumber("closed", epicsClosed);
                w.WriteEndObject();
                w.WriteNumber("useCases", ucTotal);
                w.WritePropertyName("backlog");
                w.WriteStartObject();
                w.WriteNumber("total", backTotal);
                w.WriteNumber("open", backOpen);
                w.WriteNumber("closed", backClosed);
                w.WriteEndObject();
                w.WritePropertyName("sprint");
                w.WriteStartObject();
                w.WriteBoolean("active", sprint.IsActive);
                w.WriteString("id", sprint.Id);
                w.WriteString("goal", sprint.Goal);
                w.WriteNumber("tasksTotal", taskTotal);
                w.WriteNumber("tasksDone", taskDone);
                w.WriteNumber("tasksOpen", taskOpen);
                w.WriteNumber("progressPct", sprint.IsActive ? pct : 0);
                w.WriteEndObject();
                w.WriteNumber("lintErrors", lintErrors);
                w.WriteEndObject();
            }));
            return 0;
        }

        writer.WriteLine('┌' + new string('─', Inner) + '┐');
        writer.WriteLine(Row(HeaderRow(project, doctrine)));
        writer.WriteLine('├' + new string('─', Inner) + '┤');
        if (ui == "en")
        {
            writer.WriteLine(Row(CountRow("EPICS", epicsTotal, $"Active {epicsActive} · Ideas {epicsIdea} · Closed {epicsClosed}")));
            writer.WriteLine(Row(CountRow("USE CASES", ucTotal, $"across {epicsTotal} epic(s)")));
            writer.WriteLine(Row(CountRow("BACKLOG", backTotal, $"open {backOpen} · closed {backClosed}")));
            writer.WriteLine(Row(CountRow("SPRINT TASKS", taskTotal, $"done {taskDone} · open {taskOpen}")));
        }
        else if (ui == "es")
        {
            writer.WriteLine(Row(CountRow("ÉPICAS", epicsTotal, $"Activas {epicsActive} · Ideas {epicsIdea} · Cerradas {epicsClosed}")));
            writer.WriteLine(Row(CountRow("CASOS DE USO", ucTotal, $"en {epicsTotal} épica(s)")));
            writer.WriteLine(Row(CountRow("BACKLOG", backTotal, $"abierto {backOpen} · cerrado {backClosed}")));
            writer.WriteLine(Row(CountRow("TAREAS SPRINT", taskTotal, $"hechas {taskDone} · abiertas {taskOpen}")));
        }
        else
        {
            writer.WriteLine(Row(CountRow("ÉPIQUES", epicsTotal, $"Actives {epicsActive} · Idées {epicsIdea} · Closes {epicsClosed}")));
            writer.WriteLine(Row(CountRow("CAS D'USAGE", ucTotal, $"répartis sur {epicsTotal} épique(s)")));
            writer.WriteLine(Row(CountRow("BACKLOG", backTotal, $"ouvert {backOpen} · clos {backClosed}")));
            writer.WriteLine(Row(CountRow("TÂCHES SPRINT", taskTotal, $"faites {taskDone} · ouvertes {taskOpen}")));
        }

        writer.WriteLine('├' + new string('─', Inner) + '┤');
        string sprintLabel = sprint.IsActive ? $"{sprint.Id} · {sprint.Goal}" : "—";
        writer.WriteLine(Row(SprintRow(sprintLabel, sprint.IsActive ? pct : -1)));
        if (alerts.Count > 0)
        {
            string alertLbl = ui switch { "en" => "ALERTS", "es" => "ALERTAS", _ => "ALERTES" };
            writer.WriteLine('├' + new string('─', Inner) + '┤');
            foreach (string a in alerts)
            {
                writer.WriteLine(Row(LabelRow(alertLbl, a)));
            }
        }

        writer.WriteLine('└' + new string('─', Inner) + '┘');
        return 0;
    }

    // ---------- sdd agent-brief (mode agile) ----------

    public static int BriefRun(string root, TomlLite.ProjectMeta meta, string[] args, TextWriter writer)
    {
        if (args.Length < 2)
        {
            return UsageErr("usage : sdd agent-brief <EPIC> <T-ID|UC-ID> --pour <agent>");
        }

        string epicArg = args[0];
        string targetId = args[1].Trim().ToUpperInvariant();
        string? agent = null;
        for (int i = 2; i < args.Length; i++)
        {
            if ((args[i] == "--pour" || args[i] == "--for" || args[i] == "--para") && i + 1 < args.Length)
            {
                agent = args[++i];
            }
        }

        if (string.IsNullOrWhiteSpace(agent))
        {
            return UsageErr("agent manquant : préciser `--pour <nom-agent>`");
        }

        string? epicPath = ResolveEpicPath(root, epicArg);
        if (epicPath is null)
        {
            return UsageErr($"épique introuvable : « {epicArg} » (cherché dans docs/epics/)");
        }

        string[] lines = File.ReadAllLines(epicPath);
        bool[] fences = FencedRanges(lines);
        string epicName = Path.GetFileNameWithoutExtension(epicPath);

        SprintState sprint = LoadSprint(Path.Combine(root, "docs", "SPRINT.md"));
        SprintTask? task = sprint.Tasks.FirstOrDefault(t => t.Id.Equals(targetId, StringComparison.OrdinalIgnoreCase));
        string ucId = task is not null && task.Ref.StartsWith("UC-", StringComparison.OrdinalIgnoreCase)
            ? task.Ref.ToUpperInvariant()
            : targetId;

        string goalBlock = ExtractSection(lines, fences, "## Objectif", "## Goal", "## Objetivo");
        string outOfScope = ExtractSection(lines, fences, "## Hors périmètre", "## Out of scope", "## Fuera de alcance");
        string ucBlock = ExtractUseCase(lines, fences, ucId);

        if (task is null && ucBlock.Length == 0)
        {
            return UsageErr($"tâche ou cas d'usage introuvable : « {targetId} » dans {epicName} / docs/SPRINT.md");
        }

        string ui = Locale.DisplayLang(meta.Lang);
        var o = new StringBuilder();
        string date = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (ui == "en")
        {
            o.AppendLine($"# Agile agent brief — {epicName} · {targetId}");
            o.AppendLine($"**Agent**: {agent} · **Mode**: agile · **Generated**: {date}");
            o.AppendLine();
            if (task is not null)
            {
                o.AppendLine("## Assigned task");
                o.AppendLine($"- **{task.Id}** [{task.Ref}] {task.Title}");
                o.AppendLine($"- **Mandatory verification**: `{task.Verify}`");
                o.AppendLine();
            }

            if (goalBlock.Length > 0) { o.AppendLine("## Epic goal"); o.AppendLine(goalBlock); o.AppendLine(); }
            if (outOfScope.Length > 0) { o.AppendLine("## Out of scope (do not touch)"); o.AppendLine(outOfScope); o.AppendLine(); }
            if (ucBlock.Length > 0) { o.AppendLine("## Target use case"); o.AppendLine(ucBlock); o.AppendLine(); }
            o.AppendLine("## Delivery contract");
            o.AppendLine("- Run the `verify` command and report real output (rule #12).");
            o.AppendLine("- One atomic commit, clean tree; record any deferred idea in `docs/BACKLOG.md` (rule #6).");
        }
        else if (ui == "es")
        {
            o.AppendLine($"# Brief de agente ágil — {epicName} · {targetId}");
            o.AppendLine($"**Agente**: {agent} · **Modo**: agile · **Generado**: {date}");
            o.AppendLine();
            if (task is not null)
            {
                o.AppendLine("## Tarea asignada");
                o.AppendLine($"- **{task.Id}** [{task.Ref}] {task.Title}");
                o.AppendLine($"- **Verificación obligatoria**: `{task.Verify}`");
                o.AppendLine();
            }

            if (goalBlock.Length > 0) { o.AppendLine("## Objetivo de la épica"); o.AppendLine(goalBlock); o.AppendLine(); }
            if (outOfScope.Length > 0) { o.AppendLine("## Fuera de alcance (no tocar)"); o.AppendLine(outOfScope); o.AppendLine(); }
            if (ucBlock.Length > 0) { o.AppendLine("## Caso de uso objetivo"); o.AppendLine(ucBlock); o.AppendLine(); }
            o.AppendLine("## Contrato de entrega");
            o.AppendLine("- Ejecutar el comando `verify` y reportar la salida real (regla #12).");
            o.AppendLine("- Un commit atómico, árbol limpio; registrar toda idea diferida en `docs/BACKLOG.md` (regla #6).");
        }
        else
        {
            o.AppendLine($"# Brief agent agile — {epicName} · {targetId}");
            o.AppendLine($"**Agent** : {agent} · **Mode** : agile · **Généré le** : {date}");
            o.AppendLine();
            if (task is not null)
            {
                o.AppendLine("## Tâche assignée");
                o.AppendLine($"- **{task.Id}** [{task.Ref}] {task.Title}");
                o.AppendLine($"- **Vérification obligatoire** : `{task.Verify}`");
                o.AppendLine();
            }

            if (goalBlock.Length > 0) { o.AppendLine("## Objectif de l'épique"); o.AppendLine(goalBlock); o.AppendLine(); }
            if (outOfScope.Length > 0) { o.AppendLine("## Hors périmètre (ne pas toucher)"); o.AppendLine(outOfScope); o.AppendLine(); }
            if (ucBlock.Length > 0) { o.AppendLine("## Cas d'usage cible"); o.AppendLine(ucBlock); o.AppendLine(); }
            o.AppendLine("## Contrat de livraison");
            o.AppendLine("- Exécuter la commande `verify` et rapporter la sortie réelle (règle #12).");
            o.AppendLine("- Un seul commit atomique, arbre propre ; enregistrer toute idée différée dans `docs/BACKLOG.md` (règle #6).");
        }

        writer.Write(o.ToString());
        return 0;
    }

    // ---------- helpers internes ----------

    internal sealed record SprintTask(string Id, string Ref, string Title, string Verify, bool Done);

    internal sealed class SprintState
    {
        public bool IsActive { get; init; }
        public string Id { get; init; } = "";
        public string Goal { get; init; } = "";
        public List<SprintTask> Tasks { get; } = new();
    }

    internal static SprintState LoadSprint(string path)
    {
        if (!File.Exists(path))
        {
            return new SprintState();
        }

        string[] lines = File.ReadAllLines(path);
        string id = "", goal = "", status = "";
        var tasks = new List<SprintTask>();
        foreach (string line in lines)
        {
            if (line.StartsWith("- **ID**", StringComparison.Ordinal))
            {
                id = ValueAfterColon(line);
            }
            else if (line.StartsWith("- **Objectif**", StringComparison.Ordinal)
                     || line.StartsWith("- **Goal**", StringComparison.Ordinal)
                     || line.StartsWith("- **Objetivo**", StringComparison.Ordinal))
            {
                goal = ValueAfterColon(line);
            }
            else if (line.StartsWith("- **Statut**", StringComparison.Ordinal)
                     || line.StartsWith("- **Status**", StringComparison.Ordinal)
                     || line.StartsWith("- **Estado**", StringComparison.Ordinal))
            {
                status = ValueAfterColon(line);
            }
            else
            {
                Match m = TaskLineRx.Match(line);
                if (m.Success)
                {
                    tasks.Add(new SprintTask(
                        m.Groups["id"].Value,
                        m.Groups["ref"].Value.Trim(),
                        m.Groups["title"].Value.Trim(),
                        m.Groups["verify"].Value.Trim(),
                        m.Groups["done"].Value == "x"));
                }
            }
        }

        bool active = id.StartsWith("S-", StringComparison.Ordinal)
            && (status.Equals("Actif", StringComparison.OrdinalIgnoreCase)
                || status.Equals("Active", StringComparison.OrdinalIgnoreCase)
                || status.Equals("Activo", StringComparison.OrdinalIgnoreCase));

        var state = new SprintState { IsActive = active, Id = id, Goal = goal };
        state.Tasks.AddRange(tasks);
        return state;
    }

    private static bool IsValidTaskRef(string root, string refTag, out string? error)
    {
        if (AllowedNonUcTags.Contains(refTag, StringComparer.OrdinalIgnoreCase))
        {
            error = null;
            return true;
        }

        if (!refTag.StartsWith("UC-", StringComparison.OrdinalIgnoreCase))
        {
            error = $"référence invalide : « {refTag} » (attendu : un identifiant UC-... existant, ou bug/chore/tech)";
            return false;
        }

        Dictionary<string, string> ucs = CollectUseCases(root);
        if (!ucs.ContainsKey(refTag))
        {
            error = $"cas d'usage introuvable : « {refTag} » (vérifiez docs/epics/EPIC-*.md)";
            return false;
        }

        error = null;
        return true;
    }

    internal static Dictionary<string, string> CollectUseCases(string root)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string epicsDir = Path.Combine(root, "docs", "epics");
        if (!Directory.Exists(epicsDir))
        {
            return map;
        }

        foreach (string f in Directory.GetFiles(epicsDir, "EPIC-*.md").OrderBy(x => x, StringComparer.Ordinal))
        {
            string epicName = Path.GetFileNameWithoutExtension(f);
            string[] lines = File.ReadAllLines(f);
            bool[] fences = FencedRanges(lines);
            for (int i = 0; i < lines.Length; i++)
            {
                if (fences[i]) continue;
                Match m = UcHeaderRx.Match(lines[i]);
                if (m.Success)
                {
                    map[m.Groups[1].Value] = epicName;
                }
            }
        }

        return map;
    }

    private static string? ResolveEpicPath(string root, string arg)
    {
        string name = arg.EndsWith(".md", StringComparison.Ordinal) ? arg : arg + ".md";
        if (!name.StartsWith("EPIC-", StringComparison.OrdinalIgnoreCase))
        {
            name = "EPIC-" + arg;
            if (!name.EndsWith(".md", StringComparison.Ordinal)) name += ".md";
        }

        string epicsDir = Path.GetFullPath(Path.Combine(root, "docs", "epics"));
        string candidate = Path.GetFullPath(Path.Combine(epicsDir, name));
        if (!candidate.StartsWith(epicsDir + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            return null;
        }

        return File.Exists(candidate) ? candidate : null;
    }

    private static string ExtractSection(string[] lines, bool[] fences, params string[] headers)
    {
        int hdr = Md.FirstHeaderAny(lines, fences, headers);
        if (hdr < 0) return "";
        var sb = new StringBuilder();
        for (int i = hdr + 1; i < lines.Length && !lines[i].StartsWith("## ", StringComparison.Ordinal); i++)
        {
            sb.AppendLine(lines[i]);
        }

        return sb.ToString().Trim();
    }

    private static string ExtractUseCase(string[] lines, bool[] fences, string ucId)
    {
        for (int i = 0; i < lines.Length; i++)
        {
            if (fences[i]) continue;
            Match m = UcHeaderRx.Match(lines[i]);
            if (m.Success && m.Groups[1].Value.Equals(ucId, StringComparison.OrdinalIgnoreCase))
            {
                var sb = new StringBuilder();
                sb.AppendLine(lines[i]);
                for (int j = i + 1; j < lines.Length && !lines[j].StartsWith("###", StringComparison.Ordinal)
                                   && !lines[j].StartsWith("## ", StringComparison.Ordinal); j++)
                {
                    sb.AppendLine(lines[j]);
                }

                return sb.ToString().Trim();
            }
        }

        return "";
    }

    private static List<(string Rel, string[] Lines)> CollectDocsFiles(string root)
    {
        var result = new List<(string, string[])>();
        string docsDir = Path.Combine(root, "docs");
        if (!Directory.Exists(docsDir))
        {
            return result;
        }

        foreach (string f in Directory.GetFiles(docsDir, "*.md", SearchOption.AllDirectories)
                     .OrderBy(x => x, StringComparer.Ordinal))
        {
            string rel = Path.GetRelativePath(docsDir, f).Replace('\\', '/');
            if (rel.Equals("DOCTRINE.md", StringComparison.Ordinal)
                || rel.Equals("SPRINTS-ARCHIVE.md", StringComparison.Ordinal)
                || rel.StartsWith("MANUAL", StringComparison.Ordinal))
            {
                continue;
            }

            result.Add((rel, File.ReadAllLines(f)));
        }

        return result;
    }

    private static bool[] FencedRanges(string[] lines)
    {
        var inside = new bool[lines.Length];
        bool open = false;
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                inside[i] = true;
                open = !open;
                continue;
            }

            inside[i] = open;
        }

        return inside;
    }

    private static bool MatchWaiver(Waiver w, Finding f)
    {
        if (!string.Equals(w.Regle, f.Rule, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(w.Portee) || w.Portee == "*")
        {
            return true;
        }

        return f.Details.Any(d => d.Contains(w.Portee, StringComparison.OrdinalIgnoreCase));
    }

    private static int NextNumber(string text, string pattern)
    {
        int max = 0;
        foreach (Match m in Regex.Matches(text, pattern))
        {
            if (int.TryParse(m.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n > max)
            {
                max = n;
            }
        }

        return max + 1;
    }

    private static string ValueAfterColon(string line)
    {
        int colon = line.IndexOf(':');
        return colon >= 0 ? line[(colon + 1)..].Trim() : "";
    }

    private static int UsageErr(string msg)
    {
        Console.Error.WriteLine($"✖ {msg}");
        return 1;
    }

    private static (int ExitCode, string Output) RunShell(string workDir, string command)
    {
        bool isWin = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
        var psi = new ProcessStartInfo(isWin ? "cmd.exe" : "/bin/sh")
        {
            WorkingDirectory = workDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add(isWin ? "/c" : "-c");
        psi.ArgumentList.Add(command);

        using var proc = Process.Start(psi)!;
        Task<string> errTask = proc.StandardError.ReadToEndAsync();
        string stdout = proc.StandardOutput.ReadToEnd();
        string stderr = errTask.GetAwaiter().GetResult();
        proc.WaitForExit();
        string combined = string.IsNullOrEmpty(stderr) ? stdout : (string.IsNullOrEmpty(stdout) ? stderr : stdout + "\n" + stderr);
        return (proc.ExitCode, combined.Replace("\r\n", "\n"));
    }

    private static void EmitTail(TextWriter writer, string output)
    {
        string[] lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        foreach (string line in lines.TakeLast(8))
        {
            writer.WriteLine($"    | {line}");
        }
    }

    internal static string WriteJson(Action<Utf8JsonWriter> write)
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            write(w);
        }

        return Encoding.UTF8.GetString(ms.ToArray());
    }

    // ---------- mise en forme ASCII (largeur 62 identique au mode classic) ----------

    private static string Row(string inner) =>
        '│' + (inner.Length > Inner ? inner[..Inner] : inner.PadRight(Inner)) + '│';

    private static string HeaderRow(string project, string doctrine)
    {
        string left = $"  SDD-Kit · {project}";
        string right = $"agile · v{doctrine}";
        int pad = Math.Max(1, ModeCol - left.Length);
        return left + new string(' ', pad) + right;
    }

    private static string CountRow(string label, int count, string detail)
    {
        string num = count.ToString(CultureInfo.InvariantCulture).PadLeft(3);
        string left = $"  {label.PadRight(15)}{num}";
        return $"{left}   {detail}";
    }

    private static string LabelRow(string label, string value)
    {
        string prefix = $"  {label.PadRight(9)}";
        int maxVal = Inner - prefix.Length - 1;
        string v = value.Length > maxVal ? value[..(maxVal - 1)].TrimEnd() + "…" : value;
        return prefix + v;
    }

    private static string SprintRow(string text, int pct)
    {
        string prefix = "  SPRINT   ";
        if (pct < 0)
        {
            return prefix + text;
        }

        string sym = pct >= 100 ? "●" : pct == 0 ? "○" : "◐";
        string prog = $"{sym} {pct,3} %";
        int progStart = ProgEndCol - prog.Length;
        int maxText = progStart - prefix.Length - 1;
        string t = text.Length > maxText ? text[..(maxText - 1)].TrimEnd() + "…" : text;
        int gap = Math.Max(1, progStart - prefix.Length - t.Length);
        return prefix + t + new string(' ', gap) + prog;
    }
}
