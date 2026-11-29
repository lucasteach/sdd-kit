# Manual de usuario — SDD-Kit

![Infografía SDD-Kit v1.3 (ES)](assets/infographic-es.jpg)

> **Intención verificable en Git, sin burocracia innecesaria.**
> SDD-Kit convierte la disciplina de desarrollo con humanos y agentes IA en infraestructura verificable por CLI y CI, con **cero dependencias NuGet** y soporte en **español (`es`), inglés (`en`) y francés (`fr`)**.

---

## 1. Dos modos de trabajo: elige el que encaja con tu proyecto

SDD-Kit soporta **dos modos** configurables en `sdd.toml` (`[projet] mode`):

| Característica | Modo **Ágil** (`--mode agile`) | Modo **Clásico** (`--mode classic`, defecto) |
|---|---|---|
| **Ideal para** | Equipos y proyectos iterativos con cambios frecuentes | Sistemas regulados, specs formales y contratos cerrados |
| **Unidad principal** | **Épica** ligera (`docs/epics/EPIC-*.md`) con **Casos de Uso** (`UC-*`) dentro | **Especificación** completa (`docs/specs/SPEC-*.md`) con `REQ-*` y fases `P1..Pn` |
| **Ejecución diaria** | **Backlog** (`docs/BACKLOG.md`) + **Sprint activo** (`docs/SPRINT.md`) + **Tareas** (`T-XX`) | Fases en `SPEC-*.md` + `docs/AGENT_STATE.md` |
| **Reglas de lint** | `SDD-A001..A004` + `SDD-L008` (esenciales, sin relleno) | `SDD-L001..L008` (rigor completo) |
| **Retrocompatibilidad** | Activable por proyecto con `--mode agile` | 100 % compatible con proyectos v1.0 / v1.1 |

**Regla de oro en ambos modos**: la CLI **nunca inventa prosa de negocio**. El humano define el *qué* y el *por qué*; la CLI provee estructura, validación automática, trazabilidad y briefs precisos para los agentes IA.

---

## 2. Instalación y requisitos

- **.NET 10 SDK** (`dotnet --version` ≥ 10.0).
- Instalación desde paquete local `.nupkg`:
  ```bash
  dotnet tool install -g sdd --add-source ./nupkg
  sdd --version
  ```
- O ejecución directa desde el código fuente del repositorio:
  ```bash
  dotnet run --project src/Sdd.Cli -- help
  ```

---

## 3. Guía rápida — Modo Ágil (Épicas, Casos de Uso, Backlog, Sprints y Tareas)

### Paso 1: Inicializar el proyecto
```bash
sdd init --projet mi-app --lang es --mode agile
```
Esto crea:
- `sdd.toml` — metadatos (`nom`, `lang = "es"`, `mode = "agile"`, pin de doctrina)
- `docs/DOCTRINE.md` — las 14 reglas de trabajo en español
- `docs/BACKLOG.md` — bandeja única de ideas, bugs y deuda técnica
- `docs/SPRINT.md` — sprint activo (commiteado en Git para que la CI pueda validarlo)
- `docs/AGENT_STATE.md` — memoria de continuidad entre sesiones de agentes
- `docs/epics/` — carpeta para tus épicas
- `.github/workflows/sdd-lint.yml` — gate automático de CI

*(Si adoptas un repositorio ya existente, usa `sdd adopt --projet mi-app --lang es --mode agile`: audita el código actual, registra hallazgos en `BACKLOG.md` y crea la estructura sin tocar tu código ni tu historial Git).*

### Paso 2: Capturar ideas en el Backlog (1 segundo)
```bash
sdd backlog add "Permitir inicio de sesión con Google" --prio P1
sdd backlog add "Exportar reportes a CSV" --prio P2 --origin soporte
```
Cada entrada recibe un ID secuencial (`BKL-001`, `BKL-002`...), fecha y estado, evitando que las ideas se pierdan en chats.

