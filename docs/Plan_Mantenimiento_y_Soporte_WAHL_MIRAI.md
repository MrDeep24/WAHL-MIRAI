# Plan de Mantenimiento y Soporte del Software — WAHL-MIRAI

*Basado en ISO/IEC/IEEE 14764 (mantenimiento) e ITIL (gestión de servicios)*

---

## Control del documento

| Campo | Detalle |
| :--- | :--- |
| **Proyecto / Software** | **WAHL-MIRAI** — Sistema de Votación Escolar Digital (v3.2) |
| **Versión del documento** | 1.0 |
| **Fecha** | 01/12/2026 |
| **Elaborado por** | Equipo Técnico WAHL-MIRAI (Camilo Camelo, Sneider Luligo, Kevin Santiago Rodríguez) |
| **Revisado por** | Líder Técnico / Coordinación Académica Institucional |
| **Aprobado por** | Dirección / Rectoría Institucional |

| Versión | Fecha | Descripción del cambio | Autor |
| :--- | :--- | :--- | :--- |
| 0.1 | 20/11/2026 | Borrador inicial del plan (alcance, niveles de soporte, SLA y canales de atención). | Equipo WAHL-MIRAI |
| 1.0 | 01/12/2026 | Ajuste de SLA para jornadas electorales, calendario preventivo (`backup-wahlmirai.ps1`), RFCs, riesgos y costos; versión aprobada. | Equipo WAHL-MIRAI |

---

## 1. Introducción

### 1.1 Propósito

Este plan define cómo se mantendrá, soportará y evolucionará **WAHL-MIRAI** después de su puesta en producción, garantizando que el censo electoral, el auto-registro con OTP, la postulación de candidaturas, la votación secreta (web y app móvil **.NET MAUI**) y el escrutinio en tiempo real estén disponibles durante todo el calendario electoral e institucional. Está dirigido al equipo de desarrollo, a la mesa de ayuda/soporte, a la coordinación académica y a la dirección de la institución, quienes lo utilizan como referencia para atender incidentes, aprobar cambios y programar el mantenimiento preventivo.

### 1.2 Alcance

Cubre los módulos de **Acceso y Seguridad** (auto-registro OTP, login, recuperación de contraseña, sesión única RN-14), **Gestión del Censo y Promoción** (`census_whitelist`, `users`), **Procesos Electorales y Candidaturas** (`voting_events`, `candidates`, archivos cifrados `.enc`), **Tarjetón de Votación y Escrutinio** (`votes`, `event_participations`, `vw_vote_counts`, RN-3 / RN-17), **Mi Perfil**, **Módulo de Ayuda / PQR** (`pqr_tickets`), **API Móvil** (`/api/mobile/*`) y la **App Móvil .NET MAUI** (`WahlMirai.Maui`), en los ambientes de **Desarrollo**, **Pruebas** y **Producción**, para electores (estudiantes), administradores electorales y superadministradores.

Queda fuera del alcance el soporte físico de equipos de cómputo, dispositivos móviles personales de los estudiantes, redes Wi-Fi de las aulas y servicios externos de terceros (proveedor SMTP o servicio Cloudflare), los cuales se rigen por sus propios acuerdos; no obstante, las incidencias de integración entre **WAHL-MIRAI** y dichos servicios sí se atienden en el **Nivel 2**.

### 1.3 Referencias

- **ISO/IEC/IEEE 14764**: Mantenimiento del software.
- **ISO/IEC 25010**: Modelo de calidad del producto software.
- **ITIL**: Gestión de incidentes, problemas y cambios.

---

## 2. Descripción del sistema

