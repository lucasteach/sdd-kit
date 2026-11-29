using System.Text;
using System.Text.RegularExpressions;

namespace Sdd.Tests;

/// <summary>
/// Runner d'assertions intégré — zéro dépendance NuGet (voir report P1).
/// Exécute la CLI in-process dans des répertoires temporaires isolés.
/// Code de sortie : 0 = tout vert, 1 = au moins une assertion en échec.
/// </summary>
public static class Tests
{
    private static int _checks;
    private static int _failures;

    public static int Main()
    {
        string startup = Directory.GetCurrentDirectory();
        string sandbox = Path.Combine(Path.GetTempPath(), $"sdd-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(sandbox);

        try
        {
            Test_Init_Cree_Tous_Les_Artefacts(sandbox);
            Test_Init_Necrase_Pas(sandbox);
            Test_New_Sans_Init_Echoue(sandbox);
            Test_New_Cree_Spec_Complete(sandbox);
            Test_New_Necrase_Pas_Et_Idempotence_AgentState(sandbox);
            Test_Args_Invalides(sandbox);
            Test_L001_ReqSansGwt(sandbox);
            Test_L002_DecisionSansStatut(sandbox);
            Test_L003_RefFantasma_Et_Waiver(sandbox);
            Test_L004_BacklogSansOrigine(sandbox);
            Test_L005_PhaseSansJalon(sandbox);
            Test_L006_MagicNumbers(sandbox);
            Test_L007_SansHistorique(sandbox);
            Test_Lint_Propre_Exit0(sandbox);
            Test_Status_ByteIdentique_AnnexeA(sandbox);
            Test_Dogfood_SddKit(startup, sandbox);
            Test_Decide(sandbox);
            Test_Trace(sandbox);
            Test_AgentBrief(sandbox);
            Test_AgentBrief_Dogfood_P3(startup);
            Test_Adopt_Brownfield(sandbox);
            Test_Adopt_DejaInitialise(sandbox);
            Test_Lint_CI(sandbox);
            Test_Usage_Honnete();
            Test_Version();
            Test_Adopt_Vide(sandbox);
            Test_I18n_Garde(sandbox);
            Test_Decide_Idempotence(sandbox);
            Test_Adopt_BacklogPreexistant(sandbox);
            Test_Workflow_Installable(startup);
            Test_Decide_SpecIncomplete(sandbox);
            Test_Status_SansSpecEnVol(sandbox);
            Test_Status_PhaseInconnue(sandbox);
            Test_L003_DocsAnidados(sandbox);
            Test_WaiverInutilise(sandbox);
            Test_Workflow_AvecTests();
            Test_Args_Validees(sandbox);
            Test_TomlMultiLigne(sandbox);
            Test_PhaseMentions_Partage(sandbox);
            Test_Exemple_HelloSdd(startup);
            Test_Locale_Fr(sandbox);
            Test_Locale_En(sandbox);
            Test_Lint_Bilingue(sandbox);
            Test_Lang_Args(sandbox);
            Test_Lint_Regressions(sandbox);
            Test_Adopt_Regressions(sandbox);
            Test_Decide_HistoriqueMultiligne(sandbox);
            Test_Locale_Es(sandbox);
            Test_Agile_Init_And_Epic(sandbox);
            Test_Agile_Backlog_Sprint_Tasks(sandbox);
            Test_Agile_Lint_Status_Brief(sandbox);
            Test_Dashboard_Trilingue(sandbox);
            Test_Task_ExecutableVerify(sandbox);
            Test_Next_BacklogFlow_Json(sandbox);
            Test_Harness_And_Ergonomics(sandbox);
            Test_Mcp_Server_JsonRpc(sandbox);
        }
        finally
        {
            try { Directory.Delete(sandbox, recursive: true); } catch { /* temporaire, non critique */ }
        }

        Console.WriteLine();
        Console.WriteLine($"— {_checks - _failures}/{_checks} assertions OK, {_failures} en échec —");
        return _failures == 0 ? 0 : 1;
    }

    // ---------- helpers ----------

    private static void Check(bool condition, string name)
    {
        _checks++;
        if (condition)
        {
            Console.WriteLine($"  ✔ {name}");
        }
        else
        {
            _failures++;
            Console.WriteLine($"  ✖ {name}");
        }
    }

    private static (int exit, string stdout) RunCli(string workDir, params string[] args)
    {
        string previous = Directory.GetCurrentDirectory();
        TextWriter originalOut = Console.Out;
        TextWriter originalErr = Console.Error;
        var outBuf = new StringWriter();
        Console.SetOut(outBuf);
        Console.SetError(outBuf);
        try
        {
            Directory.SetCurrentDirectory(workDir);
            int code = Program.Main(args);
            return (code, outBuf.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalErr);
            Directory.SetCurrentDirectory(previous);
        }
    }

    private static string FreshProject(string sandbox, string label)
    {
        string dir = Path.Combine(sandbox, label);
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static string Read(string path) => File.ReadAllText(path).Replace("\r\n", "\n");

    /// <summary>
    /// Copie récursive du repo source vers dest, en excluant le dossier .git
    /// (rendu du repo committé, sans les artefacts locaux gitignorés).
    /// </summary>
    private static void CopyRepoExcludingGit(string source, string dest)
    {
        Directory.CreateDirectory(dest);
        foreach (string entry in Directory.GetFileSystemEntries(source))
        {
            string name = Path.GetFileName(entry);
            if (name == ".git")
            {
                continue;
            }
            string target = Path.Combine(dest, name);
            if (Directory.Exists(entry))
            {
                CopyRepoExcludingGit(entry, target);
            }
            else
            {
                File.Copy(entry, target, overwrite: true);
            }
        }
    }

    // ---------- tests ----------

    private static void Test_Init_Cree_Tous_Les_Artefacts(string sandbox)
    {
        Console.WriteLine("T1 — sdd init : arborescence + contenus");
        string dir = FreshProject(sandbox, "init-ok");
        var (exit, _) = RunCli(dir, "init", "--projet", "portail-citoyen");
        Check(exit == 0, "exit 0");
        Check(File.Exists(Path.Combine(dir, "docs", "DOCTRINE.md")), "docs/DOCTRINE.md");
        Check(File.Exists(Path.Combine(dir, "docs", "AGENT_STATE.md")), "docs/AGENT_STATE.md");
        Check(File.Exists(Path.Combine(dir, "docs", "BACKLOG.md")), "docs/BACKLOG.md");
        Check(Directory.Exists(Path.Combine(dir, "docs", "specs")), "docs/specs/ (vide)");
        Check(Directory.GetFiles(Path.Combine(dir, "docs", "specs")).Length == 0, "docs/specs/ ne contient aucun fichier");
        Check(File.Exists(Path.Combine(dir, ".github", "workflows", "sdd-lint.yml")), ".github/workflows/sdd-lint.yml");
        Check(File.Exists(Path.Combine(dir, "sdd.toml")), "sdd.toml");

        string doctrine = Read(Path.Combine(dir, "docs", "DOCTRINE.md"));
        Check(doctrine.StartsWith("# SDD-Kit Doctrine v1.1\n", StringComparison.Ordinal), "DOCTRINE verbatim : en-tête v1.1 (défaut EN)");
        Check(doctrine.Contains("9. **Honesty layer**", StringComparison.Ordinal)
              && doctrine.Contains("10. **Tooling boundary**", StringComparison.Ordinal), "DOCTRINE verbatim : règles 9 et 10 présentes");
        Check(doctrine.Contains("11. **Namespace separation**", StringComparison.Ordinal)
              && doctrine.Contains("14. **Volatile memory**", StringComparison.Ordinal), "DOCTRINE v1.1 : règles #11–#14 présentes (EN)");

        string backlog = Read(Path.Combine(dir, "docs", "BACKLOG.md"));
        Check(backlog.Contains("Every deferred idea is recorded here in the commit that defers it.", StringComparison.Ordinal),
              "BACKLOG : règle anti-oubli littérale (EN)");

        string state = Read(Path.Combine(dir, "docs", "AGENT_STATE.md"));
        Check(state.Contains("Read docs/AGENT_STATE.md and continue", StringComparison.Ordinal), "AGENT_STATE : règle de reprise (EN)");
        Check(state.Contains("## Specifications in flight", StringComparison.Ordinal), "AGENT_STATE : section en vol (EN)");

        string toml = Read(Path.Combine(dir, "sdd.toml"));
        Check(toml.Contains("nom = \"portail-citoyen\"", StringComparison.Ordinal), "sdd.toml : nom du projet");
        Check(toml.Contains("version = \"1.1\"", StringComparison.Ordinal), "sdd.toml : doctrine pin v1.1");
        Check(toml.Contains("lang = \"en\"", StringComparison.Ordinal), "sdd.toml : locale par défaut (en)");

        string wf = Read(Path.Combine(dir, ".github", "workflows", "sdd-lint.yml"));
        Check(wf.Contains("lint --ci", StringComparison.Ordinal) && wf.Contains("actions/setup-dotnet", StringComparison.Ordinal),
              "workflow CI gate fonctionnel (REQ-CLI09)");
    }

    private static void Test_Init_Necrase_Pas(string sandbox)
    {
        Console.WriteLine("T2 — sdd init : jamais d'écrasement");
        string dir = FreshProject(sandbox, "init-twice");
        Check(RunCli(dir, "init", "--projet", "p1").exit == 0, "premier init OK");
        string doctrineBefore = Read(Path.Combine(dir, "docs", "DOCTRINE.md"));
        var (exit, _) = RunCli(dir, "init", "--projet", "p1");
        Check(exit != 0, "second init refusé (exit ≠ 0)");
        Check(Read(Path.Combine(dir, "docs", "DOCTRINE.md")) == doctrineBefore, "DOCTRINE.md intact");
    }

    private static void Test_New_Sans_Init_Echoue(string sandbox)
    {
        Console.WriteLine("T3 — sdd new hors projet initialisé : refus");
        string dir = FreshProject(sandbox, "new-uninit");
        var (exit, output) = RunCli(dir, "new", "PORTAIL-CITOYEN");
        Check(exit != 0, "exit ≠ 0");
        Check(output.Contains("sdd.toml", StringComparison.Ordinal), "message pointe vers `sdd init`");
        Check(!File.Exists(Path.Combine(dir, "docs", "specs", "SPEC-PORTAIL-CITOYEN.md")), "aucun fichier créé");
    }

    private static void Test_New_Cree_Spec_Complete(string sandbox)
    {
        Console.WriteLine("T4 — sdd new PORTAIL-CITOYEN : squelette canonique (--lang fr)");
        string dir = FreshProject(sandbox, "new-ok");
        RunCli(dir, "init", "--projet", "portail-citoyen", "--lang", "fr");
        var (exit, _) = RunCli(dir, "new", "PORTAIL-CITOYEN");
        Check(exit == 0, "exit 0");

        string specPath = Path.Combine(dir, "docs", "specs", "SPEC-PORTAIL-CITOYEN.md");
        Check(File.Exists(specPath), "docs/specs/SPEC-PORTAIL-CITOYEN.md créé");
        string spec = Read(specPath);

        foreach (string section in new[]
        {
            "## Historique", "## Propos", "## Portée", "## Exigences fonctionnelles",
            "## Phases", "## Décisions", "## Impacts", "## Notes croisées", "## Limitations",
        })
        {
            Check(spec.Contains(section + "\n", StringComparison.Ordinal), $"section {section}");
        }

        Check(spec.Contains("### REQ-PORTAIL-CITOYEN01", StringComparison.Ordinal), "REQ GWT préfixée REQ-<FAMILLE>");
        Check(spec.Contains("**Étant donné**", StringComparison.Ordinal)
              && spec.Contains("**Quand**", StringComparison.Ordinal)
              && spec.Contains("**Alors**", StringComparison.Ordinal)
              && spec.Contains("**Et**", StringComparison.Ordinal), "quatuor GWT complet");
        int reqHeadings = spec.Split('\n').Count(l => l.StartsWith("### REQ-", StringComparison.Ordinal));
        Check(reqHeadings == 1, "exactement 1 cabecera ### REQ-");
        Check(spec.Contains("**Version** : 1.0 (Brouillon)", StringComparison.Ordinal), "Version 1.0 Brouillon");
        Check(spec.Contains("- v1.0 (", StringComparison.Ordinal) && spec.Contains(") : Brouillon initial", StringComparison.Ordinal),
              "Historique initialisé v1.0");
        Check(spec.Contains("[À RATIFIER]", StringComparison.Ordinal), "placeholders [À RATIFIER] présents");
        Check(!spec.Contains("{{FAMILLE}}", StringComparison.Ordinal) && !spec.Contains("{{DATE}}", StringComparison.Ordinal),
              "aucun marqueur de template non résolu");

        string state = Read(Path.Combine(dir, "docs", "AGENT_STATE.md"));
        Check(state.Contains("SPEC-PORTAIL-CITOYEN.md — Brouillon v1.0", StringComparison.Ordinal),
              "AGENT_STATE : entrée en vol créée (REQ-CLI03)");
    }

    private static void Test_New_Necrase_Pas_Et_Idempotence_AgentState(string sandbox)
    {
        Console.WriteLine("T5 — sdd new : pas d'écrasement, en vol non dupliquée");
        string dir = FreshProject(sandbox, "new-twice");
        RunCli(dir, "init", "--projet", "p2");
        Check(RunCli(dir, "new", "VIZ-LIGNAGE").exit == 0, "premier new OK");
        string specBefore = Read(Path.Combine(dir, "docs", "specs", "SPEC-VIZ-LIGNAGE.md"));
        Check(RunCli(dir, "new", "VIZ-LIGNAGE").exit != 0, "second new refusé");
        Check(Read(Path.Combine(dir, "docs", "specs", "SPEC-VIZ-LIGNAGE.md")) == specBefore, "spec intacte");
        int entries = Read(Path.Combine(dir, "docs", "AGENT_STATE.md"))
            .Split('\n').Count(l => l.StartsWith("- SPEC-VIZ-LIGNAGE.md", StringComparison.Ordinal));
        Check(entries == 1, "entrée en vol unique (pas de doublon)");
    }

    private static void Test_Args_Invalides(string sandbox)
    {
        Console.WriteLine("T6 — arguments invalides");
        string dir = FreshProject(sandbox, "bad-args");
        Check(RunCli(dir, "init").exit != 0, "init sans --projet → erreur");
        Check(RunCli(dir, "init", "--projet", "../traversee").exit != 0, "nom avec chemin → rejeté");
        Check(RunCli(dir, "new", "minuscule").exit != 0, "FAMILLE non conformes → rejetée");
        Check(RunCli(dir, "invente").exit != 0, "sous-commande inconnue → erreur");
    }

    // ---------- fixtures P2 ----------

    private static string MakeFixture(string sandbox, string label, string specContent,
        string backlog = "## Entrées\n\n- [ ] BUK-001 (2026-09-15, origine : test) truc → P1\n",
        string? tomlExtra = null,
        string? lang = null)
    {
        string dir = FreshProject(sandbox, label);
        Directory.CreateDirectory(Path.Combine(dir, "docs", "specs"));
        File.WriteAllText(Path.Combine(dir, "docs", "specs", "SPEC-T.md"), specContent);
        File.WriteAllText(Path.Combine(dir, "docs", "BACKLOG.md"),
            "# BACKLOG — t\n\n## Entrées\n\n" + (backlog.StartsWith("## Entrées") ? backlog[11..] : backlog));
        File.WriteAllText(Path.Combine(dir, "docs", "AGENT_STATE.md"),
            "# AGENT_STATE\n\n## État courant\n\n| Champ | Valeur |\n|---|---|\n| Spec de référence | — |\n");
        File.WriteAllText(Path.Combine(dir, "sdd.toml"),
            "[projet]\nnom = \"t\"\n" + (lang is null ? "" : $"lang = \"{lang}\"\n")
            + "\n[doctrine]\nversion = \"1.1\"\n" + (tomlExtra ?? ""));
        return dir;
    }

    private static (int exit, string output) RunLint(string dir)
    {
        var buf = new StringWriter();
        int code = Lint.Run(dir, buf);
        return (code, buf.ToString().Replace("\r\n", "\n"));
    }

    private static void Test_L001_ReqSansGwt(string sandbox)
    {
        Console.WriteLine("T7 — SDD-L001 : REQ sans GWT");
        string dir = MakeFixture(sandbox, "l001",
            "# Spec\n## Historique\n- v1.0 (2026-09-15) : x\n\n## Exigences\n\n### REQ-T001 : x\n**Étant donné** a\n**Quand** b\n");
        var (exit, output) = RunLint(dir);
        Check(exit == 1, "exit 1 (erreur bloquante)");
        Check(output.Contains("SDD-L001", StringComparison.Ordinal) && output.Contains("manque « Alors/Then »", StringComparison.Ordinal),
              "L001 signale Alors/Then manquant (motif bilingue)");
        Check(output.Contains("1 erreurs", StringComparison.Ordinal), "compteur erreurs = 1");
    }

    private static void Test_L002_DecisionSansStatut(string sandbox)
    {
        Console.WriteLine("T8 — SDD-L002 : décision sans statut");
        string dir = MakeFixture(sandbox, "l002",
            "# Spec\n## Historique\n- v1.0 : x\n\n## Décisions\n\n- **D1** ratifiée — RATIFIÉE 16/09\n- **D2** sans rien\n");
        var (exit, output) = RunLint(dir);
        Check(exit == 1, "exit 1");
        Check(output.Contains("✖ SDD-L002  décision sans statut : D2 (SPEC-T)", StringComparison.Ordinal),
              "format exact ligne D2 (SPEC-T)");
    }

    private static void Test_L003_RefFantasma_Et_Waiver(string sandbox)
    {
        Console.WriteLine("T9 — SDD-L003 : référence fantasma + waiver");
        string spec = "# Spec\n## Historique\n- v1.0 : x\n\n## Notes\n\nVoir SPEC-FANTOME.md pour la suite.\n";
        string dir = MakeFixture(sandbox, "l003", spec);
        var (exit, output) = RunLint(dir);
        Check(exit == 1, "sortie hors waiver → erreur");
        Check(output.Contains("✖ SDD-L003  référence fantasma", StringComparison.Ordinal), "ligne règle");
        Check(output.Contains("cite SPEC-FANTOME.md —", StringComparison.Ordinal), "ligne localisée (fichier:ligne)");
        Check(output.Contains("absente de docs/specs/", StringComparison.Ordinal), "ligne détail 2");

        string waivedDir = MakeFixture(sandbox, "l003-w", spec, tomlExtra:
            "\n[[waiver]]\nregle = \"SDD-L003\"\nportee = \"docs/specs/SPEC-T.md\"\njustification = \" externe \"\n");
        var (exit2, out2) = RunLint(waivedDir);
        Check(exit2 == 0, "avec waiver → exit 0");
        Check(out2.Contains("0 erreurs", StringComparison.Ordinal) && out2.Contains("1 waivers", StringComparison.Ordinal),
              "0 erreurs · 1 waivers");
    }

    private static void Test_L004_BacklogSansOrigine(string sandbox)
    {
        Console.WriteLine("T10 — SDD-L004 : entrée BACKLOG sans origine ni statut");
        string dir = MakeFixture(sandbox, "l004",
            "# Spec\n## Historique\n- v1.0 : x\n",
            backlog: "- [ ] BUK-999 — idée floue sans date\n- [ ] BUK-001 (2026-09-15, origine : ok) correcte → P1\n");
        var (exit, output) = RunLint(dir);
        Check(exit == 1, "exit 1");
        Check(output.Contains("SDD-L004", StringComparison.Ordinal) && output.Contains("BUK-999", StringComparison.Ordinal),
              "L004 vise BUK-999 seulement");
        Check(output.Contains("1 erreurs", StringComparison.Ordinal), "BUK-001 conformne non compte");
    }

    private static void Test_L005_PhaseSansJalon(string sandbox)
    {
        Console.WriteLine("T11 — SDD-L005 : phase sans jalon visible");
        string dir = MakeFixture(sandbox, "l005",
            "# Spec\n## Historique\n- v1.0 : x\n\n## Phases\n\n| Phase | Contenu | Jalon visible | Statut |\n|---|---|---|---|\n| P1 | a |  | ratifiée |\n| P2 | b | jalon ok | à approuver |\n");
        var (exit, output) = RunLint(dir);
        Check(exit == 1, "exit 1");
        Check(output.Contains("SDD-L005", StringComparison.Ordinal) && output.Contains("P1 —", StringComparison.Ordinal),
              "L005 vise la ligne P1");
    }

    private static void Test_L006_MagicNumbers(string sandbox)
    {
        Console.WriteLine("T12 — SDD-L006 : magic numbers (warning)");
        string dir = MakeFixture(sandbox, "l006",
            "# Spec\n## Historique\n- v1.0 : x\n\n```csharp\nvar timeout = 86400;\nvar annee = 2026;\n```\n");
        var (exit, output) = RunLint(dir);
        Check(exit == 0, "warning ne bloque pas (exit 0)");
        Check(output.Contains("SDD-L006", StringComparison.Ordinal) && output.Contains("86400", StringComparison.Ordinal),
              "L006 cite 86400");
        Check(!output.Contains("2026 (", StringComparison.Ordinal), "années tolérées");
        Check(output.Contains("1 warnings", StringComparison.Ordinal), "compteur warnings");
    }

    private static void Test_L007_SansHistorique(string sandbox)
    {
        Console.WriteLine("T13 — SDD-L007 : spec sans Historique (warning)");
        string dir = MakeFixture(sandbox, "l007", "# Spec\n\n## Propos\n\nx\n");
        var (exit, output) = RunLint(dir);
        Check(exit == 0, "exit 0");
        Check(output.Contains("SDD-L007", StringComparison.Ordinal), "L007 signalée en warning");
    }

    private static void Test_Lint_Propre_Exit0(string sandbox)
    {
        Console.WriteLine("T14 — projet généré propre : 0 erreurs, format résumé");
        string dir = FreshProject(sandbox, "lint-clean");
        RunCli(dir, "init", "--projet", "t");
        RunCli(dir, "new", "EXEMPLE");
        var (exit, output) = RunLint(dir);
        Check(exit == 0, "exit 0");
        Check(output.Contains("0 erreurs", StringComparison.Ordinal) && output.Contains("0 waivers", StringComparison.Ordinal),
              "résumé 0 erreurs · 0 waivers");
        Check(!output.Contains("warnings", StringComparison.Ordinal), "pas de champ warnings si 0 (conformité Annexe A)");
    }

    private static void Test_Status_ByteIdentique_AnnexeA(string sandbox)
    {
        Console.WriteLine("T15 — sdd status byte-identique à Annexe A (fixture)")
            ;
        string dir = FreshProject(sandbox, "status-norm");
        Directory.CreateDirectory(Path.Combine(dir, "docs", "specs"));
        File.WriteAllText(Path.Combine(dir, "sdd.toml"),
            "[projet]\nnom = \"mon-projet\"\n\n[doctrine]\nversion = \"1.0\"\n");

        string Deco(string name, string statut, string decs) =>
            $"# Spec {name}\n**Statut** : {statut}\n\n## Historique\n- v1.0 (2026-09-15) : x\n\n## Décisions\n\n{decs}\n";
        File.WriteAllText(Path.Combine(dir, "docs", "specs", "SPEC-A.md"),
            Deco("A", "Approuvée", "- **D1** a — RATIFIÉE\n- **D2** b — RATIFIÉE\n- **D3** c — différée (P3)\n"));
        File.WriteAllText(Path.Combine(dir, "docs", "specs", "SPEC-B.md"),
            Deco("B", "Approuvée", "- **D1** a — RATIFIÉE\n- **D2** b — RATIFIÉE\n- **D3** c — différée (P4)\n"));
        File.WriteAllText(Path.Combine(dir, "docs", "specs", "SPEC-C.md"),
            Deco("C", "Brouillon", "- **D1** a — RATIFIÉE\n- **D2** b — RATIFIÉE\n"));
        File.WriteAllText(Path.Combine(dir, "docs", "specs", "SPEC-EXEMPLE.md"),
            Deco("EXEMPLE", "En phase", "- **D1** z — ouverte\n")
            + "\n## Phases\n\n| Phase | Contenu | Jalon visible | Statut |\n|---|---|---|---|\n"
            + "| P1 | Composant X | livraison composant | **approuvée** |\n"
            + "| P2 | Intégration | intégration en production | à approuver |\n");

        File.WriteAllText(Path.Combine(dir, "docs", "BACKLOG.md"),
            "# BACKLOG\n\n## Entrées\n\n"
            + string.Concat(Enumerable.Range(1, 5).Select(i => $"- [ ] BUK-00{i} (2026-09-15, origine : t) x → P{i}\n"))
            + string.Concat(Enumerable.Range(6, 3).Select(i => $"- [x] BUK-00{i} (2026-09-15, origine : t) y → CLOS\n")));

        File.WriteAllText(Path.Combine(dir, "docs", "AGENT_STATE.md"),
            """
            # AGENT_STATE — mon-projet

            ## État courant

            | Champ | Valeur |
            |---|---|
            | Spec de référence | SPEC-EXEMPLE |
            | Phase active | P1 |
            | Progression | 60 % |

            ## Tâches bornées

            """ + string.Concat(Enumerable.Range(1, 11).Select(_ => "- [x] t\n"))
            + "- [ ] t-rouge\n");

        var buf = new StringWriter();
        Status.Run(dir, buf);
        string[] rendered = buf.ToString().Replace("\r\n", "\n").TrimEnd('\n').Split('\n');

        string[] sample = Sample("status-sample.txt"); // lignes 1..11 = box complet
        Check(rendered.Length == sample.Length, $"nombre de lignes {rendered.Length} == {sample.Length}");
        bool identical = rendered.Length == sample.Length;
        for (int i = 0; identical && i < sample.Length; i++)
        {
            if (rendered[i] != sample[i])
            {
                identical = false;
                Console.WriteLine($"    ligne {i + 1} diffère :\n      rendu : «{rendered[i]}»\n      attendu : «{sample[i]}»");
            }
        }

        Check(identical, "status byte-identique à l'Annexe A");
    }

    private static void Test_Dogfood_SddKit(string startup, string sandbox)
    {
        Console.WriteLine("T16 — dogfooding : lint propre sur le repo sdd-kit lui-même");
        string repoSpecs = Path.Combine(startup, "docs", "specs", "SPEC-OUTIL-SDD.md");
        if (!File.Exists(repoSpecs))
        {
            Console.WriteLine("  (non exécuté hors racine du repo — lancer `dotnet run` depuis ~/sdd-kit)");
            return;
        }

        var (exit, output) = RunLint(startup);
        Check(exit == 0, "sdd lint repo → exit 0 (0 erreurs)");
        Check(output.Contains("0 erreurs", StringComparison.Ordinal), "0 erreurs");
        Check(output.Contains("1 waivers", StringComparison.Ordinal), "1 waiver justifié (SPEC-CAS-VIZ-LIGNAGE externe)");

        // AGENT_STATE.md est gitignoré et présent en local (pointe vers
        // SPEC-OUTIL-SDD) : le rendu « en vol » à évaluer est celui du repo
        // COMMITTÉ (sans le fichier local, archivé par 979a6c7). On évalue donc
        // une copie du repo (sans .git) dont on a retiré AGENT_STATE.md.
        string copy = Path.Combine(sandbox, "dogfood-repo");
        CopyRepoExcludingGit(startup, copy);
        string copiedAgentState = Path.Combine(copy, "docs", "AGENT_STATE.md");
        if (File.Exists(copiedAgentState))
        {
            File.Delete(copiedAgentState);
        }

        var buf = new StringWriter();
        Status.Run(copy, buf);
        string[] lines = buf.ToString().Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
        Check(lines[0].StartsWith('┌') && lines[^1].StartsWith('└'), "status repo : box complet");
        Check(lines.All(l => l.Length == 64), "toutes les lignes du box à 64 caractères");
        // AGENT_STATE retiré (repo committé sans lui) : EN VOL « — » est le rendu honnête attendu
        Check(lines.Any(l => l.Contains("EN VOL   —", StringComparison.Ordinal)),
              "repo committé sans AGENT_STATE : EN VOL — (aucune progression inventée)");
    }

    // ---------- P3 : decide / trace / agent-brief ----------

    private static string InitGitProject(string sandbox, string label)
    {
        string dir = FreshProject(sandbox, label);
        RunCli(dir, "init", "--projet", "portail-citoyen");
        RunCli(dir, "new", "PORTAIL-CITOYEN");
        Git.Run(dir, "init", "-b", "main");
        Git.Run(dir, "config", "user.name", "sdd-tests");
        Git.Run(dir, "config", "user.email", "tests@local");
        Git.Run(dir, "add", "-A");
        Git.Run(dir, "commit", "-m", "chore(sdd): init — artefacts doctrine v1.0");
        return dir;
    }

    private static void Test_Decide(string sandbox)
    {
        Console.WriteLine("T17 — sdd decide : ligne + Historique + commit atomique");
        string dir = InitGitProject(sandbox, "decide");
        var (exit, _) = RunCli(dir, "decide", "SPEC-PORTAIL-CITOYEN", "D1",
            "Distribution par dotnet tool interne.", "--ratifiee");
        Check(exit == 0, "exit 0");

        string spec = Read(Path.Combine(dir, "docs", "specs", "SPEC-PORTAIL-CITOYEN.md"));
        Check(spec.Contains("- **D1** Distribution par dotnet tool interne. — **RATIFIÉE ", StringComparison.Ordinal),
              "ligne D1 = texte du responsable + RATIFIÉE + date");
        Check(Regex.IsMatch(spec, @"\*\*Version\*\*\s*: 1\.1"), "bump version mineure 1.0 → 1.1");
        Check(Regex.IsMatch(spec, @"- v1\.1 \(\d{2}/\d{2}/\d{4}\) : décision D1 ratifiée par le responsable"),
              "Historique appendu (dd/MM/yyyy)");
        Check(RunCli(dir, "decide", "SPEC-PORTAIL-CITOYEN", "D1", "x", "--ratifiee").exit == 0, "re-décide idempotent-ish (exit 0)");
        string log = Git.Run(dir, "log", "--format=%s").stdout;
        Check(log.Contains("docs(portail-citoyen): ratification D1 — v1.1", StringComparison.Ordinal),
              "commit atomique généré");
        Check(RunCli(dir, "decide", "SPEC-INEXISTANTE", "D1", "x", "--ratifiee").exit != 0, "spec inconnue → erreur");
        Check(RunCli(dir, "decide", "SPEC-PORTAIL-CITOYEN", "D9", "x", "--ratifiee").exit != 0, "D9 absent → erreur");
    }

    private static void Test_Trace(string sandbox)
    {
        Console.WriteLine("T18 — sdd trace : commits + statut global");
        string dir = InitGitProject(sandbox, "trace");
        var (exit0, out0) = (RunCli(dir, "trace", "REQ-PORTAIL-CITOYEN01").exit, Capture(dir, "trace", "REQ-PORTAIL-CITOYEN01"));
        Check(exit0 == 0, "exit 0");
        Check(out0.Contains("Commits mentionnant la REQ : 0", StringComparison.Ordinal)
              && out0.Contains("non démarrée", StringComparison.Ordinal), "0 commit → non démarrée");

        Git.Run(dir, "commit", "--allow-empty", "-m", "feat(cli): Implements REQ-PORTAIL-CITOYEN01");
        string out1 = Capture(dir, "trace", "REQ-PORTAIL-CITOYEN01");
        Check(out1.Contains("Commits mentionnant la REQ : 1", StringComparison.Ordinal), "1 commit trouvé");
        Check(out1.Contains("Implements REQ-PORTAIL-CITOYEN01", StringComparison.Ordinal), "sujet du commit listé");
        Check(out1.Contains("partielle", StringComparison.Ordinal), "phase non approuvée → partielle");
        Check(RunCli(dir, "trace", "REQ-FANTAISIE99").exit != 0, "REQ hors spec → erreur");
    }

    private static string Capture(string dir, params string[] args)
    {
        string previous = Directory.GetCurrentDirectory();
        var buf = new StringWriter();
        TextWriter o = Console.Out, e = Console.Error;
        Console.SetOut(buf);
        Console.SetError(buf);
        try
        {
            Directory.SetCurrentDirectory(dir);
            Program.Main(args);
        }
        finally
        {
            Console.SetOut(o);
            Console.SetError(e);
            Directory.SetCurrentDirectory(previous);
        }

        return buf.ToString();
    }

    private static void Test_AgentBrief(string sandbox)
    {
        Console.WriteLine("T19 — sdd agent-brief : prompt auto-suffisant");
        string dir = InitGitProject(sandbox, "brief");
        RunCli(dir, "decide", "SPEC-PORTAIL-CITOYEN", "D1", "dotnet tool.", "--ratifiee");
        string outp = Capture(dir, "agent-brief", "SPEC-PORTAIL-CITOYEN", "P1", "--pour", "qwenwork");
        Check(outp.Contains("# Tâche bornée : SPEC-PORTAIL-CITOYEN — P1", StringComparison.Ordinal), "titre");
        Check(outp.Contains("## Périmètre strict", StringComparison.Ordinal) && outp.Contains("Exclus (ne pas toucher", StringComparison.Ordinal),
              "périmètre inclus/exclus");
        Check(outp.Contains("— **RATIFIÉE", StringComparison.Ordinal), "décision ratifiée incrustée");
        Check(outp.Contains("1. **Spec before code**", StringComparison.Ordinal), "doctrine incrustée (verbatim docs/DOCTRINE.md, locale du projet)");
        Check(outp.Contains("## Format de commit attendu", StringComparison.Ordinal)
              && outp.Contains("## Format de report attendu", StringComparison.Ordinal), "formats commit+report");
        Check(outp.Contains("destinataire : qwenwork", StringComparison.Ordinal), "destinataire");
        Check(outp.Contains("Validation", StringComparison.Ordinal), "section validation");
    }

    private static void Test_AgentBrief_Dogfood_P3(string startup)
    {
        Console.WriteLine("T20 — agent-brief dogfooding sur SPEC-OUTIL-SDD P3");
        if (!File.Exists(Path.Combine(startup, "docs", "specs", "SPEC-OUTIL-SDD.md")))
        {
            Console.WriteLine("  (ignoré hors racine du repo)");
            return;
        }

        string outp = Capture(startup, "agent-brief", "SPEC-OUTIL-SDD", "P3", "--pour", "qwenwork");
        Check(outp.Contains("### REQ-CLI06", StringComparison.Ordinal)
              && outp.Contains("### REQ-CLI07", StringComparison.Ordinal)
              && outp.Contains("### REQ-CLI08", StringComparison.Ordinal),
              "les 3 REQ de P3 (decide/trace/agent-brief) sont incrustées");
        Check(!outp.Contains("### REQ-CLI01", StringComparison.Ordinal), "REQ de P1 exclues du brief P3");
        Check(outp.Split("- **D").Length - 1 >= 7, "les 7 décisions ratifiées sont incrustées");
        Check(outp.Contains("contrat humain↔agent généré", StringComparison.Ordinal), "jalon P3 présent");
    }

    // ---------- P4 : adopt + CI ----------

    private static void Test_Adopt_Brownfield(string sandbox)
    {
        Console.WriteLine("T21 — sdd adopt : détection des 5 patterns (hors-ligne pour les liens)");
        string dir = FreshProject(sandbox, "adopt");
        Directory.CreateDirectory(Path.Combine(dir, "Pages"));
        Directory.CreateDirectory(Path.Combine(dir, "Components"));
        Directory.CreateDirectory(Path.Combine(dir, "wwwroot"));
        File.WriteAllText(Path.Combine(dir, "Pages", "Accueil.razor"),
            "@page \"/accueil\"\n<h1>Accueil</h1>\n");
        File.WriteAllText(Path.Combine(dir, "Pages", "Dashboard.razor"),
            "@page \"/tableau-de-bord\"\n<h1>Dashboard</h1>\n");
        File.WriteAllText(Path.Combine(dir, "Components", "NavMenu.razor"),
            "<nav><NavLink href=\"/accueil\">Accueil</NavLink></nav>\n");
        File.WriteAllText(Path.Combine(dir, "Pages", "Rapport.razor"),
            "@page \"/rapport\"\n@* // composant de rapport *@\n"
            + "// TODO: brancher l'API réelle\n"
            + "var chart = new Chart(el, { data: { datasets: [] } });\n"
            + "ShowToast(Success, \"✔ Export terminé (0 éléments)\");\n");
        File.WriteAllText(Path.Combine(dir, "Pages", "Kpis.razor"),
            "@page \"/kpis\"\n<p>100 % des dossiers numérisés</p>\n<p>0 items traités</p>\n");
        File.WriteAllText(Path.Combine(dir, "wwwroot", "index.html"),
            "<html><body><a href=\"https://exemple-introuvable-sdd.test/404\">lien</a></body></html>\n");

        Environment.SetEnvironmentVariable("SDD_SKIP_NETWORK", "1");
        (int exit, string output) run;
        try
        {
            run = RunCli(dir, "adopt", "--projet", "portail-citoyen");
        }
        finally
        {
            Environment.SetEnvironmentVariable("SDD_SKIP_NETWORK", null);
        }

        int exit = run.exit;
        string output = run.output;

        Check(exit == 0, "adopt exit 0");
        Check(output.Contains("route orpheline", StringComparison.Ordinal), "sortie : route orpheline")
            ;
        Check(output.Contains("hors-ligne", StringComparison.Ordinal), "liens non vérifiés déclarés hors-ligne (zéro faux positif)");

        string backlog = Read(Path.Combine(dir, "docs", "BACKLOG.md"));
        Check(backlog.Contains("route orpheline", StringComparison.Ordinal), "BUK route orpheline (/tableau-de-bord)");
        Check(backlog.Contains("TODO/FIXME", StringComparison.Ordinal), "BUK mock TODO");
        Check(backlog.Contains("sans données réelles", StringComparison.Ordinal), "BUK chart sans données");
        Check(backlog.Contains("fausse confirmation", StringComparison.Ordinal), "BUK fausse confirmation (succès N=0)");
        Check(backlog.Contains("métriques contradictoires", StringComparison.Ordinal), "BUK métriques 100 % vs 0");
        Check(backlog.Contains("- [ ] BUK-001", StringComparison.Ordinal) && backlog.Contains("2026-", StringComparison.Ordinal)
              && backlog.Contains("sdd adopt", StringComparison.Ordinal), "entrées BUK avec date + origine + statut ouvert");
        Check(File.Exists(Path.Combine(dir, "sdd.toml")) && File.Exists(Path.Combine(dir, "docs", "DOCTRINE.md")),
              "infrastructures SDD créées (DOCTRINE, BACKLOG, AGENT_STATE, sdd.toml, workflow)");
        Check(File.ReadAllText(Path.Combine(dir, "Pages", "Dashboard.razor")).Contains("@page", StringComparison.Ordinal),
              "code existant intact (aucune modification du projet)");
    }

    private static void Test_Adopt_DejaInitialise(string sandbox)
    {
        Console.WriteLine("T22 — sdd adopt refuse un projet déjà initialisé");
        string dir = FreshProject(sandbox, "adopt-twice");
        Directory.CreateDirectory(Path.Combine(dir, "Pages"));
        File.WriteAllText(Path.Combine(dir, "Pages", "A.razor"), "@page \"/a\"\n");
        Check(RunCli(dir, "adopt", "--projet", "p").exit == 0, "premier adopt OK");
        var (exit, output) = RunCli(dir, "adopt", "--projet", "p");
        Check(exit != 0, "second adopt refusé");
    }

    private static void Test_Lint_CI(string sandbox)
    {
        Console.WriteLine("T23 — sdd lint --ci : format condensé + exit codes");
        string dir = FreshProject(sandbox, "ci");
        RunCli(dir, "init", "--projet", "t");
        RunCli(dir, "new", "EXEMPLE");
        string outp = Capture(dir, "lint", "--ci");
        Check(outp.Contains("RESUME regles_ok=", StringComparison.Ordinal) && outp.Contains("erreurs=0", StringComparison.Ordinal),
              "propre : RESUME erreurs=0");
        Check(!outp.Contains("·", StringComparison.Ordinal), "pas de format normatif humain en mode --ci");
        Check(outp.TrimEnd().Length > 0 && outp.Split('\n').All(l => !l.StartsWith('✔')), "aucune sortie box/humaine");

        string specPath = Path.Combine(dir, "docs", "specs", "SPEC-EXEMPLE.md");
        string spec = Read(specPath).Replace("**Then** [TO RATIFY]", "// Then removed");
        File.WriteAllText(specPath, spec);
        string outp2 = Capture(dir, "lint", "--ci");
        Check(outp2.Contains("SDD-L001 ERREUR", StringComparison.Ordinal) && outp2.Contains("erreurs=1", StringComparison.Ordinal),
              "erreur cassante : ligne condensée SDD-L001 ERREUR + erreurs=1");
        Check(CaptureExit(dir) == 1, "exit code 1 quand ≥1 erreur");
        string? gha = Environment.GetEnvironmentVariable("GITHUB_ACTIONS");
        try
        {
            Environment.SetEnvironmentVariable("GITHUB_ACTIONS", null);
            Check(!Capture(dir, "lint", "--ci").Contains("::error", StringComparison.Ordinal),
                  "hors CI : pas d'annotations GHA (GITHUB_ACTIONS non défini)");
            Environment.SetEnvironmentVariable("GITHUB_ACTIONS", "true");
            Check(Capture(dir, "lint", "--ci").Contains("::error", StringComparison.Ordinal),
                  "dans CI : annotations ::error émises pour chaque erreur");
        }
        finally
        {
            Environment.SetEnvironmentVariable("GITHUB_ACTIONS", gha);
        }
    }

    /// <summary>
    /// Exécute `lint --ci` et renvoie seulement le code de sortie. La sortie est
    /// capturée (jamais écrite sur le vrai stdout) : sous GitHub Actions, les
    /// fixtures d'erreur émettraient sinon des annotations `::error` qui
    /// passeraient pour de vraies erreurs du dépôt dans le log de CI.
    /// </summary>
    private static int CaptureExit(string dir)
    {
        string previous = Directory.GetCurrentDirectory();
        TextWriter originalOut = Console.Out;
        TextWriter originalErr = Console.Error;
        Console.SetOut(new StringWriter());
        Console.SetError(new StringWriter());
        try
        {
            Directory.SetCurrentDirectory(dir);
            return Program.Main(new[] { "lint", "--ci" });
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalErr);
            Directory.SetCurrentDirectory(previous);
        }
    }

    // ---------- micro-fix : usage / --version / adopt vide ----------

    private static void Test_Usage_Honnete()
    {
        Console.WriteLine("T24 — help honnête : 8 commandes, aucune promesse future");
        string help = Capture(Directory.GetCurrentDirectory(), "help");
        foreach (string cmd in new[] { "sdd init", "sdd adopt", "sdd new", "sdd lint", "sdd status", "sdd decide", "sdd trace", "sdd agent-brief" })
        {
            Check(help.Contains(cmd, StringComparison.Ordinal), $"help liste {cmd}");
        }

        Check(!help.Contains("Reste à venir", StringComparison.Ordinal), "aucune annonce de phase future");
        Check(help.Contains("--version", StringComparison.Ordinal), "help mentionne --version");
    }

    private static void Test_Version()
    {
        Console.WriteLine("T25 — sdd --version / -v (source unique : version de l'assembly)");
        string attendue = typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "";
        string v1 = Capture(Directory.GetCurrentDirectory(), "--version");
        string v2 = Capture(Directory.GetCurrentDirectory(), "-v");
        Check(v1.Contains($"sdd {attendue}", StringComparison.Ordinal), $"--version → sdd {attendue}");
        Check(v2.Contains($"sdd {attendue}", StringComparison.Ordinal), "-v idem (aucune littérale dupliquée)");
        Check(attendue == "1.3.0", "l'assembly est bien 1.3.0 (garde anti-dérive du csproj)");
        Check(v1.Contains("doctrine v1.1", StringComparison.Ordinal), "pin doctrine affiché");
    }

    private static void Test_Adopt_Vide(string sandbox)
    {
        Console.WriteLine("T26 — sdd adopt sans hallazgo : pas de rang vide");
        string dir = FreshProject(sandbox, "adopt-vide");
        var (exit, output) = RunCli(dir, "adopt", "--projet", "propre");
        Check(exit == 0, "exit 0");
        Check(output.Contains("aucune entrée BACKLOG créée", StringComparison.Ordinal), "message explicite");
        Check(!output.Contains("BUK-001…BUK-000", StringComparison.Ordinal), "rang vide supprimé");
        Check(Read(Path.Combine(dir, "docs", "BACKLOG.md")).Contains("_(empty)_", StringComparison.Ordinal), "BACKLOG reste vide (défaut EN)");
    }

    private static void Test_I18n_Garde(string sandbox)
    {
        Console.WriteLine("T27 — garde i18n : ressources FR/EN + SDD-L008 selon la locale du projet");
        var parLocale = new (string Lang, string[] Files)[]
        {
            ("fr", new[] { "DOCTRINE.fr.md", "spec-template.fr.md", "AGENT_STATE.fr.md", "BACKLOG.fr.md" }),
            ("en", new[] { "DOCTRINE.en.md", "spec-template.en.md", "AGENT_STATE.en.md", "BACKLOG.en.md" }),
        };
        foreach ((string lang, string[] files) in parLocale)
        {
            foreach (string f in files)
            {
                string text = Program.Resource(f);
                foreach (string t in Lint.BlacklistFor(lang))
                {
                    Check(!text.Contains(t, StringComparison.OrdinalIgnoreCase), $"resource {f} sans « {t} »");
                }
            }
        }

        Check(Program.Resource("spec-template.en.md").Contains("Owner", StringComparison.Ordinal),
              "le template EN dit « Owner » (légitime en projet anglophone)");
        Check(!Lint.BlacklistFor("en").Contains("owner", StringComparer.OrdinalIgnoreCase),
              "« owner » hors liste noire pour un projet EN (D3 v1.1)");
        Check(Lint.BlacklistFor("fr").Contains("owner", StringComparer.OrdinalIgnoreCase),
              "« owner » en liste noire pour un projet FR (D3)");

        string dirVide = FreshProject(sandbox, "i18n-adopt");
        var (_, adoptOut) = RunCli(dirVide, "adopt", "--projet", "propre");
        foreach (string t in Lint.LangBlacklist)
        {
            Check(!adoptOut.Contains(t, StringComparison.OrdinalIgnoreCase), $"sortie adopt sans « {t} »");
        }

        string contenu = "# Spec\n## Historique\n- v1.0 : x\n\n## Notes\n\nIdée pospuesta et un hallazgo isolé, "
            + "plus des hallazgos divers, ratifié par l'owner ; « Lee … y continúa » et sa cabecera aussi.\n";

        string dirFr = MakeFixture(sandbox, "l008-fr", contenu, lang: "fr");
        var (exitFr, outFr) = RunLint(dirFr);
        Check(exitFr == 0, "L008 est un warning : ne bloque pas");
        Check(outFr.Contains("SDD-L008", StringComparison.Ordinal)
              && outFr.Contains("langue non conforme à la locale du projet", StringComparison.Ordinal),
              "SDD-L008 signalé (un warning par terme présent)");
        Check(outFr.Contains("6 warnings", StringComparison.Ordinal), "projet FR : les 6 termes sont détectés");

        string dirEn = MakeFixture(sandbox, "l008-en", contenu, lang: "en");
        var (_, outEn) = RunLint(dirEn);
        Check(outEn.Contains("5 warnings", StringComparison.Ordinal),
              "projet EN : 5 warnings — « owner » est légitime en anglais");
    }

    private static void Test_Decide_Idempotence(string sandbox)
    {
        Console.WriteLine("T28 — sdd decide idempotent (micro-fix 1.0.2)");
        string dir = InitGitProject(sandbox, "idem");
        string specPath = Path.Combine(dir, "docs", "specs", "SPEC-PORTAIL-CITOYEN.md");
        int RatifEntries() => Read(specPath).Split('\n').Count(l => l.Contains(": décision D1 ratifiée", StringComparison.Ordinal));

        var (e1, _) = RunCli(dir, "decide", "SPEC-PORTAIL-CITOYEN", "D1", "Même texte.", "--ratifiee");
        Check(e1 == 0, "decide #1 appliqué");
        Check(RatifEntries() == 1, "1 entrée Historique après #1");

        var (e2, out2) = RunCli(dir, "decide", "SPEC-PORTAIL-CITOYEN", "D1", "Même texte.", "--ratifiee");
        Check(e2 == 0, "decide #2 (texte identique) → exit 0");
        Check(out2.Contains("no-op", StringComparison.Ordinal), "decide #2 déclaré no-op");
        Check(RatifEntries() == 1, "toujours 1 seule entrée Historique (zéro duplicat)");
        Check(Regex.IsMatch(Read(specPath), @"\*\*Version\*\*\s*: 1\.1"), "un seul bump (v1.1)")
            ;
        int commits = Git.Run(dir, "rev-list", "--count", "HEAD").stdout.Trim() is var n && int.TryParse(n, out int c) ? c : 0;
        RunCli(dir, "decide", "SPEC-PORTAIL-CITOYEN", "D1", "Même texte.", "--ratifiee");
        int commitsAfterNoop = Git.Run(dir, "rev-list", "--count", "HEAD").stdout.Trim() is var n2 && int.TryParse(n2, out int c2) ? c2 : 0;
        Check(commitsAfterNoop == commits, "no-op ne crée aucun commit");

        var (e3, _) = RunCli(dir, "decide", "SPEC-PORTAIL-CITOYEN", "D1", "Même texte.", "--ratifiee", "--force");
        Check(e3 == 0 && RatifEntries() == 2, "--force réédite (2e entrée)");
        var (e4, _) = RunCli(dir, "decide", "SPEC-PORTAIL-CITOYEN", "D1", "Texte différent.", "--ratifiee");
        Check(e4 == 0 && RatifEntries() == 3, "texte différent → update + 3e entrée normalement");
    }

    // ---------- micro-fix audit externe DeepSeek (BUK-009/010/011) ----------

    private static void Test_Adopt_BacklogPreexistant(string sandbox)
    {
        Console.WriteLine("T29 — adopt sur BACKLOG préexistant : append honnête (BUK-009)");
        string dir = FreshProject(sandbox, "adopt-append");
        Directory.CreateDirectory(Path.Combine(dir, "docs"));
        Directory.CreateDirectory(Path.Combine(dir, "Pages"));
        string original =
            "# BACKLOG — legacy\n\n## Entrées\n\n- [ ] BUK-777 (2026-09-01, origine : audit manuel) dette existante → P1\n";
        File.WriteAllText(Path.Combine(dir, "docs", "BACKLOG.md"), original);
        File.WriteAllText(Path.Combine(dir, "Pages", "Rapport.razor"),
            "@page \"/rapport\"\n// TODO: brancher l'API\n");
        Environment.SetEnvironmentVariable("SDD_SKIP_NETWORK", "1");
        var (exit, output) = RunCli(dir, "adopt", "--projet", "legacy");
        Environment.SetEnvironmentVariable("SDD_SKIP_NETWORK", null);

        Check(exit == 0, "adopt exit 0");
        string after = Read(Path.Combine(dir, "docs", "BACKLOG.md"));
        Check(after.Contains("BUK-777", StringComparison.Ordinal) && after.Contains("dette existante", StringComparison.Ordinal),
              "contenu préexistant INTACT (pas d'écrasement)");
        Check(after.Contains("<!-- sdd-adopt legacy", StringComparison.Ordinal), "marqueur d'append présent");
        Check(after.Contains("- [ ] BUK-001", StringComparison.Ordinal), "BUK de l'audit APPENDU (pas jeté)");
        Check(output.Contains("enregistrés", StringComparison.Ordinal) && after.Contains("BUK-001", StringComparison.Ordinal),
              "le résumé « enregistrés » est vrai : les entrées sont sur disque");
        Check(output.Contains("mis à jour (append sous marqueur)", StringComparison.Ordinal), "log honnête pour le fichier préexistant");
    }

    private static void Test_Workflow_Installable(string startup)
    {
        Console.WriteLine("T30 — workflow généré : guard d'installation, jamais de « command not found » nu (BUK-010)");
        string wf = Scaffold.Workflow();
        Check(wf.Contains("command -v sdd", StringComparison.Ordinal), "garde command -v sdd présente");
        Check(wf.Contains("exit 2", StringComparison.Ordinal) && wf.Contains("introuvable", StringComparison.Ordinal),
              "sinon message lisible + exit ≠ 0");
        Check(!Regex.IsMatch(wf, @"else\s*\n\s*sdd lint --ci"), "aucun appel brut `sdd` non gardé");
        string repoWf = Path.Combine(startup, ".github", "workflows", "sdd-lint.yml");
        if (File.Exists(repoWf))
        {
            Check(Read(repoWf).TrimEnd() == wf.TrimEnd(), "le workflow du propre repo sdd-kit est à jour de la template");
        }
    }

    private static void Test_Decide_SpecIncomplete(string sandbox)
    {
        Console.WriteLine("T31 — decide sur spec sans Version/Historique : refus net, document intact (BUK-011)");
        string dir = FreshProject(sandbox, "decide-incomplete");
        Directory.CreateDirectory(Path.Combine(dir, "docs", "specs"));
        string content = "# Spec LEGACY\n\n## Décisions\n\n- **D1** choix hérité — à ratifier\n";
        string specPath = Path.Combine(dir, "docs", "specs", "SPEC-LEGACY.md");
        File.WriteAllText(specPath, content);
        byte[] before = File.ReadAllBytes(specPath);
        var (exit, output) = RunCli(dir, "decide", "SPEC-LEGACY", "D1", "choix hérité", "--ratifiee");
        Check(exit != 0, "exit ≠ 0");
        Check(output.Contains("**Version**", StringComparison.Ordinal) && output.Contains("## Historique", StringComparison.Ordinal),
              "l'erreur nomme les DEUX sections manquantes");
        Check(File.ReadAllBytes(specPath).SequenceEqual(before), "document byte-idéntique (aucune corruption)");
    }

    // ---------- micro-fix audit externe II (BUK-012..015) ----------

    private static void Test_Status_SansSpecEnVol(string sandbox)
    {
        Console.WriteLine("T32 — status sans spec en vol : EN VOL — , JALON — , compteurs = Statut réel (BUK-012)");
        string dir = FreshProject(sandbox, "status-vol");
        Directory.CreateDirectory(Path.Combine(dir, "docs", "specs"));
        File.WriteAllText(Path.Combine(dir, "sdd.toml"), "[projet]\nnom = \"t\"\n\n[doctrine]\nversion = \"1.0\"\n");
        File.WriteAllText(Path.Combine(dir, "docs", "specs", "SPEC-ALPHA.md"),
            "**Statut** : Brouillon\n\n## Historique\n- v1.0 : x\n");
        File.WriteAllText(Path.Combine(dir, "docs", "specs", "SPEC-BETA.md"),
            "**Statut** : Approuvée\n\n## Historique\n- v1.0 : x\n");
        File.WriteAllText(Path.Combine(dir, "docs", "AGENT_STATE.md"),
            "| Champ | Valeur |\n|---|---|\n| Spec de référence | — |\n| Phase active | — |\n");
        var buf = new StringWriter();
        Status.Run(dir, buf);
        string outp = buf.ToString().Replace("\r\n", "\n");
        Check(outp.Contains("EN VOL   —", StringComparison.Ordinal) && !outp.Contains("◐", StringComparison.Ordinal),
              "aucune spec en vol : « — » sans progression inventée");
        Check(outp.Contains("JALON    —", StringComparison.Ordinal), "jalon — aussi");
        Check(outp.Contains("Brouillon 1 · Approuvée 1 · En phase 0", StringComparison.Ordinal),
              "compteurs issus UNIQUEMENT des **Statut** (la présence de fichiers SPEC-* ne force rien)");
    }

    private static void Test_Status_PhaseInconnue(string sandbox)
    {
        Console.WriteLine("T44 — EN VOL sans phase : jamais de parenthèses vides « () »");
        string dir = FreshProject(sandbox, "status-phase");
        Directory.CreateDirectory(Path.Combine(dir, "docs", "specs"));
        File.WriteAllText(Path.Combine(dir, "sdd.toml"), "[projet]\nnom = \"t\"\n\n[doctrine]\nversion = \"1.0\"\n");
        File.WriteAllText(Path.Combine(dir, "docs", "specs", "SPEC-ALPHA.md"),
            "**Statut** : En phase\n\n## Historique\n- v1.0 : x\n");
        // Phase active sans identifiant Pn (ex : « v1.1.0 livrée »)
        File.WriteAllText(Path.Combine(dir, "docs", "AGENT_STATE.md"),
            "| Champ | Valeur |\n|---|---|\n| Spec de référence | SPEC-ALPHA |\n| Phase active | v1.1.0 livrée |\n");
        var buf = new StringWriter();
        Status.Run(dir, buf);
        string outp = buf.ToString().Replace("\r\n", "\n");
        Check(outp.Contains("EN VOL   SPEC-ALPHA", StringComparison.Ordinal)
              && !outp.Contains("()", StringComparison.Ordinal),
              "phase sans Pn : « EN VOL   SPEC-ALPHA » sans « () »");
        // Phase P2 citée mais absente de la table des phases de la spec
        File.WriteAllText(Path.Combine(dir, "docs", "AGENT_STATE.md"),
            "| Champ | Valeur |\n|---|---|\n| Spec de référence | SPEC-ALPHA |\n| Phase active | P2 |\n");
        buf = new StringWriter();
        Status.Run(dir, buf);
        outp = buf.ToString().Replace("\r\n", "\n");
        Check(outp.Contains("EN VOL   SPEC-ALPHA · P2", StringComparison.Ordinal)
              && !outp.Contains("()", StringComparison.Ordinal),
              "phase P2 sans contenu : « SPEC-ALPHA · P2 » sans parenthèses vides");
    }

    private static void Test_L003_DocsAnidados(string sandbox)
    {
        Console.WriteLine("T33 — L003 sur docs anidé (option a : glob récursif) (BUK-013)");
        string dir = MakeFixture(sandbox, "nested", "# Spec\n## Historique\n- v1.0 : x\n");
        Directory.CreateDirectory(Path.Combine(dir, "docs", "guides"));
        File.WriteAllText(Path.Combine(dir, "docs", "guides", "note.md"),
            "# Guide\n\nSe référer à SPEC-FANTOME.md pour le détail.\n");
        var (exit, output) = RunLint(dir);
        Check(exit == 1, "docs/guides/note.md n'est plus invisible : exit 1");
        Check(output.Contains("SDD-L003", StringComparison.Ordinal) && output.Contains("guides/note.md", StringComparison.Ordinal),
              "l'erreur localise guides/note.md");
    }

    private static void Test_WaiverInutilise(string sandbox)
    {
        Console.WriteLine("T34 — waiver SDD-L999 jamais déclenché : audible (BUK-014)");
        string dir = MakeFixture(sandbox, "waiver-typo", "# Spec\n## Historique\n- v1.0 : x\n",
            tomlExtra: "\n[[waiver]]\nregle = \"SDD-L999\"\nportee = \"\"\njustification = \"coquille volontaire pour le test \"\n");
        var (exit, output) = RunLint(dir);
        Check(exit == 0, "avertissement, pas blocant (politique des warnings)");
        Check(output.Contains("SDD-WVR", StringComparison.Ordinal) && output.Contains("SDD-L999", StringComparison.Ordinal),
              "le waiver typo est nommément listé");
        Check(Regex.IsMatch(output, @"sdd\.toml:\d+ waiver « SDD-L999 »"), "avec la ligne exacte du sdd.toml")
            ;
        Check(output.Contains("1 warnings", StringComparison.Ordinal), "comptabilisé comme warning");
    }

    private static void Test_Workflow_AvecTests()
    {
        Console.WriteLine("T35 — le gate CI court les tests (BUK-015)");
        string wf = Scaffold.Workflow();
        Check(wf.Contains("dotnet run --project tests/Sdd.Tests", StringComparison.Ordinal),
              "étape de tests présente dans la template");
        Check(wf.IndexOf("tests SDD", StringComparison.Ordinal) < wf.IndexOf("sdd lint --ci", StringComparison.Ordinal),
              "les tests tournent avant le lint");
    }

    // ---------- cosmétique finale (BUK-016…022) ----------

    private static void Test_Args_Validees(string sandbox)
    {
        Console.WriteLine("T36 — arguments validés (jamais ignorés en silence) (BUK-020)");
        string dir = FreshProject(sandbox, "args");
        var (s1, so1) = RunCli(dir, "status", "foo");
        Check(s1 != 0 && so1.Contains("argument inconnu", StringComparison.Ordinal), "sdd status foo → erreur explicite");
        var (s2, so2) = RunCli(dir, "lint", "--xyz");
        Check(s2 != 0 && so2.Contains("arguments inconnus", StringComparison.Ordinal), "sdd lint --xyz → erreur explicite");
        var (s3, so3) = RunCli(dir, "lint", "--help");
        Check(s3 == 0 && so3.Contains("Usage :", StringComparison.Ordinal), "sdd lint --help → usage, exit 0");
        var (s4, _) = RunCli(dir, "lint", "--ci", "--xyz");
        Check(s4 != 0, "mélange --ci + flag inconnu refusé");
        var (s5, _) = RunCli(dir, "lint", "--ci");
        Check(s5 == 0 || s5 == 1, "sdd lint --ci toujours accepté (5/6 exit selon projet)");
    }

    private static void Test_TomlMultiLigne(string sandbox)
    {
        Console.WriteLine("T37 — sdd.toml : chaines multilignes (BUK-022)");
        string dir = FreshProject(sandbox, "toml-ml");
        string[] tomlLines =
        {
            "[projet]",
            "nom = \"\"\"",
            "portail-citoyen",
            "(ligne ajoutée)",
            "\"\"\"",
            "",
            "[doctrine]",
            "version = '''1.0'''",
            "",
            "[[waiver]]",
            "regle = \"SDD-L999\"",
            "portee = ''''''",
            "justification = '''",
            "justification",
            "sur deux lignes",
            "'''",
        };
        File.WriteAllText(Path.Combine(dir, "sdd.toml"), string.Join("\n", tomlLines) + "\n");
        var meta = TomlLite.Load(dir);
        Check(meta.Nom == "portail-citoyen\n(ligne ajoutée)", "nom multiligne basique assemblé");
        Check(meta.Doctrine == "1.0", "simple quotes literals supportées");
        Check(meta.Waivers.Count == 1 && meta.Waivers[0].Justification == "justification\nsur deux lignes",
              "justification multiligne littérale assemblée");
    }

    private static void Test_PhaseMentions_Partage(string sandbox)
    {
        Console.WriteLine("T38 — PhaseMentions : une seule implémentation, comportement d'origine (BUK-021)");
        string dir = MakeFixture(sandbox, "pm",
            "# Spec\n**Version** : 1.0\n## Historique\n- v1.0 : x\n\n## Exigences\n\n"
            + "### REQ-PM01 : Initialisation de projet (init)\n**Étant donné** a\n**Quand** b\n**Alors** c\n\n"
            + "### REQ-PM02 : Arbitre (lint)\n**Étant donné** a\n**Quand** b\n**Alors** c\n\n"
            + "## Phases\n\n| Phase | Contenu | Jalon | Statut |\n|---|---|---|---|\n"
            + "| P1 | `sdd init` du projet | j1 | approuvée |\n| P2 | arbitre lint | j2 | à approuver |\n");
        var spec = SpecModel.Load(Path.Combine(dir, "docs", "specs", "SPEC-T.md"));
        Check(spec.PhaseMentions("`sdd init` du projet", "REQ-PM01"), "parenthèse du titre → matching");
        Check(!spec.PhaseMentions("`sdd init` du projet", "REQ-PM02"), "pas de fuite entre phases");
        Check(spec.PhaseMentions("arbitre SDD-L001..L008", "REQ-PM02"), "id ou mot-signature → matching");
        Check(!spec.PhaseMentions("phase sans rapport", "REQ-INCONNUE99"), "REQ absente → false, sans exception");
    }

    private static void Test_Exemple_HelloSdd(string startup)
    {
        Console.WriteLine("T39 — exemple hello-sdd : le script tourne et le dashboard documenté est réel");
        string script = Path.Combine(startup, "examples", "hello-sdd", "demo.sh");
        if (!File.Exists(script))
        {
            Console.WriteLine("  (non exécuté hors racine du repo — lancer `dotnet run` depuis la racine)");
            return;
        }

        foreach (string lang in new[] { "en", "fr", "es" })
        {
            var (exit, output) = RunProcess("bash", startup, script, lang);
            Check(exit == 0, $"demo.sh {lang} exit 0 (scénario complet + auto-vérification)");
            Check(output.Contains($"matches the real output of sdd status ({lang})", StringComparison.Ordinal),
                  $"dashboard.{lang}.txt auto-vérifié contre la sortie réelle de sdd status");
        }
    }

    // ---------- v1.1 : locale par projet ----------

    private static void Test_Locale_Fr(string sandbox)
    {
        Console.WriteLine("T40 — sdd init --lang fr : artefacts FR complets (doctrine v1.1)");
        string dir = FreshProject(sandbox, "locale-fr");
        var (exit, _) = RunCli(dir, "init", "--projet", "test-fr", "--lang", "fr");
        Check(exit == 0, "exit 0");

        string toml = Read(Path.Combine(dir, "sdd.toml"));
        Check(toml.Contains("lang = \"fr\"", StringComparison.Ordinal), "sdd.toml : lang = fr");
        Check(toml.Contains("version = \"1.1\"", StringComparison.Ordinal), "sdd.toml : pin doctrine v1.1");

        string doctrine = Read(Path.Combine(dir, "docs", "DOCTRINE.md"));
        Check(doctrine.StartsWith("# Doctrine SDD-Kit v1.1\n", StringComparison.Ordinal), "DOCTRINE FR : en-tête v1.1");
        Check(doctrine.Contains("11. **Séparation des namespaces**", StringComparison.Ordinal)
              && doctrine.Contains("14. **Mémoire volatile**", StringComparison.Ordinal),
              "DOCTRINE FR : règles #11–#14 présentes");
        Check(doctrine.Contains("*Exemple*", StringComparison.Ordinal) && doctrine.Contains("*Anti-pattern*", StringComparison.Ordinal),
              "DOCTRINE FR : exemple + anti-pattern sur les règles nouvelles");

        string state = Read(Path.Combine(dir, "docs", "AGENT_STATE.md"));
        Check(state.Contains("Lis docs/AGENT_STATE.md et continue", StringComparison.Ordinal)
              && state.Contains("## Spécifications en vol", StringComparison.Ordinal), "AGENT_STATE FR complet");

        string backlog = Read(Path.Combine(dir, "docs", "BACKLOG.md"));
        Check(backlog.Contains("Toute idée reportée s'enregistre ici dans le commit qui la pose.", StringComparison.Ordinal),
              "BACKLOG FR : règle anti-oubli littérale");
    }

    private static void Test_Locale_En(string sandbox)
    {
        Console.WriteLine("T41 — --lang en + sdd new suit la locale déclarée du projet");
        string dirEn = FreshProject(sandbox, "locale-en");
        RunCli(dirEn, "init", "--projet", "test-en", "--lang", "en");
        RunCli(dirEn, "new", "DEMO");
        string specEn = Read(Path.Combine(dirEn, "docs", "specs", "SPEC-DEMO.md"));
        Check(specEn.StartsWith("# Specification: DEMO\n", StringComparison.Ordinal), "spec EN : titre anglais");
        Check(specEn.Contains("**Status**: Draft", StringComparison.Ordinal), "spec EN : statut Draft");
        Check(specEn.Contains("**Given**", StringComparison.Ordinal) && specEn.Contains("**Then**", StringComparison.Ordinal),
              "spec EN : quatuor GWT anglais");
        Check(specEn.Contains("## History", StringComparison.Ordinal) && specEn.Contains("## Decisions", StringComparison.Ordinal),
              "spec EN : sections anglaises");
        Check(specEn.Contains("[TO RATIFY]", StringComparison.Ordinal), "spec EN : placeholders [TO RATIFY]");
        Check(Read(Path.Combine(dirEn, "docs", "AGENT_STATE.md")).Contains("— Draft v1.0", StringComparison.Ordinal),
              "AGENT_STATE EN : entrée en vol « Draft »");

        string dirFr = FreshProject(sandbox, "locale-fr-new");
        RunCli(dirFr, "init", "--projet", "test-fr", "--lang", "fr");
        RunCli(dirFr, "new", "DEMO");
        string specFr = Read(Path.Combine(dirFr, "docs", "specs", "SPEC-DEMO.md"));
        Check(specFr.StartsWith("# Spécification : DEMO\n", StringComparison.Ordinal), "spec FR : titre français");
        Check(specFr.Contains("[À RATIFIER]", StringComparison.Ordinal), "spec FR : placeholders [À RATIFIER]");
        Check(Read(Path.Combine(dirFr, "docs", "AGENT_STATE.md")).Contains("— Brouillon v1.0", StringComparison.Ordinal),
              "AGENT_STATE FR : entrée en vol « Brouillon »");
    }

    private static void Test_Lint_Bilingue(string sandbox)
    {
        Console.WriteLine("T42 — lint bilingue : spec EN en projet FR et spec FR en projet EN → 0 erreur");
        const string specEn = "# Specification: EN\n**Version**: 1.0 (Draft)\n**Status**: Draft\n\n"
            + "## History\n- v1.0 (2026-01-01): initial Draft\n\n"
            + "## Functional requirements\n\n### REQ-EN01: thing\n**Given** a\n**When** b\n**Then** c\n\n"
            + "## Phases\n\n| Phase | Content | Visible milestone | Status |\n|---|---|---|---|\n"
            + "| P1 | x | milestone ok | Draft |\n\n"
            + "## Decisions\n\n- **D1** choice — ratified\n";
        const string specFr = "# Spécification : FR\n**Version** : 1.0 (Brouillon)\n**Statut** : Brouillon\n\n"
            + "## Historique\n- v1.0 (2026-01-01) : Brouillon initial\n\n"
            + "## Exigences fonctionnelles\n\n### REQ-FR01 : chose\n**Étant donné** a\n**Quand** b\n**Alors** c\n\n"
            + "## Phases\n\n| Phase | Contenu | Jalon visible | Statut |\n|---|---|---|---|\n"
            + "| P1 | x | jalon ok | Brouillon |\n\n"
            + "## Décisions\n\n- **D1** choix — ratifiée\n";

        string dirFr = FreshProject(sandbox, "cross-fr");
        RunCli(dirFr, "init", "--projet", "cross-fr", "--lang", "fr");
        File.WriteAllText(Path.Combine(dirFr, "docs", "specs", "SPEC-EN.md"), specEn);
        Check(Capture(dirFr, "lint").Contains("0 erreurs", StringComparison.Ordinal),
              "spec EN dans un projet FR : 0 erreur de motif FR");

        string dirEn = FreshProject(sandbox, "cross-en");
        RunCli(dirEn, "init", "--projet", "cross-en", "--lang", "en");
        File.WriteAllText(Path.Combine(dirEn, "docs", "specs", "SPEC-FR.md"), specFr);
        Check(Capture(dirEn, "lint").Contains("0 erreurs", StringComparison.Ordinal),
              "spec FR dans un projet EN : 0 erreur de motif EN");
    }

    private static void Test_Lang_Args(string sandbox)
    {
        Console.WriteLine("T43 — --lang : validation, défaut et persistance par adopt");
        string dirBad = FreshProject(sandbox, "lang-bad");
        Check(RunCli(dirBad, "init", "--projet", "p", "--lang", "de").exit != 0, "langue inconnue → refus");
        Check(RunCli(dirBad, "init", "--projet", "p", "--lang").exit != 0, "--lang sans valeur → refus");
        Check(RunCli(dirBad, "init", "--projet", "p", "--inconnu").exit != 0, "argument inconnu → refus");
        Check(!File.Exists(Path.Combine(dirBad, "sdd.toml")), "aucun artefact créé après refus");

        string dirDef = FreshProject(sandbox, "lang-default");
        RunCli(dirDef, "init", "--projet", "p");
        Check(Read(Path.Combine(dirDef, "sdd.toml")).Contains("lang = \"en\"", StringComparison.Ordinal),
              "défaut documenté : lang = en");

        string dirAdopt = FreshProject(sandbox, "lang-adopt");
        RunCli(dirAdopt, "adopt", "--projet", "p", "--lang", "fr");
        Check(Read(Path.Combine(dirAdopt, "sdd.toml")).Contains("lang = \"fr\"", StringComparison.Ordinal),
              "adopt --lang fr persiste la locale");
        Check(Read(Path.Combine(dirAdopt, "docs", "DOCTRINE.md")).StartsWith("# Doctrine SDD-Kit v1.1", StringComparison.Ordinal),
              "adopt --lang fr génère la doctrine FR");
        Check(RunCli(dirAdopt, "adopt", "--projet", "p", "--lang", "xx").exit != 0, "adopt langue invalide → refus");
    }

    private static void Test_Lint_Regressions(string sandbox)
    {
        Console.WriteLine("T44 — lint régressions : sections absentes (pas de faux positif) + parité fences L006");
        string dir = FreshProject(sandbox, "lint-regressions");
        RunCli(dir, "init", "--projet", "p", "--lang", "fr");

        // 1) Spec sans ## Décisions ni ## Phases : ne doit pas scanner depuis la ligne 0
        File.WriteAllText(Path.Combine(dir, "docs", "specs", "SPEC-SANS-SECTIONS.md"),
            """
            # SPEC-SANS-SECTIONS
            **Version** : 1.0 · **Statut** : Brouillon

            ## Historique
            - v1.0 (01/01/2026) : création

            ## Propos
            - **D1** exemple cité dans le propos sans statut
            | P1 | mention |  | hors tableau phases |
            """);

        // 2) Spec avec deux blocs code séparés par un bloc ASCII : le 2e bloc csharp doit déclencher SDD-L006
        File.WriteAllText(Path.Combine(dir, "docs", "specs", "SPEC-MULTI-FENCE.md"),
            """
            # SPEC-MULTI-FENCE
            **Version** : 1.0 · **Statut** : Brouillon

            ## Historique
            - v1.0 (01/01/2026) : création

            ## Propos
            ```csharp
            var ok = 1;
            ```
            Prose intermédiaire.
            ```
            +--- 77777 ---+
            ```
            ```csharp
            var timeoutMs = 98765;
            ```
            """);

        var (exit, output) = RunCli(dir, "lint");
        Check(exit == 0, "exit 0 (warnings uniquement, 0 erreur)");
        Check(!output.Contains("SDD-L002", StringComparison.Ordinal), "section Décisions absente → pas de faux positif L002");
        Check(!output.Contains("SDD-L005", StringComparison.Ordinal), "section Phases absente → pas de faux positif L005");
        Check(output.Contains("SDD-L006", StringComparison.Ordinal) && output.Contains("98765", StringComparison.Ordinal),
              "SDD-L006 détecte le magic number 98765 dans le 2e bloc code");
        Check(!output.Contains("77777", StringComparison.Ordinal), "bloc non-code ASCII ignoré par L006");
    }

    private static void Test_Adopt_Regressions(string sandbox)
    {
        Console.WriteLine("T45 — adopt régressions : SkipDirs (.git/node_modules/wwwroot/lib) + fausse confirmation tardive");
        string dir = FreshProject(sandbox, "adopt-regressions");

        // Répertoires à ignorer (y compris avant tout fichier valide)
        Directory.CreateDirectory(Path.Combine(dir, ".git"));
        File.WriteAllText(Path.Combine(dir, ".git", "leak.cs"), "// Terminé avec succès\nif (items.Count == 0) { }");
        Directory.CreateDirectory(Path.Combine(dir, "node_modules", "pkg"));
        File.WriteAllText(Path.Combine(dir, "node_modules", "pkg", "index.js"), "console.log('success'); if (a.Length == 0) {}");
        Directory.CreateDirectory(Path.Combine(dir, "wwwroot", "lib"));
        File.WriteAllText(Path.Combine(dir, "wwwroot", "lib", "vendor.js"), "console.log('success'); if (a.Length == 0) {}");

        // Fichier légitime : ligne 1 contient "success" bénin, ligne 6 a la vraie fausse confirmation
        Directory.CreateDirectory(Path.Combine(dir, "src"));
        File.WriteAllText(Path.Combine(dir, "src", "App.cs"),
            """
            // Helper de succès générique (sans compteur nul)
            public class App
            {
                public void Run(int[] items)
                {
                    if (items.Length == 0)
                        Console.WriteLine("Opération terminée avec succès");
                }
            }
            """);

        var (exit, _) = RunCli(dir, "adopt", "--projet", "brownfield", "--lang", "fr");
        string backlog = Read(Path.Combine(dir, "docs", "BACKLOG.md"));
        Check(exit == 0, "adopt exit 0");
        Check(!backlog.Contains(".git/", StringComparison.Ordinal), ".git ignoré même avant le 1er fichier");
        Check(!backlog.Contains("node_modules/", StringComparison.Ordinal), "node_modules ignoré");
        Check(!backlog.Contains("wwwroot/lib/", StringComparison.Ordinal), "wwwroot/lib ignoré");
        Check(backlog.Contains("src/App.cs:7", StringComparison.Ordinal),
              "fausse confirmation détectée malgré un mot 'succès' bénin plus haut");
    }

    private static void Test_Decide_HistoriqueMultiligne(string sandbox)
    {
        Console.WriteLine("T46 — decide : Historique multiligne préservé + garde path traversal ResolvePath");
        string dir = FreshProject(sandbox, "decide-multiline");
        RunCli(dir, "init", "--projet", "p", "--lang", "fr");
        Git.Run(dir, "init", "-b", "main");
        Git.Run(dir, "config", "user.email", "test@sdd.local");
        Git.Run(dir, "config", "user.name", "SDD Test");

        string specPath = Path.Combine(dir, "docs", "specs", "SPEC-MULTI.md");
        File.WriteAllText(specPath,
            """
            # SPEC-MULTI
            **Version** : 1.0 · **Statut** : Brouillon

            ## Historique
            - v1.0 (01/01/2026) : création initiale avec une description longue
              qui se poursuit sur une deuxième ligne

            ## Décisions
            - **D1** Choix architecture — `[À RATIFIER]`
            """);
        Git.Run(dir, "add", ".");
        Git.Run(dir, "commit", "-m", "init");

        var (exit, _) = RunCli(dir, "decide", "SPEC-MULTI", "D1", "Option A retenue", "--ratifiee");
        string[] lines = File.ReadAllLines(specPath);
        int idxV10 = Array.FindIndex(lines, l => l.StartsWith("- v1.0", StringComparison.Ordinal));
        int idxCont = Array.FindIndex(lines, l => l.Contains("deuxième ligne", StringComparison.Ordinal));
        int idxV11 = Array.FindIndex(lines, l => l.StartsWith("- v1.1", StringComparison.Ordinal));

        Check(exit == 0, "decide exit 0");
        Check(idxV10 >= 0 && idxCont == idxV10 + 1, "la ligne de continuation de v1.0 reste collée à v1.0");
        Check(idxV11 == idxCont + 1, "v1.1 est insérée après la continuation de v1.0");
        Check(SpecModel.ResolvePath(dir, "../../etc/passwd") is null, "ResolvePath rejette le path traversal");
    }

    private static void Test_Locale_Es(string sandbox)
    {
        Console.WriteLine("T47 — --lang es : artefacts ES complets, lint trilingue et garde L008");
        string dir = FreshProject(sandbox, "locale-es");
        var (exitInit, _) = RunCli(dir, "init", "--projet", "mi-app", "--lang", "es");
        Check(exitInit == 0, "init --lang es exit 0");
        Check(Read(Path.Combine(dir, "sdd.toml")).Contains("lang = \"es\"", StringComparison.Ordinal), "sdd.toml : lang = es");
        Check(Read(Path.Combine(dir, "docs", "DOCTRINE.md")).StartsWith("# Doctrina SDD-Kit v1.1", StringComparison.Ordinal), "DOCTRINE ES");
        Check(Read(Path.Combine(dir, "docs", "BACKLOG.md")).Contains("## Entradas", StringComparison.Ordinal), "BACKLOG ES");

        var (exitNew, _) = RunCli(dir, "new", "FACTURACION");
        Check(exitNew == 0, "new FACTURACION exit 0");
        string spec = Read(Path.Combine(dir, "docs", "specs", "SPEC-FACTURACION.md"));
        Check(spec.Contains("**Dado**", StringComparison.Ordinal) && spec.Contains("**Cuando**", StringComparison.Ordinal)
              && spec.Contains("**Entonces**", StringComparison.Ordinal), "spec ES : quatuor GWT espagnol");
        Check(spec.Contains("## Historial", StringComparison.Ordinal) && spec.Contains("## Decisiones", StringComparison.Ordinal),
              "spec ES : sections espagnoles");

        var (exitLint, lintOut) = RunLint(dir);
        Check(exitLint == 0 && lintOut.Contains("0 erreurs", StringComparison.Ordinal), "lint sur projet ES : 0 erreur");
        Check(!lintOut.Contains("SDD-L008", StringComparison.Ordinal), "artefacts ES générés sans faux positif L008");

        // En espagnol, les mots espagnols (hallazgo/pospuesta) sont légitimes ; seul "owner" déclenche L008
        Check(Lint.BlacklistFor("es").Count == 1 && Lint.BlacklistFor("es")[0] == "owner",
              "BlacklistFor(es) ne signale que l'anglicisme 'owner'");

        string dirAdopt = FreshProject(sandbox, "adopt-es");
        Check(RunCli(dirAdopt, "adopt", "--projet", "legacy", "--lang", "es").exit == 0, "adopt --lang es exit 0");
        Check(Read(Path.Combine(dirAdopt, "sdd.toml")).Contains("lang = \"es\"", StringComparison.Ordinal), "adopt persiste lang = es");
    }

    private static void Test_Agile_Init_And_Epic(string sandbox)
    {
        Console.WriteLine("T48 — mode agile : init --mode agile, épiques avec UCs, adopt --mode agile");
        string dirBad = FreshProject(sandbox, "agile-bad");
        Check(RunCli(dirBad, "init", "--projet", "p", "--mode", "waterfall").exit != 0, "mode inconnu → refus");
        Check(!File.Exists(Path.Combine(dirBad, "sdd.toml")), "aucun fichier créé après mode invalide");

        string dir = FreshProject(sandbox, "agile-init");
        var (exit, _) = RunCli(dir, "init", "--projet", "app-agile", "--lang", "es", "--mode", "agile");
        Check(exit == 0, "init --mode agile --lang es exit 0");
        Check(Read(Path.Combine(dir, "sdd.toml")).Contains("mode = \"agile\"", StringComparison.Ordinal), "sdd.toml persiste mode = agile");
        Check(Directory.Exists(Path.Combine(dir, "docs", "epics")), "docs/epics/ créé");
        Check(File.Exists(Path.Combine(dir, "docs", "SPRINT.md")), "docs/SPRINT.md créé");

        var (exitNew, _) = RunCli(dir, "new", "AUTH");
        Check(exitNew == 0, "sdd new AUTH en mode agile exit 0");
        string epicPath = Path.Combine(dir, "docs", "epics", "EPIC-AUTH.md");
        Check(File.Exists(epicPath), "docs/epics/EPIC-AUTH.md créé (au lieu de SPEC-)");
        string epic = Read(epicPath);
        Check(epic.Contains("### UC-AUTH01:", StringComparison.Ordinal) && epic.Contains("**Dado**", StringComparison.Ordinal),
              "épique contient un cas d'usage UC-AUTH01 avec GWT ES");

        string dirAdopt = FreshProject(sandbox, "agile-adopt");
        Check(RunCli(dirAdopt, "adopt", "--projet", "brown-agile", "--lang", "en", "--mode", "agile").exit == 0,
              "adopt --mode agile exit 0");
        Check(Directory.Exists(Path.Combine(dirAdopt, "docs", "epics")) && File.Exists(Path.Combine(dirAdopt, "docs", "SPRINT.md")),
              "adopt agile crée docs/epics/ et docs/SPRINT.md");
    }

    private static void Test_Agile_Backlog_Sprint_Tasks(string sandbox)
    {
        Console.WriteLine("T49 — mode agile : cycle backlog → sprint start → task add/done → sprint close + archive");
        string dir = FreshProject(sandbox, "agile-flow");
        RunCli(dir, "init", "--projet", "flow", "--lang", "es", "--mode", "agile");
        RunCli(dir, "new", "AUTH");

        // 1) Backlog add
        var (b1, _) = RunCli(dir, "backlog", "add", "Soporte login OAuth", "--prio", "P1", "--origin", "producto");
        var (b2, _) = RunCli(dir, "backlog", "add", "Exportar CSV", "--prio", "P2");
        string backlog = Read(Path.Combine(dir, "docs", "BACKLOG.md"));
        Check(b1 == 0 && b2 == 0, "sdd backlog add exit 0");
        Check(backlog.Contains("**BKL-001** [P1]", StringComparison.Ordinal) && backlog.Contains("**BKL-002** [P2]", StringComparison.Ordinal),
              "entrées BKL-001 et BKL-002 numérotées séquentiellement");

        // 2) Tâche sans sprint actif → refus
        Check(RunCli(dir, "task", "add", "UC-AUTH01", "Endpoint login", "--verify", "dotnet test").exit != 0,
              "task add sans sprint actif → refus");

        // 3) Sprint start S-01 + refus double start
        Check(RunCli(dir, "sprint", "start", "Entregar login básico").exit == 0, "sprint start S-01 exit 0");
        Check(RunCli(dir, "sprint", "start", "Otro sprint").exit != 0, "double sprint start refusé");

        // 4) Task add : UC valide, chore valide, UC inconnu refusé, sans --verify refusé
        Check(RunCli(dir, "task", "add", "UC-AUTH01", "Endpoint POST /login", "--verify", "echo login-ok").exit == 0,
              "task add T-01 liée à UC-AUTH01 exit 0");
        Check(RunCli(dir, "task", "add", "chore", "Limitar intentos", "--verify", "echo rate-ok").exit == 0,
              "task add T-02 tag chore exit 0");
        Check(RunCli(dir, "task", "add", "UC-INEXISTANT99", "Fantôme", "--verify", "echo ok").exit != 0,
              "task add sur UC inexistant → refus");
        Check(RunCli(dir, "task", "add", "bug", "Sans verify").exit != 0, "task add sans --verify → refus");

        // 5) Close refusé tant qu'il reste des tâches ouvertes (task done exécute vraiment verify:)
        Check(RunCli(dir, "task", "done", "T-01").exit == 0, "task done T-01 exit 0 (verify réel passé)");
        Check(RunCli(dir, "sprint", "close").exit != 0, "sprint close refusé avec tâche T-02 ouverte (honnêteté)");
        Check(RunCli(dir, "task", "done", "T-02").exit == 0, "task done T-02 exit 0 (verify réel passé)");
        Check(RunCli(dir, "sprint", "close").exit == 0, "sprint close exit 0 une fois toutes tâches terminées");

        string archive = Read(Path.Combine(dir, "docs", "SPRINTS-ARCHIVE.md"));
        Check(archive.Contains("## S-01 — Entregar login básico", StringComparison.Ordinal)
              && archive.Contains("2/2 tâches terminées", StringComparison.Ordinal),
              "S-01 archivé dans docs/SPRINTS-ARCHIVE.md");

        // 6) Sprint suivant = S-02 + close --force autorisé
        Check(RunCli(dir, "sprint", "start", "Segunda iteración").exit == 0, "sprint start S-02 exit 0");
        Check(Read(Path.Combine(dir, "docs", "SPRINT.md")).Contains("**ID**: S-02", StringComparison.Ordinal), "numérotation séquentielle S-02");
        RunCli(dir, "task", "add", "bug", "Fix pendiente", "--verify", "dotnet test");
        Check(RunCli(dir, "sprint", "close", "--force").exit == 0, "sprint close --force autorisé avec tâche ouverte");
        Check(Read(Path.Combine(dir, "docs", "SPRINTS-ARCHIVE.md")).Contains("S-02", StringComparison.Ordinal), "S-02 archivé");
    }

    private static void Test_Agile_Lint_Status_Brief(string sandbox)
    {
        Console.WriteLine("T50 — mode agile : lint (SDD-A001..A004), status ASCII honnête et agent-brief ciblé");
        string dir = FreshProject(sandbox, "agile-lint");
        RunCli(dir, "init", "--projet", "shop", "--lang", "en", "--mode", "agile");
        RunCli(dir, "new", "CHECKOUT");

        // Projet propre juste initialisé : 0 erreur
        var (exitClean, outClean) = RunLint(dir);
        Check(exitClean == 0 && outClean.Contains("0 erreurs", StringComparison.Ordinal), "projet agile propre : 0 erreur");

        // Sprint vide → status honnête : 0 % (jamais 100 %) — labels EN car --lang en
        RunCli(dir, "sprint", "start", "Checkout MVP");
        string statusEmpty = Capture(dir, "status");
        Check(statusEmpty.Contains("agile · v1.1", StringComparison.Ordinal)
              && statusEmpty.Contains("EPICS", StringComparison.Ordinal)
              && statusEmpty.Contains("USE CASES", StringComparison.Ordinal)
              && statusEmpty.Contains("0 %", StringComparison.Ordinal),
              "status agile EN affiche EPICS/USE CASES et 0 % sur sprint sans tâches");

        // Ajout 2 tâches, 1 terminée → 50 % + agent-brief ciblé
        RunCli(dir, "task", "add", "UC-CHECKOUT01", "Compute totals", "--verify", "echo totals-ok");
        RunCli(dir, "task", "add", "tech", "Add metrics", "--verify", "echo metrics-ok");
        RunCli(dir, "task", "done", "T-01");
        string statusHalf = Capture(dir, "status");
        Check(statusHalf.Contains("50 %", StringComparison.Ordinal), "status agile affiche 50 % (1/2 tâches)");

        var (exitBrief, briefOut) = RunCli(dir, "agent-brief", "EPIC-CHECKOUT", "T-01", "--for", "dev-agent");
        Check(exitBrief == 0, "agent-brief agile exit 0");
        Check(briefOut.Contains("T-01", StringComparison.Ordinal)
              && briefOut.Contains("echo totals-ok", StringComparison.Ordinal)
              && briefOut.Contains("UC-CHECKOUT01", StringComparison.Ordinal),
              "agent-brief agile inclut tâche T-01, commande verify et UC-CHECKOUT01");

        // Injecter volontairement les 4 erreurs SDD-A001..A004
        File.WriteAllText(Path.Combine(dir, "docs", "epics", "EPIC-BROKEN.md"),
            """
            # Epic: BROKEN
            **Version**: 1.0
            **Status**: Closed
            **Created**: 2026-11-29

            ## Goal
            See EPIC-GHOST for details.

            ## Use cases

            ### UC-BROKEN01: Missing then
            **Given** a user
            **When** clicking pay

            ## Decisions
            - **D1** Payment provider — [TO RATIFY]
            """);
        File.AppendAllText(Path.Combine(dir, "docs", "SPRINT.md"),
            "- [ ] **T-03** [UC-MISSING99] Bad task | verify: \n");

        var (exitErr, outErr) = RunLint(dir);
        Check(exitErr == 1, "lint agile détecte les erreurs (exit 1)");
        Check(outErr.Contains("SDD-A001", StringComparison.Ordinal), "SDD-A001 détecte UC sans GWT");
        Check(outErr.Contains("SDD-A002", StringComparison.Ordinal), "SDD-A002 détecte tâche sans verify / UC introuvable");
        Check(outErr.Contains("SDD-A003", StringComparison.Ordinal), "SDD-A003 détecte épique close avec décision non ratifiée");
        Check(outErr.Contains("SDD-A004", StringComparison.Ordinal), "SDD-A004 détecte référence EPIC-GHOST fantôme");
    }

    private static void Test_Dashboard_Trilingue(string sandbox)
    {
        Console.WriteLine("T51 — dashboard ASCII localisé (FR/EN/ES) en modes classic et agile (largeur 64 exacte)");
        foreach (var (lang, expectedClassic, expectedAgile) in new[]
        {
            ("fr", "TÂCHES BORNÉES", "ÉPIQUES"),
            ("en", "BOUNDED TASKS", "EPICS"),
            ("es", "TAREAS ACOTADAS", "ÉPICAS"),
        })
        {
            string dirC = FreshProject(sandbox, $"dash-classic-{lang}");
            RunCli(dirC, "init", "--projet", "demo", "--lang", lang);
            string[] linesC = Capture(dirC, "status").Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
            Check(linesC.All(l => l.Length == 64), $"classic ({lang}) : toutes les lignes à 64 caractères");
            Check(linesC.Any(l => l.Contains(expectedClassic, StringComparison.Ordinal)),
                  $"classic ({lang}) : contient « {expectedClassic} »");

            string dirA = FreshProject(sandbox, $"dash-agile-{lang}");
            RunCli(dirA, "init", "--projet", "demo", "--lang", lang, "--mode", "agile");
            string[] linesA = Capture(dirA, "status").Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
            Check(linesA.All(l => l.Length == 64), $"agile ({lang}) : toutes les lignes à 64 caractères");
            Check(linesA.Any(l => l.Contains(expectedAgile, StringComparison.Ordinal)),
                  $"agile ({lang}) : contient « {expectedAgile} »");
        }
    }

    private static void Test_Task_ExecutableVerify(string sandbox)
    {
        Console.WriteLine("T52 — vérification exécutable réelle : task verify + task done bloqué sur échec");
        string dir = FreshProject(sandbox, "exec-verify");
        RunCli(dir, "init", "--name", "verify-app", "--lang", "es", "--mode", "agile");
        RunCli(dir, "new", "CORE");
        RunCli(dir, "sprint", "start", "Verificar ejecución real");

        RunCli(dir, "task", "add", "UC-CORE01", "Tarea que falla", "--verify", "exit 1");
        RunCli(dir, "task", "add", "UC-CORE01", "Tarea que pasa", "--verify", "echo verified-ok");

        Check(RunCli(dir, "task", "verify", "T-01").exit != 0, "task verify T-01 échoue (exit ≠ 0)");
        var (failExit, failOut) = RunCli(dir, "task", "done", "T-01");
        Check(failExit != 0 && failOut.Contains("reste OUVERTE", StringComparison.Ordinal),
              "task done T-01 BLOQUÉ quand verify échoue");
        Check(Read(Path.Combine(dir, "docs", "SPRINT.md")).Contains("- [ ] **T-01**", StringComparison.Ordinal),
              "T-01 reste bien [ ] dans docs/SPRINT.md");

        Check(RunCli(dir, "task", "verify", "T-02").exit == 0, "task verify T-02 réussit (exit 0)");
        var (okExit, _) = RunCli(dir, "task", "done", "T-02");
        Check(okExit == 0, "task done T-02 réussit après verify OK");
        string sprintDoc = Read(Path.Combine(dir, "docs", "SPRINT.md"));
        Check(sprintDoc.Contains("- [x] **T-02**", StringComparison.Ordinal)
              && sprintDoc.Contains("<!-- verified:", StringComparison.Ordinal),
              "T-02 marquée [x] avec preuve datée <!-- verified: ... -->");
        Check(RunLint(dir).exit == 0, "lint agile reste vert après marqueur <!-- verified -->");

        Check(RunCli(dir, "task", "done", "T-01", "--no-verify").exit == 0,
              "task done --no-verify autorise le contournement explicite");
    }

    private static void Test_Next_BacklogFlow_Json(string sandbox)
    {
        Console.WriteLine("T53 — sdd next, backlog list/done/promote et sorties --json (agile & classic)");
        string dir = FreshProject(sandbox, "next-json");
        RunCli(dir, "init", "-n", "flow-json", "--lang", "es", "--mode", "agile");
        RunCli(dir, "new", "AUTH");
        RunCli(dir, "backlog", "add", "Primera idea", "--prio", "P1");
        RunCli(dir, "backlog", "add", "Reportes mensuales", "--prio", "P2");

        var (blExit, blJson) = RunCli(dir, "backlog", "list", "--open", "--json");
        Check(blExit == 0 && blJson.Contains("\"count\":2", StringComparison.Ordinal) && blJson.Contains("BKL-001", StringComparison.Ordinal),
              "backlog list --open --json retourne les 2 entrées");
        Check(RunCli(dir, "backlog", "done", "BKL-001").exit == 0, "backlog done BKL-001 exit 0");
        Check(RunCli(dir, "backlog", "promote", "BKL-002", "--epic", "REPORTES").exit == 0, "backlog promote BKL-002 → EPIC-REPORTES");
        Check(File.Exists(Path.Combine(dir, "docs", "epics", "EPIC-REPORTES.md"))
              && Read(Path.Combine(dir, "docs", "epics", "EPIC-REPORTES.md")).Contains("Reportes mensuales", StringComparison.Ordinal),
              "EPIC-REPORTES.md créée avec l'objectif issu de BKL-002");

        RunCli(dir, "sprint", "start", "Sprint JSON");
        RunCli(dir, "task", "add", "UC-AUTH01", "Implementar login", "--verify", "echo ok");

        var (nextExit, nextJson) = RunCli(dir, "next", "--json");
        Check(nextExit == 0 && nextJson.Contains("\"hasNext\":true", StringComparison.Ordinal)
              && nextJson.Contains("\"id\":\"T-01\"", StringComparison.Ordinal)
              && nextJson.Contains("\"epic\":\"EPIC-AUTH\"", StringComparison.Ordinal),
              "sdd next --json retourne T-01, UC-AUTH01 et EPIC-AUTH");

        var (stExit, stJson) = RunCli(dir, "status", "--json");
        Check(stExit == 0 && stJson.Contains("\"mode\":\"agile\"", StringComparison.Ordinal)
              && stJson.Contains("\"tasksOpen\":1", StringComparison.Ordinal),
              "sdd status --json valide en mode agile");

        var (lnExit, lnJson) = RunCli(dir, "lint", "--json");
        Check(lnExit == 0 && lnJson.Contains("\"errors\":0", StringComparison.Ordinal),
              "sdd lint --json valide en mode agile");

        // Mode classic --json également
        string dirC = FreshProject(sandbox, "classic-json");
        RunCli(dirC, "init", "--name", "classic-j", "--lang", "en");
        Check(RunCli(dirC, "status", "--json").stdout.Contains("\"mode\":\"classic\"", StringComparison.Ordinal),
              "sdd status --json valide en mode classic");
        Check(RunCli(dirC, "lint", "--json").stdout.Contains("\"mode\":\"classic\"", StringComparison.Ordinal),
              "sdd lint --json valide en mode classic");
    }

    private static void Test_Harness_And_Ergonomics(string sandbox)
    {
        Console.WriteLine("T54 — sdd harness (agents/claude/cursor/copilot/all), -y et alias multilingues");
        string dir = FreshProject(sandbox, "mi-repo-auto");
        var (initExit, _) = RunCli(dir, "init", "-y", "--lang", "es", "--mode", "agile", "--harness", "all");
        Check(initExit == 0, "init -y --harness all exit 0");
        Check(Read(Path.Combine(dir, "sdd.toml")).Contains("nom = \"mi-repo-auto\"", StringComparison.Ordinal),
              "-y déduit le nom du projet depuis le répertoire courant");
        Check(File.Exists(Path.Combine(dir, "AGENTS.md"))
              && File.Exists(Path.Combine(dir, "CLAUDE.md"))
              && File.Exists(Path.Combine(dir, ".cursor", "rules", "sdd.mdc"))
              && File.Exists(Path.Combine(dir, ".github", "copilot-instructions.md")),
              "--harness all génère les 4 fichiers d'intégration IA");
        Check(Read(Path.Combine(dir, "AGENTS.md")).Contains("sdd task done", StringComparison.Ordinal)
              && Read(Path.Combine(dir, "AGENTS.md")).Contains("sdd mcp", StringComparison.Ordinal),
              "AGENTS.md généré en espagnol cite sdd task done et sdd mcp");

        // Ne jamais écraser sans --force
        File.WriteAllText(Path.Combine(dir, "AGENTS.md"), "# Custom");
        RunCli(dir, "harness", "agents");
        Check(Read(Path.Combine(dir, "AGENTS.md")) == "# Custom", "sdd harness n'écrase pas sans --force");
        RunCli(dir, "harness", "agents", "--force");
        Check(Read(Path.Combine(dir, "AGENTS.md")).Contains("SDD-Kit", StringComparison.Ordinal),
              "sdd harness --force régénère le fichier");

        // Help localisé selon sdd.toml (ES)
        string helpEs = Capture(dir, "help");
        Check(helpEs.Contains("Uso:", StringComparison.Ordinal) && helpEs.Contains("sdd mcp", StringComparison.Ordinal),
              "sdd help suit la locale du projet (ES)");
    }

    private static void Test_Mcp_Server_JsonRpc(string sandbox)
    {
        Console.WriteLine("T55 — serveur MCP stdio intégré (JSON-RPC 2.0 : initialize, tools/list, tools/call)");
        string dir = FreshProject(sandbox, "mcp-srv");
        RunCli(dir, "init", "-n", "mcp-app", "--lang", "en", "--mode", "agile");
        RunCli(dir, "new", "API");
        RunCli(dir, "sprint", "start", "Ship API");
        RunCli(dir, "task", "add", "UC-API01", "Health endpoint", "--verify", "echo health-ok");
        RunCli(dir, "task", "add", "bug", "Failing task", "--verify", "exit 1");

        string requests = string.Join("\n", new[]
        {
            """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{}}""",
            """{"jsonrpc":"2.0","method":"notifications/initialized"}""",
            """{"jsonrpc":"2.0","id":2,"method":"tools/list"}""",
            """{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"sdd_next","arguments":{}}}""",
            """{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"sdd_backlog_add","arguments":{"description":"Add OpenAPI","prio":"P1"}}}""",
            """{"jsonrpc":"2.0","id":5,"method":"tools/call","params":{"name":"sdd_task_done","arguments":{"task_id":"T-02"}}}""",
            """{"jsonrpc":"2.0","id":6,"method":"tools/call","params":{"name":"sdd_task_done","arguments":{"task_id":"T-01"}}}""",
        });

        var output = new StringWriter();
        int exit = McpServer.Run(dir, new StringReader(requests), output);
        string[] lines = output.ToString().Replace("\r\n", "\n").Trim().Split('\n');

        Check(exit == 0, "McpServer.Run exit 0");
        Check(lines.Length == 6, $"6 réponses pour 6 requêtes (notification ignorée) — reçu {lines.Length}");
        Check(lines[0].Contains("\"protocolVersion\":\"2024-11-05\"", StringComparison.Ordinal)
              && lines[0].Contains("\"name\":\"sdd-kit\"", StringComparison.Ordinal),
              "initialize retourne protocolVersion et serverInfo sdd-kit");
        Check(lines[1].Contains("\"sdd_status\"", StringComparison.Ordinal)
              && lines[1].Contains("\"sdd_task_done\"", StringComparison.Ordinal),
              "tools/list expose les 6 outils SDD");
        Check(lines[2].Contains("T-01", StringComparison.Ordinal) && lines[2].Contains("\"isError\":false", StringComparison.Ordinal),
              "sdd_next retourne T-01");
        Check(lines[3].Contains("BKL-001", StringComparison.Ordinal) && lines[3].Contains("\"isError\":false", StringComparison.Ordinal),
              "sdd_backlog_add ajoute BKL-001");
        Check(lines[4].Contains("\"isError\":true", StringComparison.Ordinal),
              "sdd_task_done T-02 retourne isError:true car verify échoue");
        Check(lines[5].Contains("\"isError\":false", StringComparison.Ordinal)
              && Read(Path.Combine(dir, "docs", "SPRINT.md")).Contains("- [x] **T-01**", StringComparison.Ordinal),
              "sdd_task_done T-01 passe verify et marque T-01 [x]");
    }

    /// <summary>Lance un exécutable externe et capture stdout+stderr (l'exemple est un script bash).</summary>
    private static (int exit, string output) RunProcess(string file, string workDir, params string[] args)
    {
        var psi = new System.Diagnostics.ProcessStartInfo(file)
        {
            WorkingDirectory = workDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (string a in args)
        {
            psi.ArgumentList.Add(a);
        }

        psi.Environment["DOTNET_NOLOGO"] = "1";
        psi.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";

        using var proc = System.Diagnostics.Process.Start(psi)!;
        string stdout = proc.StandardOutput.ReadToEnd();
        string stderr = proc.StandardError.ReadToEnd();
        proc.WaitForExit();
        return (proc.ExitCode, stdout + stderr);
    }

    private static string[] Sample(string resource)
    {
        using Stream s = typeof(Tests).Assembly.GetManifestResourceStream(
            typeof(Tests).Assembly.GetManifestResourceNames().First(n => n.EndsWith(resource, StringComparison.Ordinal)))!;
        using var reader = new StreamReader(s);
        return reader.ReadToEnd().Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
    }
}
