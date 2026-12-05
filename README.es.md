# sdd — SDD-Kit CLI

**El Spec-Driven Development, hecho ejecutable.** Un paquete de doctrina + una CLI que transforma la metodología SDD en infraestructura: plantillas canónicas, árbitro de reglas, memoria del repositorio, briefs de agentes acotados y *onramp brownfield*. Todo proyecto que sigue la herramienta obtiene SDD gratis; todo proyecto que se desvía lo sabe de inmediato.

Spec: `docs/specs/SPEC-OUTIL-SDD.md` (v1.1, FR) · Licencia MIT · herramienta `dotnet` .NET 10 · **cero dependencias NuGet** (solo BCL).

> **Manuales**: [Manual en Español](docs/MANUAL.es.md) · [English Manual](docs/MANUAL.md) · [Manuel en Français](docs/MANUAL.fr.md) · [`README.md`](README.md) · [`README.fr.md`](README.fr.md).

![Flujo SDD-Kit v1.3 (ES)](docs/assets/infographic-es.jpg)

## Por qué

La metodología fue construida empíricamente a lo largo de más de 50 sesiones agente↔responsable: intención verificable antes del código, decisiones fechadas y con estado, commits atómicos, un backlog anti-olvido, un archivo de memoria del repositorio, tareas acotadas y una capa de honestidad (ninguna falsa confirmación). La doctrina no debe vivir en la cabeza de un arquitecto ni en historiales de chat — vive en el repositorio, se defiende en CI y se transmite sin curva de aprendizaje.

## Modos e idiomas

- **Dos modos** (`[projet] mode = "classic" | "agile"` en `sdd.toml`, por defecto `classic`):
  - **Clásico** (`--mode classic`): especificaciones formales `docs/specs/SPEC-*.md` (`REQ-*`, fases, `sdd decide`/`trace`).
  - **Ágil** (`--mode agile`): épicas ligeras `docs/epics/EPIC-*.md` (casos de uso `UC-*` integrados), `docs/BACKLOG.md`, sprint activo en el repo `docs/SPRINT.md`, tareas verificables `T-XX` (`sdd backlog` / `sdd sprint` / `sdd task`) y lint ligero `SDD-A001..A004`.
- **Tres idiomas** (`[projet] lang = "en" | "fr" | "es"`, por defecto `en`):
  - `sdd init --projet <nombre> --lang fr|en|es [--mode classic|agile]`
  - `sdd adopt --projet <nombre> --lang fr|en|es [--mode classic|agile]`
  - Las doctrinas (`DOCTRINE.{fr,en,es}.md`), plantillas y el árbitro de reglas soportan FR, EN y ES.

## Comandos

| Comando | Qué hace |
|---|---|
| `sdd init --projet <nombre> [--lang fr\|en\|es]` | Greenfield: crea `docs/DOCTRINE.md` (verbatim embebido, idioma del proyecto), `AGENT_STATE.md`, `BACKLOG.md`, `docs/specs/`, el workflow de CI y `sdd.toml` |
| `sdd adopt --projet <nombre> [--lang fr\|en\|es]` | Onramp brownfield: audita el código existente (rutas huérfanas, mocks/placeholders, enlaces rotos, falsas confirmaciones, métricas contradictorias) → cada hallazgo se convierte en una entrada `BUK-*` abierta con origen archivo:línea |
| `sdd new <FAMILIA>` | Crea `docs/specs/SPEC-<FAMILIA>.md` desde la plantilla canónica del idioma del proyecto — todas las secciones, esqueleto GWT, placeholders, cero prosa inventada |
| `sdd lint [--ci]` | El árbitro: SDD-L001..L008 + auditoría de waivers (SDD-WVR); los errores bloquean la CI, los warnings no; `--ci` = salida condensada + anotaciones de GitHub |
| `sdd status` | Panel de control ASCII normativo (contadores, spec en curso, próximo hito, alertas) |
| `sdd decide <SPEC> <Dn> "<texto>" --ratifiee [--force]` | Ratifica una decisión: actualiza la línea, incrementa la versión menor, agrega al Historial y crea un commit git atómico. Idempotente: texto idéntico → no-op |
| `sdd trace <REQ>` | Qué commits mencionan la REQ (convención commit-msg), fases vinculadas, tareas acotadas, estado global |
| `sdd agent-brief <SPEC> <Pn> --pour <agente>` | Genera un prompt autosuficiente para un agente acotado: alcance estricto, decisiones ratificadas incrustadas, reglas duras, formatos de commit/reporte |

La CLI nunca escribe prosa de especificación. Esqueleto, árbitro, trazabilidad — las decisiones siguen siendo humanas.

## Probar

`examples/hello-sdd/` crea un proyecto efímero en dos minutos, muestra el
panel de control y verifica que su propia salida documentada siga siendo la real:

```bash
bash examples/hello-sdd/demo.sh        # por defecto: en
bash examples/hello-sdd/demo.sh fr     # mismo ciclo, artefactos y dashboard FR
bash examples/hello-sdd/demo.sh es     # mismo ciclo, artefactos y dashboard ES
```

## Instalación

Requiere [.NET 10 SDK](https://dotnet.microsoft.com/download) o una versión posterior.

### Vía NuGet.org (Recomendado)

Descarga pública, sin cuenta y sin autenticación:

```bash
dotnet tool install -g sdd
```

Para actualizar a la última versión:

```bash
dotnet tool update -g sdd
```

Verificar la instalación:

```bash
sdd --version
```

### Instalación sin conexión (desde GitHub Releases)

Descarga `sdd.<version>.nupkg` desde las [releases de GitHub](https://github.com/mavalogic/sdd-kit/releases) e instálalo desde la carpeta que contiene el archivo:

```bash
dotnet tool install -g --add-source . sdd
```