| Aspecto | Especificación |
| :--- | :--- |
| **Nombre y versión** | **WAHL-MIRAI**, versión 3.2 |
| **Tecnologías principales** | **Backend Web / API:** ASP.NET Core 9.0 (`net9.0`), EF Core 9.0.7 (`Pomelo.EntityFrameworkCore.MySql`), Razor Views + Tailwind CSS v4.3.3, BCrypt, MailKit, Serilog, ASP.NET Core Data Protection (`keys/`).<br>**App Móvil:** C# / .NET 10 MAUI (`WahlMirai.Maui`) + caché local SQLite (`sqlite-net-pcl`).<br>**Base de Datos:** MySQL 8.0+ / MariaDB (`wahl_mirai_db`, InnoDB, `utf8mb4_unicode_ci`).<br>**Despliegue y Versionado:** Kestrel + Cloudflare Tunnel (`https://wahl-mirai.lat/`), Git / GitHub. |
| **Ambientes** | **Desarrollo** (equipos locales de los desarrolladores) / **Pruebas** (ambiente staging con datos de prueba y suite `WahlMirai.Tests`) / **Producción** (servidor institucional Windows con respaldo diario cifrado vía `scripts/backup-wahlmirai.ps1`). |
| **Usuarios y volumen estimado** | Aprox. 1.500 – 3.000 estudiantes electores y 5 – 15 cuentas administrativas (`ADMIN` / `SUPER_ADMIN`); picos de hasta 300+ usuarios simultáneos durante jornadas de votación activa. |
| **Criticidad del sistema** | **Alta** *(Opciones: Alta / Media / Baja — Crítica en jornadas electorales activas por secreto del voto y cumplimiento de Ley 1581 de 2012)*. |

---

## 3. Tipos de mantenimiento

| Tipo | Descripción | Ejemplo en WAHL-MIRAI | Responsable |
| :--- | :--- | :--- | :--- |
| **Correctivo** | Corrige errores detectados en producción. | Falla al descifrar un plan PDF `.enc` en `/api/mobile/media`, error en transición de etapa electoral (RN-12) o fallo al enviar correo OTP en `email_queue`. | Desarrollador |
| **Adaptativo** | Adapta el software a cambios del entorno. | Actualización de .NET 9/10 MAUI para nuevos SDKs de Android/iOS, nueva versión de MySQL 8.0+ o cambios de configuración en Cloudflare Tunnel. | Desarrollador / Infraestructura |
| **Perfectivo** | Mejora funcionalidad o desempeño. | Optimización de consultas de escrutinio (`vw_vote_counts`), mejoras visuales en la app `.NET MAUI` o nuevos reportes de participación por grado. | Desarrollador / Analista |
| **Preventivo** | Evita fallas futuras. | Refactorización, actualización de paquetes NuGet, depuración de logs (`WahlMirai.Web/logs/`), limpieza de `email_queue` y pruebas de restauración de `db_*.7z` y `files_*.7z`. | Desarrollador / DBA |

---

## 4. Plan de soporte

### 4.1 Niveles de soporte

| Nivel | Quién atiende | Qué atiende | Tiempo máx. de escalamiento |
| :--- | :--- | :--- | :--- |
| **Nivel 1** | Mesa de ayuda / Soporte institucional | Consultas de uso, orientación en auto-registro OTP, restablecimiento de acceso, revisión de tickets PQR (`pqr_tickets`) e incidentes conocidos. | 30 minutos sin solución (15 min en jornada electoral) |
| **Nivel 2** | Soporte técnico / DBA | Fallas de configuración (`appsettings.json`, SMTP), inconsistencias en censo (`census_whitelist`), verificación de túnel Cloudflare y estado de `wahl_mirai_db`. | 2 horas sin solución |
| **Nivel 3** | Equipo de desarrollo | Errores de código C# (`WahlMirai.Web` / `WahlMirai.Maui`), fallos en Data Protection (`keys/`), cambios en arquitectura o esquema SQL. | No escala: se atiende según el SLA de la severidad |

### 4.2 Canales de atención

| Canal | Dato de contacto | Horario |
| :--- | :--- | :--- |
| **Correo electrónico** | `soporte@wahl-mirai.lat` / correo institucional asignado | L–V 7:00 a. m. – 6:00 p. m. |
| **Módulo PQR / Portal de tickets** | Módulo M08 Ayuda / PQR integrado en `https://wahl-mirai.lat/` (`pqr_tickets`) | Registro 24/7; atención L–V 7:00 a. m. – 6:00 p. m. |
| **Teléfono / WhatsApp** | Línea de soporte institucional / canal directo del equipo técnico | L–V 7:00 a. m. – 6:00 p. m.; **guardia continua en jornadas electorales activas** |