### Paso 3: Crear una Épica con sus Casos de Uso
```bash
sdd new AUTENTICACION
```
Crea `docs/epics/EPIC-AUTENTICACION.md` con una estructura corta y sin secciones de relleno:
```markdown
# Épica: AUTENTICACION
**Versión**: 1.0
**Estado**: Activa
**Creada**: 2026-11-29

## Objetivo
Permitir a los usuarios registrarse e iniciar sesión de forma segura con correo y contraseña.

## Fuera de alcance
- Autenticación biométrica o SSO empresarial (diferido a fase posterior).

## Casos de uso

### UC-AUTENTICACION01: Inicio de sesión válido
**Actor**: Usuario registrado
**Dado** que el usuario existe y su cuenta está activa
**Cuando** envía credenciales válidas a `/login`
**Entonces** recibe una sesión válida y accede al panel principal

### UC-AUTENTICACION02: Contraseña incorrecta
**Actor**: Usuario registrado
**Dado** que el usuario existe
**Cuando** envía una contraseña errónea
**Entonces** recibe error 401 sin revelar si el correo existe

## Decisiones
- **D1** Usar cookies HttpOnly en vez de localStorage — **RATIFICADA 29/11**
```
> **Recomendación**: mantén los Casos de Uso (`UC-*`) **dentro** de su Épica. Si una épica supera ~200 líneas o ~6–8 casos de uso, divídela en dos épicas más pequeñas.

### Paso 4: Iniciar un Sprint y añadir Tareas verificables
```bash
sdd sprint start "Entregar login seguro (UC-AUTENTICACION01 y 02)"
sdd task add UC-AUTENTICACION01 "Implementar endpoint POST /login" --verify "dotnet test --filter LoginOk"
sdd task add UC-AUTENTICACION02 "Rechazar credenciales inválidas con 401" --verify "dotnet test --filter LoginFail"
sdd task add chore "Configurar rate limiting básico en /login" --verify "dotnet test --filter RateLimit"
```
Cada tarea:
- Debe apuntar a un **`UC-*` real** (validado automáticamente contra `docs/epics/`) o a una etiqueta explícita (`bug`, `chore`, `tech`).
- Debe declarar un **`--verify`** ejecutable (test o comando) para que nunca se cierre una tarea "de palabra".

### Paso 5: Generar el brief para un agente IA
```bash
sdd agent-brief EPIC-AUTENTICACION T-01 --pour agente-backend
```
Genera un prompt compacto y autosuficiente con:
- La tarea asignada (`T-01`) y su comando `verify` obligatorio.
- El **Objetivo** y el **Fuera de alcance** de la épica (evita sobre-ingeniería del agente).
- El **Caso de Uso** exacto (`UC-AUTENTICACION01`) con sus criterios Dado/Cuando/Entonces.
- El contrato de entrega (ejecutar `verify`, commit atómico, registrar ideas diferidas en `BACKLOG.md`).

### Paso 6: Verificar, completar tareas y cerrar el Sprint
```bash
sdd lint            # valida UCs, tareas, referencias y lengua
sdd status          # tablero ASCII con épicas, UCs, backlog y avance real del sprint
sdd task done T-01  # marca T-01 como [x] tras verificar el comando
sdd task done T-02
sdd task done T-03
sdd sprint close    # archiva S-01 en docs/SPRINTS-ARCHIVE.md y deja SPRINT.md listo para S-02
```
> **Capa de honestidad**: `sdd sprint close` **rechaza** cerrar un sprint si quedan tareas abiertas, salvo que pases explícitamente `--force` (en cuyo caso registra cuántas tareas quedaron abiertas/reportadas en el archivo histórico). Además, un sprint con 0 tareas muestra `0 %`, nunca `100 %`.

---

## 4. Guía rápida — Modo Clásico (Specs formales)

