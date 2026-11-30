# WAHL MIRAI - .NET MAUI

Implementación oficial móvil en .NET MAUI de **WAHL MIRAI**, alineada visual y funcionalmente con la aplicación Android nativa. Conserva el inicio de sesión contra `https://wahl-mirai.lat/`, el fondo vectorial electoral, la lista y detalle de votaciones en tiempo real, el comprobante anónimo de voto, la detección de ganador definitivo (mayoría absoluta/simple) y empate técnico (RN-17), el perfil sincronizado con el servidor, el visor de planes de gobierno en PDF y el tema claro/oscuro persistente.

La app mantiene además una copia local SQLite (`wahl_mirai.db3`) de elecciones, candidatos y propuestas reales obtenidas del servidor (`voting_events`, `candidates`, `candidate_proposals`). La copia se actualiza tras cada respuesta exitosa del backend para consulta sin conexión; la emisión de votos y el inicio de sesión requieren conexión y validación en el servidor.

## Compilar

Desde `WahlMirai.Movil\WahlMirai.Maui` (requiere .NET 10 SDK y carga de trabajo MAUI):

```powershell
dotnet build .\WahlMirai.Maui.csproj -f net10.0-android
```

El proyecto declara objetivos para Android (`net10.0-android`), iOS (`net10.0-ios`), Mac Catalyst (`net10.0-maccatalyst`) y Windows (`net10.0-windows10.0.19041.0`). iOS y Mac Catalyst requieren un host macOS para compilar y firmar.
