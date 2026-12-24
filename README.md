# Ajedrez — Clean Architecture

[![CI](https://github.com/Lualvarad0/Chess-clean-architecture/actions/workflows/ci.yml/badge.svg)](https://github.com/Lualvarad0/Chess-clean-architecture/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

Un juego de ajedrez completo para jugar contra la máquina: motor de reglas propio, IA rival con tres niveles y frontend web, escrito en **C#** sobre **.NET 10** siguiendo **Clean Architecture**.

![Partida en curso contra la IA](docs/capturas/partida.jpg)

| Elegir la dificultad | Fin de la partida |
| --- | --- |
| ![Cuadro para elegir la dificultad sobre el tablero vacío](docs/capturas/elegir-dificultad.jpg) | ![Anuncio de victoria por jaque mate](docs/capturas/fin-de-partida.jpg) |

## Cómo nació

Nació como un ejercicio de aprendizaje: practicar, fuera de un contexto laboral, patrones tácticos de DDD que no se usan a diario (Specification, Domain Events, CQRS). El ajedrez se presta bien para eso, porque tiene reglas ricas y bien definidas (enroque, captura al paso, jaque mate, tablas) que viven por completo en el dominio, sin depender de la base de datos ni de la interfaz.

## Qué incluye

- **Motor de ajedrez completo**: todas las piezas y sus reglas de movimiento, jaque, jaque mate, ahogado, enroque, captura al paso, promoción, repetición triple y regla de los 50 movimientos.
- **Rival con IA híbrida**: combina un **libro de aperturas** (sembrado jugando 15 líneas conocidas sobre el motor real) con **minimax + poda alfa-beta** una vez que la partida se sale del libro. El libro además "aprende": después de cada partida actualiza el historial de victorias/derrotas de las líneas jugadas.
- **3 niveles de dificultad**: Fácil (movimientos al azar fuera del libro — pensado para que un principiante pueda ganar), Difícil y Profesional (búsqueda más profunda, siempre la mejor línea del libro).
- **Frontend en Blazor WebAssembly**: tablero interactivo con piezas SVG y animaciones, cuadro para elegir la dificultad al empezar, anuncio de victoria, derrota o tablas al terminar, piezas capturadas con ventaja de material y planilla de jugadas configurable (nombre de pieza / coordenadas / ambos). Se adapta a pantallas de móvil.
- **Dos personas en el mismo tablero**: al apagar "La IA responde sola" se juegan los dos bandos a mano, y se le puede pedir una jugada a la IA cuando haga falta.
- **Persistencia relacional real** en SQL Server (LocalDB), sin blobs JSON — cada partida se guarda en tablas normalizadas.

## Arquitectura

Clean Architecture con 5 capas, cada una dependiendo solo de las que están "adentro" suyo:

```
Domain          → sin dependencias externas. Entidades, value objects,
                  Specification pattern (reglas de movimiento por pieza),
                  Domain Events, servicios de dominio.
Application     → depende de Domain. Casos de uso con CQRS (MediatR):
                  comandos y queries, validación con FluentValidation.
Infrastructure  → depende de Application. Persistencia (EF Core + SQL
                  Server) y el motor de IA (libro de aperturas + minimax).
AjedrezApi      → depende de Application e Infrastructure. Controllers
                  REST delgados: solo orquestan MediatR.
AjedrezWeb      → depende solo de Ajedrez.Shared. Blazor WebAssembly,
                  consume la API por HTTP.
Ajedrez.Shared  → DTOs compartidos entre la API y el frontend, sin
                  referencia a Domain (para que el cliente WASM sea liviano).
```

```
Clean_Arquitecture.slnx
├── Domain/                    Entidades, value objects, Specification, Domain Events
├── Application/                Commands, Queries, validadores (MediatR + FluentValidation)
├── Infrastructure/             EF Core (persistencia relacional), motor de IA
├── Ajedrez.Shared/              DTOs compartidos API ↔ Blazor
├── AjedrezApi/                  Web API (ASP.NET Core, controllers)
├── AjedrezWeb/                  Blazor WebAssembly (frontend)
└── Tests/
    ├── Ajedrez.Domain.Tests/
    ├── Ajedrez.Application.Tests/
    └── Ajedrez.Infrastructure.Tests/
```

## Patrones y prácticas usados

- **Specification pattern** — cada tipo de pieza tiene su propia clase (`EspecificacionMovimientoPeon`, `EspecificacionMovimientoCaballo`, etc.) que sabe generar sus movimientos candidatos; las piezas que deslizan (torre, alfil, dama) comparten una base común.
- **Domain Events** — `JaqueDetectadoEvent`, `JaqueMateDetectadoEvent`, `PartidaTerminadaEvent`, etc. se disparan dentro del aggregate `Partida` y se republican vía MediatR (`DomainEventNotificacion<T>`) sin que el Domain dependa de MediatR.
- **CQRS con MediatR** — comandos (`HacerMovimiento`, `IniciarPartida`, `ObtenerJugadaIA`) y queries (`ObtenerEstadoPartida`, `ObtenerMovimientosLegales`) separados, con un pipeline behavior de validación.
- **Repository pattern** — `IPartidaRepository` definido en Application, implementado en Infrastructure sobre un esquema relacional (no un blob serializado).
- **Aggregate root con reconstitución** — `Partida.Reconstruir(...)` rehidrata el aggregate desde la base de datos sin volver a disparar los Domain Events (que ya ocurrieron la primera vez que se jugó cada movimiento).

## Cómo levantarlo

Necesitas el **SDK de .NET 10** y **SQL Server LocalDB** (viene con Visual Studio en Windows).

### Desde la terminal

En dos terminales, desde la raíz del repositorio:

```bash
dotnet run --project AjedrezApi --launch-profile http
```

```bash
dotnet run --project AjedrezWeb --launch-profile http
```

El juego queda en <http://localhost:5109> y la API en <http://localhost:5073>.

### Desde Visual Studio

1. Abre `Clean_Arquitecture.slnx`.
2. Clic derecho sobre la solución → **Configurar proyectos de inicio** → **Varios proyectos de inicio** → pon `AjedrezApi` y `AjedrezWeb` en **Inicio**, ambos con el perfil **http** (no https).
3. **F5** o **Ctrl+F5**.

### Base de datos

No hace falta preparar la base de datos a mano: `AjedrezApi` aplica las migraciones de EF Core en SQL Server LocalDB (y siembra el libro de aperturas) automáticamente al arrancar si no existen.

El esquema está versionado como migraciones de EF Core en `Infrastructure/Persistencia/Migraciones/`. Si prefieres crear la base a mano (sin correr la app), el script SQL equivalente —generado directamente desde la migración con `dotnet ef migrations script --idempotent`, así que siempre coincide con el modelo real— está en [`Scripts/esquema-base-datos.sql`](Scripts/esquema-base-datos.sql).

## Tests

41 pruebas automatizadas repartidas en 3 proyectos:

- **Domain** (19): reglas de movimiento, jaque mate, ahogado, enroque, captura al paso, repetición triple, material insuficiente.
- **Application** (9): comandos y queries contra un repositorio falso en memoria.
- **Infrastructure** (13): persistencia contra SQL Server real, motor minimax (incluye un test de mate en 1), selección del libro de aperturas por nivel.

```bash
dotnet test
```

## Lenguaje y stack

Escrito en **C#** de punta a punta, incluido el frontend (Blazor WebAssembly), con HTML y CSS para la interfaz.

<p align="left">
  <img src="https://cdn.jsdelivr.net/gh/devicons/devicon/icons/dot-net/dot-net-plain.svg" title=".NET 10" alt=".NET" width="42" height="42"/>&nbsp;&nbsp;
  <img src="https://cdn.jsdelivr.net/gh/devicons/devicon/icons/csharp/csharp-plain.svg" title="C#" alt="C#" width="42" height="42"/>&nbsp;&nbsp;
  <img src="https://cdn.jsdelivr.net/gh/devicons/devicon/icons/blazor/blazor-original.svg" title="Blazor WebAssembly" alt="Blazor" width="42" height="42"/>&nbsp;&nbsp;
  <img src="https://cdn.jsdelivr.net/gh/devicons/devicon/icons/entityframeworkcore/entityframeworkcore-plain.svg" title="Entity Framework Core" alt="EF Core" width="42" height="42"/>&nbsp;&nbsp;
  <img src="https://cdn.jsdelivr.net/gh/devicons/devicon/icons/microsoftsqlserver/microsoftsqlserver-plain.svg" title="SQL Server" alt="SQL Server" width="42" height="42"/>&nbsp;&nbsp;
  <img src="https://cdn.jsdelivr.net/gh/devicons/devicon/icons/githubactions/githubactions-plain.svg" title="GitHub Actions (CI)" alt="GitHub Actions" width="42" height="42"/>
</p>

`ASP.NET Core` · `MediatR` · `FluentValidation` · `xUnit` — sin logo propio, pero parte del stack (Web API, CQRS, validación y tests).

## Licencia

Publicado bajo la [licencia MIT](LICENSE): puedes usarlo, modificarlo y distribuirlo libremente, conservando el aviso de copyright.