Si tu proyecto necesita especificaciones completas con tabla de fases y commits atómicos de ratificación:

```bash
sdd init --projet portal-publico --lang es          # mode = "classic" por defecto
sdd new FACTURACION                                  # crea docs/specs/SPEC-FACTURACION.md
sdd decide SPEC-FACTURACION D1 "Usar IVA estándar" --ratifiee
sdd lint                                             # reglas SDD-L001..L008
sdd status                                           # tablero clásico (Specs, Decisiones, Backlog, Fases)
sdd trace REQ-FACTURACION01                          # trazabilidad de commits y fases
sdd agent-brief SPEC-FACTURACION P1 --pour agente    # brief clásico de fase
```

---

## 5. Referencia completa de comandos

| Comando | Modos | Descripción |
|---|---|---|
| `sdd init --projet <nom> [--lang fr\|en\|es] [--mode classic\|agile]` | Ambos | Inicializa un proyecto nuevo sin sobrescribir archivos existentes |
| `sdd adopt --projet <nom> [--lang fr\|en\|es] [--mode classic\|agile]` | Ambos | Audita un repo existente, registra hallazgos en `BACKLOG.md` y añade infraestructura SDD |
| `sdd new <FAMILLE>` | Ambos | Crea `SPEC-<FAMILLE>.md` (`classic`) o `EPIC-<FAMILLE>.md` (`agile`) |
| `sdd backlog add "<desc>" [--prio P1\|P2\|P3] [--origin <src>]` | Ambos | Añade una entrada numerada (`BKL-NNN`) a `docs/BACKLOG.md` |
| `sdd sprint start "<objetivo>"` | Ágil | Abre el siguiente sprint secuencial (`S-01`, `S-02`...) en `docs/SPRINT.md` |
| `sdd sprint close [--force]` | Ágil | Archiva el sprint en `docs/SPRINTS-ARCHIVE.md` y reinicia `docs/SPRINT.md` |
| `sdd task add <UC-ID\|bug\|chore\|tech> "<título>" --verify "<cmd>"` | Ágil | Añade una tarea vérifiable (`T-XX`) al sprint activo |
| `sdd task done <T-ID>` | Ágil | Marca la tarea `T-XX` como completada (`[x]`) |
| `sdd lint [--ci]` | Ambos | Ejecuta el linter (`--ci` emite anotaciones `::error` / `::warning` para GitHub Actions) |
| `sdd status` | Ambos | Muestra el tablero ASCII del estado real del proyecto |
| `sdd decide <SPEC> <Dn> "<texto>" --ratifiee` | Clásico | Ratifica una decisión, incrementa versión, actualiza Historial y crea commit atómico |
| `sdd trace <REQ>` | Clásico | Muestra commits, fases y estado global de una `REQ` |
| `sdd agent-brief <SPEC\|EPIC> <Pn\|T-ID\|UC-ID> --pour <agent>` | Ambos | Genera un brief autocontenido para un agente IA |
| `sdd --version` / `sdd help` | Ambos | Muestra la versión instalada o la ayuda completa |

---

## 6. Reglas del Linter y Waivers

### Reglas en Modo Ágil
| Código | Severidad | Qué valida |
|---|---|---|
| `SDD-A001` | Error | Todo `### UC-*` en `docs/epics/EPIC-*.md` tiene bloque GWT completo (`Dado/Cuando/Entonces`, `Given/When/Then` o `Étant donné/Quand/Alors`) |
| `SDD-A002` | Error | Toda tarea en `docs/SPRINT.md` tiene formato válido, referencia a un `UC-*` existente (o `bug`/`chore`/`tech`) y criterio `verify:` no vacío |
| `SDD-A003` | Error | Toda decisión `- **Dn**` en una épica tiene estado, y ninguna épica `Cerrada`/`Close` conserva decisiones abiertas |
| `SDD-A004` | Error | Ninguna referencia a `EPIC-*` inexistente en `docs/` (admite waiver) |
| `SDD-L008` | Warning | Coherencia de idioma respecto a `lang` en `sdd.toml` (`fr`, `en` o `es`) |