### 4.3 Acuerdos de nivel de servicio (SLA)

*Los tiempos son referenciales; durante jornadas electorales activas se priorizan las severidades Crítica y Alta.*

| Severidad | Descripción | Tiempo de respuesta | Tiempo de solución |
| :--- | :--- | :--- | :--- |
| **Crítica** | Sistema caído, bloqueo general de votación, falla en `keys/` o pérdida de datos. | 30 min (15 min en jornada electoral) | 4 horas (2 horas en jornada electoral) |
| **Alta** | Función principal afectada sin alternativa (ej. fallo de OTP, fallo en app móvil `.NET MAUI` o error al emitir voto). | 2 horas | 1 día hábil |
| **Media** | Función afectada con alternativa disponible (ej. demora en envío de correo de cola o visualización de reporte secundario). | 8 horas | 3 días hábiles |
| **Baja** | Consulta de uso, ajuste estético menor o solicitud de mejora no urgente. | 2 días hábiles | Según planificación |

---

## 5. Gestión de incidentes y cambios

### 5.1 Procedimiento de atención de incidentes

1. **Registrar el incidente** (ID, fecha/hora, usuario o rol, módulo afectado, descripción y severidad).
2. **Clasificar y asignar** al nivel de soporte correspondiente (Nivel 1, 2 o 3).
3. **Diagnosticar y aplicar solución** o solución temporal (*workaround*) revisando `WahlMirai.Web/logs/` y `audit_log`.
4. **Escalar al siguiente nivel** si se supera el tiempo máximo definido en la sección 4.1.
5. **Verificar con el usuario** la resolución en web o app `.NET MAUI` y cerrar el incidente.
6. **Documentar la causa raíz** y la solución en la base de conocimiento del equipo.

### 5.2 Procedimiento de solicitud de cambio

1. **Registrar la solicitud de cambio** (formato RFC).
2. **Analizar impacto, riesgo y esfuerzo** (evaluando compatibilidad con `wahl_mirai_db`, `keys/` y app móvil).
3. **Aprobar o rechazar** en comité de cambios (Líder Técnico + Coordinación).
4. **Desarrollar y probar** en ambiente de pruebas ejecutando `dotnet test` (`WahlMirai.Tests`).
5. **Desplegar en producción** fuera de jornada electoral con respaldo previo y plan de reversa.
6. **Actualizar documentación y versión** en el repositorio Git.

| ID RFC | Fecha | Descripción del cambio | Impacto | Estado |
| :--- | :--- | :--- | :--- | :--- |
| **RFC-1** | 25/11/2026 | Migración de la aplicación móvil a **.NET 10 MAUI** (`WahlMirai.Maui`) con caché local SQLite y actualización de `Integracion_App_Movil_API.md`. | Alto | Aprobado / Implementado |
| **RFC-2** | 28/11/2026 | Fortalecimiento de verificación de integridad en `scripts/backup-wahlmirai.ps1` (separación `db_*.7z` / `files_*.7z` y `7z t`). | Medio | Aprobado / Implementado |
| **RFC-3** | 01/12/2026 | Ampliación de reportes de participación por grado escolar y exportación para cierre de vigencia académica. | Medio | En análisis |

---

## 6. Mantenimiento preventivo programado

