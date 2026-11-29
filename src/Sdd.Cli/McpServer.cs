using System.Text;
using System.Text.Json;

namespace Sdd;

/// <summary>
/// Serveur MCP (Model Context Protocol) JSON-RPC 2.0 sur stdio, zéro dépendance NuGet,
/// compatible NativeAOT (Utf8JsonWriter + JsonDocument).
/// Permet à VS Code, Claude Code, Cursor, Antigravity ou Hermes d'appeler `sdd` directement.
/// </summary>
public static class McpServer
{
    private const string ProtocolVersion = "2024-11-05";

    public static int Run(string root, TextReader? input = null, TextWriter? output = null)
    {
        input ??= Console.In;
        output ??= Console.Out;

        string? line;
        while ((line = input.ReadLine()) is not null)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            string? response = HandleMessage(root, line);
            if (response is not null)
            {
                output.WriteLine(response);
                output.Flush();
            }
        }

        return 0;
    }

    internal static string? HandleMessage(string root, string rawJson)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(rawJson);
        }
        catch (JsonException ex)
        {
            return BuildError(null, -32700, $"Parse error: {ex.Message}");
        }

        using (doc)
        {
            JsonElement rootEl = doc.RootElement;
            bool hasId = rootEl.TryGetProperty("id", out JsonElement idEl);
            string? method = rootEl.TryGetProperty("method", out JsonElement mEl) ? mEl.GetString() : null;

            // Notifications (sans id) : aucune réponse JSON-RPC ne doit être émise
            if (!hasId)
            {
                return null;
            }

            return method switch
            {
                "initialize" => BuildInitialize(idEl),
                "ping" => BuildEmptyResult(idEl),
                "tools/list" => BuildToolsList(idEl),
                "tools/call" => HandleToolCall(root, idEl, rootEl),
                _ => BuildError(idEl, -32601, $"Method not found: {method}"),
            };
        }
    }

    private static string BuildInitialize(JsonElement id)
    {
        string version = typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "1.3.0";
        return WriteJson(w =>
        {
            w.WriteStartObject();
            w.WriteString("jsonrpc", "2.0");
            WriteId(w, id);
            w.WritePropertyName("result");
            w.WriteStartObject();
            w.WriteString("protocolVersion", ProtocolVersion);
            w.WritePropertyName("capabilities");
            w.WriteStartObject();
            w.WritePropertyName("tools");
            w.WriteStartObject();
            w.WriteEndObject();
            w.WriteEndObject();
            w.WritePropertyName("serverInfo");
            w.WriteStartObject();
            w.WriteString("name", "sdd-kit");
            w.WriteString("version", version);
            w.WriteEndObject();
            w.WriteEndObject();
            w.WriteEndObject();
        });
    }

    private static string BuildEmptyResult(JsonElement id) =>
        WriteJson(w =>
        {
            w.WriteStartObject();
            w.WriteString("jsonrpc", "2.0");
            WriteId(w, id);
            w.WritePropertyName("result");
            w.WriteStartObject();
            w.WriteEndObject();
            w.WriteEndObject();
        });

    private static string BuildToolsList(JsonElement id) =>
        WriteJson(w =>
        {
            w.WriteStartObject();
            w.WriteString("jsonrpc", "2.0");
            WriteId(w, id);
            w.WritePropertyName("result");
            w.WriteStartObject();
            w.WritePropertyName("tools");
            w.WriteStartArray();

            WriteToolDef(w, "sdd_status", "Return project status dashboard as structured JSON (classic or agile mode).",
                Array.Empty<(string, string, bool)>());
            WriteToolDef(w, "sdd_lint", "Run SDD rules referee and return structured JSON findings and exit code.",
                Array.Empty<(string, string, bool)>());
            WriteToolDef(w, "sdd_next", "Return the next open sprint task, linked use case, epic, and verify command as JSON.",
                Array.Empty<(string, string, bool)>());
            WriteToolDef(w, "sdd_brief", "Generate a focused agent brief for a spec/epic and target phase/task/UC.",
                new[] { ("target", "Spec or Epic name (e.g. EPIC-AUTH or SPEC-APP)", true), ("item", "Phase, task ID, or UC ID (e.g. T-01, UC-AUTH01, P1)", true), ("agent", "Agent name", false) });
            WriteToolDef(w, "sdd_backlog_add", "Append a prioritized item to docs/BACKLOG.md.",
                new[] { ("description", "Item description", true), ("prio", "Priority: P1, P2, or P3", false), ("origin", "Origin tag", false) });
            WriteToolDef(w, "sdd_task_done", "Execute the task's verify command and mark it completed only if verification succeeds.",
                new[] { ("task_id", "Sprint task ID (e.g. T-01)", true), ("no_verify", "Set 'true' only to skip running the verify command", false) });

            w.WriteEndArray();
            w.WriteEndObject();
            w.WriteEndObject();
        });

    private static void WriteToolDef(Utf8JsonWriter w, string name, string desc, (string Name, string Desc, bool Req)[] props)
    {
        w.WriteStartObject();
        w.WriteString("name", name);
        w.WriteString("description", desc);
        w.WritePropertyName("inputSchema");
        w.WriteStartObject();
        w.WriteString("type", "object");
        w.WritePropertyName("properties");
        w.WriteStartObject();
        foreach (var p in props)
        {
            w.WritePropertyName(p.Name);
            w.WriteStartObject();
            w.WriteString("type", "string");
            w.WriteString("description", p.Desc);
            w.WriteEndObject();
        }

        w.WriteEndObject();
        var reqs = props.Where(p => p.Req).ToList();
        if (reqs.Count > 0)
        {
            w.WritePropertyName("required");
            w.WriteStartArray();
            foreach (var r in reqs) w.WriteStringValue(r.Name);
            w.WriteEndArray();
        }

        w.WriteEndObject();
        w.WriteEndObject();
    }

    private static string HandleToolCall(string root, JsonElement id, JsonElement req)
    {
        if (!req.TryGetProperty("params", out JsonElement pEl)
            || !pEl.TryGetProperty("name", out JsonElement nameEl))
        {
            return BuildError(id, -32602, "Invalid params: missing tool name");
        }

        string tool = nameEl.GetString() ?? "";
        JsonElement args = pEl.TryGetProperty("arguments", out JsonElement aEl) && aEl.ValueKind == JsonValueKind.Object
            ? aEl
            : default;

        string GetArg(string key, string def = "") =>
            args.ValueKind == JsonValueKind.Object
            && args.TryGetProperty(key, out JsonElement v)
            && v.ValueKind == JsonValueKind.String
                ? v.GetString() ?? def
                : def;

        var buf = new StringWriter();
        int exit;
        switch (tool)
        {
            case "sdd_status":
                exit = Status.Run(root, buf, json: true);
                break;
            case "sdd_lint":
                exit = Lint.Run(root, buf, ci: false, json: true);
                break;
            case "sdd_next":
                exit = Agile.NextRun(root, new[] { "--json" }, buf);
                break;
            case "sdd_brief":
            {
                string target = GetArg("target");
                string item = GetArg("item");
                string agent = GetArg("agent", "mcp-agent");
                exit = Brief.Run(root, new[] { target, item, "--pour", agent }, buf);
                break;
            }
            case "sdd_backlog_add":
            {
                string desc = GetArg("description");
                string prio = GetArg("prio", "P2");
                string origin = GetArg("origin", "mcp");
                exit = Agile.BacklogRun(root, new[] { "add", desc, "--prio", prio, "--origin", origin }, buf);
                break;
            }
            case "sdd_task_done":
            {
                string taskId = GetArg("task_id");
                bool skip = string.Equals(GetArg("no_verify"), "true", StringComparison.OrdinalIgnoreCase);
                string[] tArgs = skip ? new[] { "done", taskId, "--no-verify" } : new[] { "done", taskId };
                exit = Agile.TaskRun(root, tArgs, buf);
                break;
            }
            default:
                return BuildError(id, -32602, $"Unknown tool: {tool}");
        }

        return WriteJson(w =>
        {
            w.WriteStartObject();
            w.WriteString("jsonrpc", "2.0");
            WriteId(w, id);
            w.WritePropertyName("result");
            w.WriteStartObject();
            w.WritePropertyName("content");
            w.WriteStartArray();
            w.WriteStartObject();
            w.WriteString("type", "text");
            w.WriteString("text", buf.ToString().TrimEnd());
            w.WriteEndObject();
            w.WriteEndArray();
            w.WriteBoolean("isError", exit != 0);
            w.WriteEndObject();
            w.WriteEndObject();
        });
    }

    private static string BuildError(JsonElement? id, int code, string message) =>
        WriteJson(w =>
        {
            w.WriteStartObject();
            w.WriteString("jsonrpc", "2.0");
            if (id is not null) WriteId(w, id.Value);
            else w.WriteNull("id");
            w.WritePropertyName("error");
            w.WriteStartObject();
            w.WriteNumber("code", code);
            w.WriteString("message", message);
            w.WriteEndObject();
            w.WriteEndObject();
        });

    private static void WriteId(Utf8JsonWriter w, JsonElement id)
    {
        w.WritePropertyName("id");
        id.WriteTo(w);
    }

    private static string WriteJson(Action<Utf8JsonWriter> write)
    {
        using var ms = new MemoryStream();
        using (var writer = new Utf8JsonWriter(ms))
        {
            write(writer);
        }

        return Encoding.UTF8.GetString(ms.ToArray());
    }
}