### Reglas en Modo Clásico
`SDD-L001` (REQ sin GWT), `SDD-L002` (decisión sin estado), `SDD-L003` (referencia fantasma `SPEC-*`), `SDD-L004` (backlog sin origen/estado), `SDD-L005` (phase sin hito), `SDD-L006` (magic numbers en snippets de código), `SDD-L007` (spec sin Historial), `SDD-L008` (idioma del proyecto).

### Excepciones explícitas (`[[waiver]]` en `sdd.toml`)
Si necesitas justificar una excepción puntual sin desactivar la regla globalmente:
```toml
[[waiver]]
regle = "SDD-A004"
portee = "BACKLOG.md"
justification = "EPIC-FUTURA referenciada como candidata aún no creada"
```
Un waiver que deja de coincidir con algún hallazgo genera un aviso `SDD-W001` para mantener limpio `sdd.toml`.

---

## 7. Integración con agentes IA y buenas prácticas

1. **Un sprint pequeño a la vez**: apunta a 3–6 tareas por sprint, cada una resoluble en una sesión de agente y un commit/PR.
2. **Usa `sdd agent-brief`**: en lugar de pegar conversaciones largas, pasa al agente la salida de `sdd agent-brief EPIC-XXX T-01 --pour agente`.
3. **Regla anti-olvido**: si durante una tarea aparece una mejora fuera de alcance, regístrala de inmediato con `sdd backlog add "..."` y sigue enfocado en la tarea actual.
4. **Cierra el ciclo con `sdd lint` + `verify`**: `sdd task done T-01` ejecuta automáticamente el comando `verify:` declarado en la tarea y **bloquea el cierre si falla**, registrando la fecha de verificación (`<!-- verified: YYYY-MM-DD -->`) cuando pasa.

---

## 8. Verificación ejecutable, flujo diario, Harnesses y servidor MCP (v1.3)

### Verificación real de tareas
- `sdd task verify T-01` — ejecuta el comando `verify:` sin cerrar la tarea.
- `sdd task done T-01` — ejecuta `verify:`; solo marca `[x]` si devuelve código de salida `0`. Usa `--no-verify` solo si necesitas omitirlo explícitamente.

### Comandos rápidos de flujo diario y JSON
```bash
sdd init -y --lang es --mode agile --harness all   # -y usa el nombre de la carpeta actual
sdd backlog list --open --json                     # lista entradas abiertas en JSON
sdd backlog done BKL-001                           # cierra una entrada del backlog
sdd backlog promote BKL-002 --epic REPORTES        # convierte una idea en docs/epics/EPIC-REPORTES.md
sdd next [--json]                                  # muestra la siguiente tarea abierta y su brief
sdd status --json && sdd lint --json               # salida estructurada para scripts/extensiones
```

### Conexión automática con editores y harnesses IA
```bash
sdd harness all   # genera AGENTS.md, CLAUDE.md, .cursor/rules/sdd.mdc y .github/copilot-instructions.md
```
*(También puedes generar uno solo: `agents`, `claude`, `cursor` o `copilot`. Nunca sobrescribe archivos existentes salvo `--force`).*

### Servidor MCP nativo (`sdd mcp`)
`sdd` incluye un servidor **Model Context Protocol (JSON-RPC 2.0 sobre stdio)** sin dependencias externas. Configúralo en VS Code, Claude Code, Cursor, Antigravity o Hermes:

```json
{
  "mcpServers": {
    "sdd-kit": {
      "command": "sdd",
      "args": ["mcp"]
    }
  }
}
```
Expone las herramientas: `sdd_status`, `sdd_lint`, `sdd_next`, `sdd_brief`, `sdd_backlog_add` y `sdd_task_done`.