| Actividad | Frecuencia | Responsable | Último / próximo |
| :--- | :--- | :--- | :--- |
| **Respaldo cifrado y prueba de restauración** (`backup-wahlmirai.ps1`) | Diaria (1–2 h en elecciones) / Mensual (restore) | Administrador de BD / Infraestructura | Último: 25/11/2026 · Próximo: 25/12/2026 |
| **Actualización de parches de seguridad** (.NET 9/10, NuGet, SO) | Mensual | Desarrollador / Infraestructura | Último: 20/11/2026 · Próximo: 20/12/2026 |
| **Revisión de logs y rendimiento** (`WahlMirai.Web/logs/`, `backup.log`) | Semanal | Analista de soporte | Último: 27/11/2026 · Próximo: 04/12/2026 |
| **Depuración de datos y optimización de BD** (`email_queue`, índices) | Trimestral | Administrador de BD | Último: 30/11/2026 · Próximo: 28/02/2027 |
| **Revisión de vulnerabilidades y custodia de `keys/`** | Semestral | Líder técnico / Desarrollador | Último: 15/11/2026 · Próximo: 15/05/2027 |

---

## 7. Roles y responsabilidades

| Rol | Responsable | Responsabilidades |
| :--- | :--- | :--- |
| **Gerente de soporte** | Dirección / Coordinación Académica | Aprueba el plan y los recursos; preside el comité de cambios; recibe el informe mensual de indicadores. |
| **Líder técnico** | Líder Técnico (Equipo WAHL-MIRAI) | Coordina al equipo de desarrollo, prioriza incidentes de Nivel 3, define la arquitectura y autoriza cada despliegue. |
| **Analista de soporte** | Soporte Técnico / Mesa de Ayuda | Atiende Niveles 1 y 2, gestiona tickets PQR (`pqr_tickets`), escala según el SLA y mantiene la base de conocimiento. |
| **Desarrollador** | Desarrollador Backend / .NET MAUI | Corrige errores, implementa cambios aprobados, ejecuta pruebas (`WahlMirai.Tests`) y documenta versiones. |

---

## 8. Indicadores de gestión

| Indicador | Meta | Frecuencia de medición |
| :--- | :--- | :--- |
| **Cumplimiento del SLA** | ≥ 95 % | Mensual |
| **Incidentes resueltos en primer nivel** | ≥ 70 % | Mensual |
| **Disponibilidad del sistema** | ≥ 99 % (≥ 99,9 % en jornadas electorales) | Mensual |
| **Satisfacción del usuario** | ≥ 4 / 5 | Trimestral / Post-jornada electoral |

---

## 9. Riesgos y costos

### 9.1 Matriz de riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
| :--- | :--- | :--- | :--- |
| **Caída o saturación en jornada de votación activa** | Media | **Alto** | Pruebas de carga previas, monitoreo en tiempo real, guardia reforzada y disponibilidad de respaldo inmediato. |
| **Pérdida de datos o llaves `keys/` por fallo de disco** | Baja | **Crítico** | Respaldo diario separado (`db_*.7z` + `files_*.7z`) en disco externo y prueba de restauración mensual. |
| **Bloqueo de correos OTP por límites del servidor SMTP** | Media | **Medio** | Cola progresiva `email_queue` con control de tasa (`RateLimitPerMinute`) y monitoreo de reintentos. |
| **Rotación del personal técnico de desarrollo** | Media | **Medio** | Documentación técnica y operativa en `docs/`, código versionado en GitHub y capacitación cruzada del equipo. |

### 9.2 Presupuesto estimado de operación, mantenimiento y soporte

| Concepto de costo | Valor estimado | Periodicidad |
| :--- | :--- | :--- |
| **Hosting / servidor, dominio (`wahl-mirai.lat`) y certificado SSL/túnel** | $ 1.800.000 COP | Anual |
| **Horas de soporte y mantenimiento (equipo técnico)** | $ 3.000.000 COP | Mensual |
| **Herramientas de respaldo, almacenamiento externo y monitoreo** | $ 500.000 COP | Semestral |

---

## Aprobaciones

| Rol | Nombre | Firma | Fecha |
| :--- | :--- | :--- | :--- |
| **Elaboró** | Equipo Técnico WAHL-MIRAI | | 01/12/2026 |
| **Revisó** | Líder Técnico / Coordinación Académica | | |
| **Aprobó** | Dirección / Rectoría Institucional | | |
