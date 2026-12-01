# Documento del Proceso de Migración y Respaldo de Datos — WAHL-MIRAI

*Plan de migración, plan de respaldo y recuperación ante desastres (Ley 1581 de 2012)*

---

## Control del documento

| Campo | Detalle |
| :--- | :--- |
| **Proyecto / Software** | **WAHL-MIRAI** — Sistema de Votación Escolar Digital (v3.2) · Migración de Servidor / Entorno y Plan de Respaldo |
| **Versión del documento** | 1.0 |
| **Fecha** | 01/12/2026 |
| **Elaborado por** | Equipo Técnico WAHL-MIRAI (Camilo Camelo, Sneider Luligo, Kevin Santiago Rodríguez) |
| **Revisado por** | Líder Técnico / Coordinación Académica Institucional |
| **Aprobado por** | Dirección / Rectoría Institucional |

| Versión | Fecha | Descripción del cambio | Autor |
| :--- | :--- | :--- | :--- |
| 0.1 | 20/11/2026 | Borrador inicial: inventario de tablas (`wahl_mirai_db`), activos cifrados (`keys/`, `App_Data/`) y estrategia de respaldo separado. | Equipo WAHL-MIRAI |
| 1.0 | 01/12/2026 | Manual completo con diagramas de migración y respaldo, limpieza previa, mapeo de datos, cronograma, validación, reversa, restauración, riesgos y soporte posterior. | Equipo WAHL-MIRAI |

---

## 1. Introducción

| Aspecto | Especificación |
| :--- | :--- |
| **Objetivo** | Trasladar sin pérdida de información ni ruptura criptográfica la base de datos `wahl_mirai_db`, la aplicación web **WAHL-MIRAI** (`WahlMirai.Web`), las llaves de **Data Protection** (`keys/`) y los archivos cifrados de candidaturas (`App_Data/candidacy-uploads/*.enc`) hacia el servidor destino, garantizando además la continuidad operativa mediante un plan de respaldo y recuperación verificable (regla 3-2-1) compatible con la app móvil **.NET MAUI** (`WahlMirai.Maui`). |
| **Sistema origen (actual)** | **WAHL-MIRAI v3.2** sobre Windows + ASP.NET Core 9.0 (`net9.0`) + MySQL 8.0+ / MariaDB (XAMPP, puerto `3306`) + Cloudflare Tunnel (`https://wahl-mirai.lat/`). |
| **Sistema destino (nuevo)** | **WAHL-MIRAI v3.2** sobre servidor Windows destino con .NET 9.0 Hosting Bundle / SDK + MySQL 8.0+ (`utf8mb4_unicode_ci`, puerto `3306`) + Kestrel HTTPS / Cloudflare Tunnel (`https://wahl-mirai.lat/`) y soporte de clientes móviles **.NET 10 MAUI**. |
| **Fecha prevista de migración** | Ventana programada fuera de jornada electoral activa (fin de semana previo al inicio de elecciones o cierre de vigencia académica). |
| **Responsable de la migración** | Líder Técnico de WAHL-MIRAI (con apoyo del Administrador de Base de Datos y Soporte de Infraestructura). |
| **Alcance de la migración** | • Base de datos relacional (`wahl_mirai_db`: 17 tablas y 5 vistas)<br>• Aplicación web (`WahlMirai.Web`) y conectividad API móvil (`/api/mobile/*`)<br>• Llaves XML de Data Protection (`keys/`) y archivos adjuntos cifrados (`App_Data/candidacy-uploads/*.enc`)<br>• Configuración, variables de entorno, túnel Cloudflare y tareas programadas de respaldo (`scripts/backup-wahlmirai.ps1`) |

---

## Diagramas del Proceso de Migración y Respaldo

### Diagrama A — Flujo Integral de Migración y Reversa (Rollback)

```mermaid
flowchart TD
    classDef headerBox fill:#1E3A5F,stroke:#1E3A5F,color:#FFFFFF,font-weight:bold
    classDef iceBox fill:#E8EEF5,stroke:#94A3B8,color:#1E293B
    classDef whiteBox fill:#FFFFFF,stroke:#1E3A5F,stroke-width:2px,color:#1E293B
    classDef warnBox fill:#FEF3C7,stroke:#D97706,color:#78350F
    classDef okBox fill:#ECFDF5,stroke:#059669,color:#064E3B

    Start["1. Notificación y Congelamiento<br/>(Ventana fuera de jornada electoral)"]:::whiteBox
    PreBackup["2. Respaldo Completo Pre-Migración<br/>scripts/backup-wahlmirai.ps1<br/>(db_*.7z + files_*.7z + verificación 7z t)"]:::headerBox
    Clean["3. Limpieza y Depuración en Origen<br/>Censo, correos, etapas y archivos .enc"]:::iceBox
    Prep["4. Preparación del Servidor Destino<br/>.NET 9.0 + MySQL 8.0 (utf8mb4) + 7-Zip"]:::iceBox
    Extract["5. Extracción y Traslado Seguro<br/>mysqldump --single-transaction + copia keys/ y App_Data/"]:::iceBox
    Load["6. Carga en Destino y Despliegue<br/>Importar SQL + restaurar keys/ + variables de entorno"]:::whiteBox
    Validate{"7. ¿Validación Exitosa?<br/>Conteos, FKs, Login, Descifrado .enc y API MAUI"}:::warnBox
    Cutover["8. Habilitación y Cambio de Túnel<br/>Apuntar Cloudflare Tunnel a destino + comunicar"]:::okBox
    Rollback["Plan de Reversa (Rollback)<br/>Detener destino, reactivar origen<br/>y restaurar respaldo previo"]:::warnBox

    Start --> PreBackup --> Clean --> Prep --> Extract --> Load --> Validate
    Validate -- "Sí (100% aprobado)" --> Cutover
    Validate -- "No (Falla crítica antes del límite)" --> Rollback
```

### Diagrama B — Flujo de Respaldo y Separación Criptográfica (Regla 3-2-1)

```mermaid
flowchart TD
    classDef headerBox fill:#1E3A5F,stroke:#1E3A5F,color:#FFFFFF,font-weight:bold
    classDef iceBox fill:#E8EEF5,stroke:#94A3B8,color:#1E293B
    classDef whiteBox fill:#FFFFFF,stroke:#1E3A5F,stroke-width:2px,color:#1E293B
    classDef okBox fill:#ECFDF5,stroke:#059669,color:#064E3B

    subgraph Trigger ["1. Disparador y Credenciales Protegidas"]
        Sched["Programador de Tareas Windows<br/>(Diario 02:00 AM / cada 1-2h en jornada electoral)<br/>scripts/backup-wahlmirai.ps1"]:::whiteBox
        Creds["C:\wahl-backup\ (NTFS restringido vía icacls)<br/>• 7zpass.txt (Cifrado DPAPI por usuario)<br/>• mysql.cnf (usuario 'backup' solo lectura)"]:::iceBox
        Sched --> Creds
    end

    subgraph Sources ["Activos Críticos en WahlMirai.Web"]
        DB["MySQL 8.0 / MariaDB<br/>wahl_mirai_db (17 tablas, 5 vistas)"]:::iceBox
        Keys["keys\<br/>Llaves XML Data Protection (AES-256)"]:::iceBox
        Uploads["App_Data\candidacy-uploads\<br/>Fotos, planes PDF y soportes (*.enc)"]:::iceBox
    end

    subgraph SplitCrypto ["2. Separación Criptográfica (2 Archivos Independientes)"]
        Dump["mysqldump --single-transaction<br/>--no-tablespaces --default-character-set=utf8mb4<br/>Temporal: db_YYYYMMDD_HHmm.sql"]:::iceBox
        ZipDB["7-Zip AES-256 (-mhe=on)<br/>db_YYYYMMDD_HHmm.7z<br/>+ Remove-Item *.sql (bloque finally)"]:::whiteBox
        ZipFiles["7-Zip AES-256 (-mhe=on)<br/>files_YYYYMMDD_HHmm.7z<br/>(keys\ + App_Data\, encabezados ocultos)"]:::whiteBox
        Dump --> ZipDB
    end

    subgraph VerifyAndStore ["3. Integridad, Copia Dual y Retención"]
        Verify["Verificación de Integridad (7z t)<br/>Valida db_*.7z y files_*.7z + tamaño >= 10 KB"]:::headerBox
        Local["Copia Local Secundaria<br/>D:\Backups\WahlMirai"]:::iceBox
        External["Copia Externa / Repo Git Privado<br/>E:\WahlMirai-backups / D:\Backups\WahlMirai-RemoteRepo"]:::iceBox
        Retention["Retención Automática (30 días local / 7 días Git)<br/>+ Bitácora en backup.log"]:::okBox

        Verify --> Local
        Verify --> External
        Local --> Retention
        External --> Retention
    end

    Creds --> Dump
    Creds --> ZipFiles
    DB --> Dump
    Keys --> ZipFiles
    Uploads --> ZipFiles
    ZipDB --> Verify
    ZipFiles --> Verify
```

---

## 2. Inventario de datos a migrar

La base de datos `wahl_mirai_db` (motor **InnoDB**, codificación **`utf8mb4` / `utf8mb4_unicode_ci`**) está compuesta por las siguientes **17 tablas**:

| Fuente / Tabla | Descripción | Volumen referencial | Formato | Criticidad |
| :--- | :--- | :--- | :--- | :--- |
| `users` | Cuentas de electores auto-registrados y cuentas administrativas (`ADMIN`, `SUPER_ADMIN`), con `document_hash` y `encrypted_document`. | ≈ 1.500 – 3.000 registros por vigencia | Tabla MySQL (InnoDB) | **Crítica** |
| `census_whitelist` | Lista blanca del censo escolar que autoriza el auto-registro (`document_hash`, `encrypted_document`, `claimed_at`). | ≈ 1.500 – 3.000 registros por vigencia | Tabla MySQL (InnoDB) | **Alta** |
| `votes` | Registro inmutable y anónimo de votos emitidos (`vote_hash` SHA-256, sin `user_id`, RN-3). | ≈ 1.000 – 5.000 registros por jornada | Tabla MySQL (InnoDB) | **Crítica** |
| `event_participations` | Control anti-duplicado de participación por usuario y elección (`uq_ep_user_event`, RN-3). | ≈ 1.000 – 5.000 registros por jornada | Tabla MySQL (InnoDB) | **Crítica** |
| `voting_events` | Procesos electorales configurados por etapas (`INSCRIPCION`, `PROPUESTAS`, `ACTIVA`, `FINALIZADA`, `ELIMINADO`). | ≈ 5 – 30 registros por vigencia | Tabla MySQL (InnoDB) | **Alta** |
| `candidates` | Candidaturas postuladas/aprobadas por elección, incluyendo voto en blanco (`is_white_vote`). | ≈ 20 – 150 registros por vigencia | Tabla MySQL (InnoDB) | **Alta** |
| `candidate_proposals` | Propuestas asociadas a cada candidatura. | ≈ 50 – 500 registros | Tabla MySQL (InnoDB) | **Media** |
| `candidacy_documents` | Metadatos y rutas hacia archivos `.enc` de fotos, planes de gobierno y soportes. | ≈ 40 – 300 registros | Tabla MySQL (InnoDB) | **Alta** |
| `audit_log` | Bitácora inmutable de auditoría de operaciones sensibles (logins, votos, cambios de estado, censo, RN-8). | ≈ 10.000 – 50.000 registros | Tabla MySQL (InnoDB) | **Alta** |
| `email_queue` | Cola progresiva de notificaciones por correo electrónico (OTP, alertas, recuperación). | ≈ 500 – 5.000 registros | Tabla MySQL (InnoDB) | **Media** |
| `pqr_tickets` | Solicitudes de ayuda, peticiones, quejas y reclamos (M08). | ≈ 50 – 300 registros | Tabla MySQL (InnoDB) | **Media** |
| `roles` | Catálogo de roles (`ELECTOR`, `ADMIN`, `SUPER_ADMIN`). | 3 registros | Tabla MySQL (InnoDB) | **Crítica** |
| `academic_years` | Vigencias o años académicos institucionales. | ≈ 1 – 10 registros | Tabla MySQL (InnoDB) | **Media** |
| `grades` | Catálogo de grados escolares habilitados. | ≈ 6 – 15 registros | Tabla MySQL (InnoDB) | **Alta** |
| `election_positions` | Catálogo de cargos electorales (Personero, Contralor, Representante, etc.). | ≈ 5 – 15 registros | Tabla MySQL (InnoDB) | **Media** |
| `position_requirements` | Requisitos configurados por cargo electoral. | ≈ 10 – 40 registros | Tabla MySQL (InnoDB) | **Baja** |
| `event_grades` | Relación de grados habilitados por cada elección. | ≈ 10 – 100 registros | Tabla MySQL (InnoDB) | **Alta** |

### 2.1 Otros elementos a migrar

Además de las 17 tablas, el traslado del sistema **WAHL-MIRAI** requiere migrar los siguientes objetos y activos críticos:

| Elemento | Descripción | Cantidad | Responsable |
| :--- | :--- | :--- | :--- |
| **Vistas SQL** | `vw_vote_counts`, `vw_active_census`, `vw_pending_whitelist`, `vw_pending_email_queue`, `vw_pending_candidacies`. | 5 vistas | Administrador de BD |
| **Procedimientos almacenados y disparadores** | La lógica transaccional, auditoría (`audit_log`) y transiciones de etapa residen en los servicios C# de `WahlMirai.Web` (EF Core). | 0 procedimientos / 0 triggers | Líder Técnico |
| **Usuarios y permisos de BD** | Cuenta aplicativa de mínimos privilegios (`wahlmirai_app`) y cuenta de respaldo de solo lectura (`'backup'@'localhost'` con `SELECT, SHOW VIEW, TRIGGER, LOCK TABLES`). | 2 usuarios | Administrador de BD |
| **Llaves Data Protection (`keys/`)** | Archivos XML en `WahlMirai.Web/keys/` (`DataProtection:KeysPath`) usados para descifrar `encrypted_document`, archivos `.enc` y tokens Bearer móviles. **Crítico: sin estas llaves los datos cifrados quedan irrecuperables.** | Carpeta completa (`keys/*.xml`) | Líder Técnico |
| **Archivos adjuntos cifrados (`App_Data/`)** | Fotos (`photo_*.enc`), planes de gobierno PDF (`plan_*.enc`) y soportes documentales (`doc_*.enc`) en `WahlMirai.Web/App_Data/candidacy-uploads/`. | ≈ 50 – 500 archivos (≈ 50 – 500 MB) | Soporte / Infraestructura |
| **Configuraciones del sistema** | `appsettings.json`, variables de entorno (`ConnectionStrings__WahlMiraiDb`, `EmailSettings__*`, `DataProtection__KeysPath`, `Institution__*`) y configuración del túnel Cloudflare. | 1 archivo base + variables de entorno | Líder Técnico |
| **Respaldos programados** | Script `scripts/backup-wahlmirai.ps1`, carpeta segura `C:\wahl-backup\` (`mysql.cnf`, `7zpass.txt` cifrado con DPAPI) y tarea en el Programador de Tareas de Windows (`WahlMirai-Backup-Diario`). | 1 script + 1 carpeta segura + 1 tarea | Administrador de BD |

### 2.2 Limpieza previa de los datos

Antes de ejecutar la extracción y carga hacia el entorno destino, se depuran los siguientes problemas de calidad en el origen:

| Problema detectado | Tabla / campo | Acción de depuración | Responsable | Estado |
| :--- | :--- | :--- | :--- | :--- |
| **Registros duplicados en censo o usuarios** | `census_whitelist.document_hash`, `users.document_hash` | Verificar que no existan documentos repetidos en importaciones CSV previas; conservar el registro reclamado/activo y depurar duplicados antes de exportar. | Administrador de BD | Completado |
| **Valores nulos o vacíos en correos obligatorios** | `users.contact_email`, `census_whitelist.contact_email` | Completar correos faltantes con coordinación académica para garantizar entrega de códigos OTP y recuperación de acceso. | Soporte / Coordinación | En proceso |
| **Inconsistencia en secuencia de etapas electorales** | `voting_events` (`registration_*`, `proposals_*`, `voting_*`) | Validar que todas las elecciones activas o programadas cumplan las restricciones `chk_ve_*_dates` y `chk_ve_stage_sequence`. | Líder Técnico | Completado |
| **Archivos adjuntos huérfanos o faltantes** | `candidacy_documents` vs `App_Data/candidacy-uploads/*.enc` | Contrastar las rutas registradas en BD contra los archivos físicos `.enc` y verificar que descifran con las llaves actuales de `keys/`. | Soporte / Desarrollador | Pendiente |
| **Formato inconsistente de nombres y grados** | `users.full_name`, `census_whitelist.full_name`, `grades.name` | Normalizar espacios sobrantes, codificación UTF-8 (`utf8mb4`) y caracteres especiales (`ñ`, tildes) antes de la exportación. | Desarrollador | Completado |

---

## 3. Estrategia de migración

| Atributo | Definición |
| :--- | :--- |
| **Tipo de estrategia** | **Total (Big Bang)** *(Opciones evaluadas: Total / Por fases / En paralelo)* |
| **Justificación** | El volumen de `wahl_mirai_db` y de los archivos `.enc` es moderado (generalmente < 1 GB en total) y cabe cómodamente dentro de una ventana de mantenimiento nocturna de 4 a 6 horas. Migrar de una sola vez evita operar dos instancias en paralelo, elimina el riesgo de votos divididos o duplicados en `votes` y `event_participations`, y mantiene la consistencia inmediata tanto para el portal web como para la app móvil `.NET MAUI`. |
| **Ventana de mantenimiento** | Fuera de jornada electoral activa (por ejemplo: sábado 10:00 p. m. a domingo 4:00 a. m., duración máxima 6 horas). |
| **Herramientas** | `scripts/backup-wahlmirai.ps1`, `mysqldump`, `mysql.exe`, `7-Zip (7z.exe)`, `robocopy` / `rsync`, `dotnet` (.NET 9.0), `curl` y navegador / app `.NET MAUI` para verificación. |
| **Fases (si aplica)** | No aplica: la migración es total en una sola ventana. Únicamente se realiza un ensayo previo completo en ambiente de pruebas (staging). |

### 3.1 Mapeo de datos

Dado que tanto el origen como el destino operan sobre **MySQL 8.0+ / MariaDB (`utf8mb4_unicode_ci`)** y **EF Core 9.0 (`Pomelo.EntityFrameworkCore.MySql`)**, el mapeo preserva los tipos exactos y garantiza la compatibilidad criptográfica y de dominio:

| Campo origen | Tipo origen | Campo destino | Tipo destino | Regla de transformación / preservación |
| :--- | :--- | :--- | :--- | :--- |
| `users.id` / `voting_events.id` | `INT UNSIGNED AUTO_INCREMENT` | `users.id` / `voting_events.id` | `INT UNSIGNED AUTO_INCREMENT` | Conservar exactamente los IDs originales y verificar el contador `AUTO_INCREMENT` tras la carga. |
| `users.document_hash` | `CHAR(64)` | `users.document_hash` | `CHAR(64)` | Copiar sin alterar (hash SHA-256 determinístico usado para login y búsqueda en móvil/web). |
| `users.encrypted_document` | `VARCHAR(500)` | `users.encrypted_document` | `VARCHAR(500)` | Copiar sin alterar; **requiere obligatoriamente** migrar la carpeta `keys/` original para poder descifrarlo. |
| `users.excluir_de_promocion` | `TINYINT(1)` | `users.excluir_de_promocion` | `TINYINT(1)` | Mantener `0` (`false`) y `1` (`true`) compatible con el mapeo booleano de EF Core (`bool`). |
| `users.status` | `ENUM('ACTIVO','INACTIVO','ELIMINADO','EGRESADO')` | `users.status` | `ENUM('ACTIVO','INACTIVO','ELIMINADO','EGRESADO')` | Preservar valores exactos; validar que no existan cadenas vacías o nulas. |
| `users.full_name` | `VARCHAR(150) utf8mb4` | `users.full_name` | `VARCHAR(150) utf8mb4` | Exportar e importar con `--default-character-set=utf8mb4` para preservar tildes y `ñ`. |
| `voting_events.*_date` / `*_time` | `DATE` / `TIME` | `voting_events.*_date` / `*_time` | `DATE` / `TIME` | Interpretar en zona horaria local institucional (`America/Bogota`) y validar `CHECK` de secuencia de etapas. |
| `votes.vote_hash` | `VARCHAR(64) UNIQUE` | `votes.vote_hash` | `VARCHAR(64) UNIQUE` | Copiar sin modificar; mantiene la inmutabilidad e integridad criptográfica del voto (RN-3). |
| `event_participations.user_id` | `INT UNSIGNED` (FK) | `event_participations.user_id` | `INT UNSIGNED` (FK) | Preservar llaves foráneas hacia `users(id)` y `voting_events(id)` y restricción única `uq_ep_user_event`. |

### 3.2 Cronograma de la migración

| Hito | Fecha prevista | Responsable | Estado |
| :--- | :--- | :--- | :--- |
| Inventario y análisis de tablas, vistas, `keys/` y `App_Data/` | T - 15 días | Líder Técnico | Completado |
| Limpieza y depuración previa de datos (censo, correos, `.enc`) | T - 7 días | Administrador de BD / Soporte | En proceso |
| Ensayo completo de migración y restauración en ambiente de pruebas | T - 5 días | Líder Técnico | Completado |
| Aviso de mantenimiento a usuarios y congelamiento de cambios en origen | T - 1 día (6:00 p. m.) | Soporte / Coordinación | Pendiente |
| Ejecución de la migración en ventana de mantenimiento | Día T (10:00 p. m.) | Líder Técnico / DBA | Pendiente |
| Validación integral (web, BD, descifrado y app móvil `.NET MAUI`) | Día T + 1 (2:00 a. m.) | Líder Técnico / Coordinación | Pendiente |
| Cierre del servidor origen y lecciones aprendidas | T + 30 días | Líder Técnico | Pendiente |

---

## 4. Procedimiento de migración

1. **Notificar a los usuarios y congelar cambios** en el sistema origen (no habilitar votaciones ni importaciones de censo durante la ventana).
2. **Realizar respaldo completo** del sistema origen ejecutando `scripts/backup-wahlmirai.ps1` y validar ambos archivos cifrados (`db_*.7z` y `files_*.7z`) con `7z t`.
3. **Preparar el ambiente destino**: instalar .NET 9.0 Hosting Bundle / SDK, MySQL 8.0+ (con `wahl_mirai_db` en `utf8mb4_unicode_ci`), 7-Zip y crear los usuarios de BD (`wahlmirai_app` y `'backup'@'localhost'`).
4. **Ejecutar la extracción de los datos** desde el origen usando `mysqldump --single-transaction --no-tablespaces --default-character-set=utf8mb4` y copiar las carpetas `keys/` y `App_Data/candidacy-uploads/`.
5. **Aplicar limpieza y verificación previa** de codificación UTF-8, integridad de `keys/*.xml` y conteo de archivos `.enc`.
6. **Cargar los datos en el sistema destino**: importar el dump SQL en `wahl_mirai_db`, desplegar los binarios de `WahlMirai.Web`, restaurar `keys/` y `App_Data/`, y configurar las variables de entorno.
7. **Validar la migración** ejecutando todas las pruebas de la sección 5 (web, BD, descifrado de documentos/PDF y app móvil `.NET MAUI`).
8. **Habilitar el sistema destino** redirigiendo el túnel de Cloudflare (`https://wahl-mirai.lat/`) hacia el nuevo Kestrel y comunicar la finalización.

### 4.1 Migración de la aplicación

| Componente | Origen | Destino | Acción requerida | Responsable |
| :--- | :--- | :--- | :--- | :--- |
| **Código fuente (`WahlMirai.Web` y `WahlMirai.Maui`)** | Repositorio GitHub (`main`) | Despliegue publicado (`dotnet publish`) en servidor destino | Compilar/publicar `WahlMirai.Web` en Release (`net9.0`); verificar que `WahlMirai.Maui` apunta a `https://wahl-mirai.lat/`. | Líder Técnico |
| **Configuración y variables de entorno** | `appsettings.json` + variables del servidor actual | `appsettings.json` + variables de entorno del servidor destino | Configurar `ConnectionStrings__WahlMiraiDb`, `EmailSettings__*`, `DataProtection__KeysPath` y `Institution__*`; no versionar secretos en Git. | Líder Técnico |
| **Dependencias y librerías** | NuGet (.NET 9.0) + Tailwind CSS v4.3.3 | NuGet (.NET 9.0) + `wwwroot/css/site.css` compilado | Restaurar paquetes (`dotnet restore`) y verificar generación de `site.css`. | Desarrollador |
| **Servidor web y túnel** | Kestrel local + Cloudflare Tunnel (origen) | Kestrel local + Cloudflare Tunnel (destino) | Configurar servicio Windows / Kestrel, habilitar `ForwardedHeaders` si aplica y apuntar el túnel Cloudflare al nuevo puerto local. | Soporte / Infraestructura |
| **Conexión a la base de datos** | MySQL 8.0+ origen (puerto `3306`) | MySQL 8.0+ destino (puerto `3306`) | Actualizar cadena de conexión con usuario de mínimos privilegios y verificar conectividad desde `WahlMirai.Web`. | Administrador de BD |
| **Pruebas de despliegue** | No aplica | Ambiente de pruebas (staging) | Desplegar, ejecutar `dotnet test` (`WahlMirai.Tests`) y probar flujos críticos antes de producción. | Analista de Pruebas |
| **Llaves y archivos adjuntos** | `keys/` y `App_Data/candidacy-uploads/` (origen) | `keys/` y `App_Data/candidacy-uploads/` (destino) | Copiar con `robocopy` / `7z x` preservando estructura exacta y verificar conteo y tamaño total. | Soporte / Infraestructura |

### 4.2 Roles y responsabilidades

| Rol | Responsable asignado | Responsabilidades |
| :--- | :--- | :--- |
| **Responsable de la migración** | Líder Técnico (Equipo WAHL-MIRAI) | Dirige la migración, autoriza la ejecución, verifica `keys/` y decide la activación de la reversa. |
| **Administrador de base de datos** | DBA / Encargado de Infraestructura | Prepara MySQL 8.0+, ejecuta `mysqldump` / carga, configura usuario `'backup'@'localhost'` y ejecuta respaldos/restauraciones. |
| **Desarrollador** | Desarrollador Backend / MAUI | Adapta configuraciones de `WahlMirai.Web`, valida endpoints `/api/mobile/*` y apoya la depuración de datos. |
| **Analista de soporte / pruebas** | Soporte Técnico | Ejecuta las pruebas funcionales (web y app `.NET MAUI`), verifica archivos `.enc` y envía comunicaciones. |
| **Usuario aprobador** | Coordinación Académica / Rectoría | Valida resultados funcionales del censo y procesos electorales y autoriza la habilitación del sistema. |

### 4.3 Plan de comunicación

| Momento | Mensaje | Destinatarios | Canal | Responsable |
| :--- | :--- | :--- | :--- | :--- |
| **Una semana antes** | Aviso de ventana de mantenimiento, fecha y horario en que el portal y la app móvil no estarán disponibles. | Estudiantes, docentes y administradores | Correo institucional y aviso en el portal web | Soporte Técnico |
| **Congelamiento de cambios** | Desde la hora de inicio no se realizan inscripciones, modificaciones de censo ni votaciones. | Administradores y coordinación | Correo y mensajería interna del equipo | Soporte Técnico |
| **Durante la migración** | Reporte de avance por hito cada 1–2 horas (respaldo, carga SQL, copia de `keys/`, validación). | Equipo técnico y coordinación | Canal interno del equipo técnico | Líder Técnico |
| **Al finalizar** | Sistema habilitado en `https://wahl-mirai.lat/` y disponibilidad de la app móvil `.NET MAUI`. | Todos los usuarios | Correo institucional y portal web | Soporte Técnico |
| **Si se activa la reversa** | Se mantiene el servidor origen sin pérdida de datos y se reprograma la ventana de migración. | Coordinación y usuarios | Correo y llamada directa a coordinación | Líder Técnico |

---

## 5. Validación de la migración

| Verificación | Criterio de aceptación | Resultado esperado / evidencia | Cumple |
| :--- | :--- | :--- | :--- |
| **Conteo de registros origen vs. destino** | 100 % coincide en las 17 tablas | `COUNT(*)` idéntico en `users`, `census_whitelist`, `voting_events`, `candidates`, `votes`, `event_participations` y `audit_log`. | ☐ |
| **Integridad referencial (llaves y relaciones)** | 0 registros huérfanos | Sin violaciones de FK entre `votes`, `event_participations`, `candidates`, `voting_events` y `users`. | ☐ |
| **Totales de control (escrutinio)** | Coinciden exactamente | La vista `vw_vote_counts` devuelve exactamente los mismos totales y porcentajes por candidato que el origen. | ☐ |
| **Muestra de registros y descifrado de documentos** | Sin diferencias ni errores de Data Protection | Al iniciar sesión con un elector y abrir paneles administrativos, `encrypted_document` se descifra correctamente usando `keys/`. | ☐ |
| **Prueba funcional web y app móvil (`.NET MAUI`)** | Casos críticos aprobados | `/api/mobile/health` responde `200 OK`; login en `WahlMirai.Maui`, listado de eventos (`/api/mobile/events`) y perfil funcionan correctamente. | ☐ |
| **Vistas SQL** | Se ejecutan sin errores | Las 5 vistas (`vw_vote_counts`, `vw_active_census`, `vw_pending_whitelist`, `vw_pending_email_queue`, `vw_pending_candidacies`) retornan datos válidos. | ☐ |
| **Usuarios y permisos de BD** | Cada rol accede solo a lo autorizado | `wahlmirai_app` opera la app; `'backup'@'localhost'` solo tiene permisos de lectura (`SELECT`, `SHOW VIEW`, `TRIGGER`, `LOCK TABLES`). | ☐ |
| **Archivos adjuntos cifrados (`.enc`)** | Conteo coincide y se descifran | El número de archivos en `App_Data/candidacy-uploads/` coincide 100 % y `GET /api/mobile/media` entrega fotos y planes PDF sin error `500`. | ☐ |
| **Prueba de respaldo en destino** | Respaldo cifrado exitoso | Ejecución manual de `scripts/backup-wahlmirai.ps1` termina en `OK <timestamp> (db + files verificados)` en `backup.log`. | ☐ |

---

## 6. Plan de reversa (rollback)

| Elemento | Especificación |
| :--- | :--- |
| **Condición de activación** | Fallas críticas en las pruebas funcionales, imposibilidad de descifrar `encrypted_document` / archivos `.enc` con `keys/`, o incumplimiento de cualquier criterio de la sección 5 que no pueda resolverse dentro de la ventana de mantenimiento. |
| **Tiempo máximo de decisión** | 2 horas antes del cierre de la ventana de mantenimiento (por ejemplo, 2:00 a. m. para ventana hasta las 4:00 a. m.). |
| **Pasos de reversa** | 1. Detener el servicio `WahlMirai.Web` en el servidor destino.<br>2. Apuntar nuevamente el túnel Cloudflare (`https://wahl-mirai.lat/`) hacia el servidor origen.<br>3. Si hubo modificación previa en el origen, restaurar el respaldo pre-migración (`db_*.7z` y `files_*.7z`).<br>4. Verificar `/api/mobile/health` y acceso web en origen.<br>5. Notificar a coordinación y usuarios. |

---

## 7. Plan de respaldo de datos

| Parámetro | Definición |
| :--- | :--- |
| **Objetivo de punto de recuperación (RPO)** | **24 horas** en operación ordinaria (respaldo diario a las 2:00 a. m.) y **1–2 horas** durante jornadas electorales activas (frecuencia aumentada en el Programador de Tareas). |
| **Objetivo de tiempo de recuperación (RTO)** | **4 horas** (tiempo estimado para aprovisionar prerrequisitos, extraer `files_*.7z` e importar `db_*.7z` en servidor de contingencia). |
| **Regla aplicada** | **3-2-1**: 3 copias de los datos (producción + respaldo local secundario + respaldo externo/fuera de sitio), en al menos 2 medios distintos, con 1 copia fuera del servidor principal. |

| Tipo de respaldo | Frecuencia | Hora / Disparador | Retención | Ubicación y formato |
| :--- | :--- | :--- | :--- | :--- |
| **Completo separado (BD + Archivos/Llaves)** | Diaria (ordinaria) | 02:00 a. m. (Task Scheduler) | 30 días (`$RetentionDays = 30`) | `D:\Backups\WahlMirai` (`db_YYYYMMDD_HHmm.7z` y `files_YYYYMMDD_HHmm.7z`) |
| **Refuerzo en jornada electoral** | Cada 1–2 horas | Durante etapa `ACTIVA` | 30 días | `D:\Backups\WahlMirai` + sincronización a `E:\WahlMirai-backups` |
| **Copia externa (USB / disco secundario)** | Diaria / tras cada ejecución | Automática al finalizar `7z t` | 30 días | `E:\WahlMirai-backups` (medio extraíble / fuera de línea tras jornada) |
| **Copia en repositorio Git privado local / fuera de sitio** | Diaria (opcional configurable) | Automática tras verificación | 7 días (`$GitRetentionDays = 7`) | `D:\Backups\WahlMirai-RemoteRepo` (o almacenamiento institucional en nube cifrado) |

### 7.1 Seguridad de los respaldos

- **Separación criptográfica obligatoria**: `scripts/backup-wahlmirai.ps1` genera `db_*.7z` (solo SQL) y `files_*.7z` (solo `keys/` y `App_Data/`) de forma independiente. Un archivo comprometido por separado no permite descifrar documentos ni archivos `.enc`.
- **Cifrado fuerte con encabezados ocultos**: ambos `.7z` se cifran con **AES-256** y `-mhe=on` (oculta incluso los nombres de archivo). El `.sql` temporal se elimina en un bloque `finally` incluso si ocurre un error.
- **Protección de credenciales en `C:\wahl-backup\`**: permisos NTFS restringidos vía `icacls` únicamente a `SYSTEM`, `Administrators` y la cuenta ejecutora; contraseña del `.7z` protegida con **DPAPI** (`7zpass.txt`) y cuenta MySQL `'backup'@'localhost'` limitada a solo lectura.
- **Custodia externa de la clave maestra**: la contraseña de los archivos `.7z` debe conservarse también en un gestor de contraseñas institucional o custodia física fuera del servidor (en caso de pérdida total del disco, DPAPI del servidor no existirá).

---

## 8. Procedimiento de restauración

1. **Identificar el incidente y seleccionar el respaldo válido** más reciente verificando la bitácora `D:\Backups\WahlMirai\backup.log` (línea `OK <timestamp> (db + files verificados)`).
2. **Autorizar la restauración** por parte del Líder Técnico / responsable del sistema.
3. **Preparar el servidor o ambiente controlado**: instalar `.NET 9.0 Hosting Bundle / SDK`, `MySQL 8.0+ / XAMPP` y `7-Zip`, y desplegar el código de `WahlMirai.Web` desde Git.
4. **Restaurar llaves Data Protection (`keys/`) y archivos cifrados (`App_Data/`)**:
   ```powershell
   & "C:\Program Files\7-Zip\7z.exe" x "E:\WahlMirai-backups\files_YYYYMMDD_HHmm.7z" -o"C:\WahlMirai\WahlMirai.Web"
   ```
5. **Restaurar la base de datos `wahl_mirai_db`** desde `db_YYYYMMDD_HHmm.7z` y eliminar el `.sql` temporal inmediatamente:
   ```powershell
   & "C:\Program Files\7-Zip\7z.exe" x "E:\WahlMirai-backups\db_YYYYMMDD_HHmm.7z" -o"C:\temp-restore"
   cmd.exe /c '"C:\xampp\mysql\bin\mysql.exe" -u root -p < C:\temp-restore\db_YYYYMMDD_HHmm.sql'
   Remove-Item "C:\temp-restore" -Recurse -Force
   ```
6. **Restaurar variables de entorno, habilitar el servicio y validar**: iniciar `WahlMirai.Web`, comprobar que un elector puede iniciar sesión, que una candidatura muestra su foto/plan PDF (certificando que `keys/` descifra `encrypted_document` y `.enc`) y registrar el evento en la bitácora.

### 8.1 Pruebas de restauración

| Fecha | Respaldo probado | Tiempo de restauración | Resultado | Responsable |
| :--- | :--- | :--- | :--- | :--- |
| Pre-jornada electoral (modelo) | `db_*.7z` + `files_*.7z` más reciente | ≤ 30 minutos (dentro del RTO de 4 h) | Exitoso; `7z t` sin errores y descifrado de `.enc` validado | Líder Técnico / DBA |
| Prueba mensual (modelo) | Respaldo completo semanal | ≤ 30 minutos | Exitoso; conteos de `votes` y `users` íntegros | Administrador de BD |

---

## 9. Bitácora de respaldos y migración

| Fecha | Actividad | Responsable | Resultado | Observaciones |
| :--- | :--- | :--- | :--- | :--- |
| 20/11/2026 | Configuración inicial de `scripts/backup-wahlmirai.ps1` y usuario `'backup'@'localhost'` | Líder Técnico | Exitoso | Permisos NTFS aplicados en `C:\wahl-backup\` con `icacls`. |
| 25/11/2026 | Ensayo de verificación de integridad (`7z t`) y prueba de restauración en entorno aislado | Administrador de BD | Exitoso | Restauración completa en ~20 min; descifrado de `keys/` verificado. |
| 01/12/2026 | Actualización de documentación de integración móvil (.NET MAUI) y manual de migración/respaldo | Equipo WAHL-MIRAI | Exitoso | Alineado con `WahlMirai.Web` (`net9.0`) y `WahlMirai.Maui` (`net10.0`). |

---

## 10. Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
| :--- | :--- | :--- | :--- |
| **Pérdida o no migración de la carpeta `keys/`** | Baja | **Crítico** | Sin `keys/`, `encrypted_document`, `.enc` y tokens móviles quedan irrecuperables. Incluir `keys/` en `files_*.7z` y validar su restauración antes de abrir el sistema. |
| **Pérdida o corrupción de `wahl_mirai_db`** | Baja | **Alto** | Respaldo previo obligatorio, verificación automática con `7z t` (tamaño ≥ 10 KB) y doble copia local + externa. |
| **Extravío de la contraseña de los `.7z` si falla el servidor (DPAPI)** | Baja | **Crítico** | Guardar copia de la clave maestra en gestor de contraseñas institucional o custodia física fuera del servidor. |
| **Tiempo de inactividad mayor al previsto** | Media | **Medio** | Ensayo previo en ambiente de pruebas y hora límite de decisión de reversa definida (2 h antes del cierre de ventana). |
| **Incompatibilidad de codificación UTF-8 o versión MySQL** | Media | **Medio** | Forzar `--default-character-set=utf8mb4` en `mysqldump` y verificar `utf8mb4_unicode_ci` en el destino. |
| **Datos sin depurar en censo o archivos `.enc` faltantes** | Media | **Medio** | Ejecutar checklist de limpieza previa (sección 2.2) antes de congelar cambios. |
| **Falta de comunicación con electores o docentes** | Baja | **Medio** | Aplicar el plan de comunicación (sección 4.3) con aviso una semana antes y al finalizar. |

---

## 11. Soporte posterior y cierre del sistema origen

| Actividad | Periodo | Responsable | Criterio / resultado |
| :--- | :--- | :--- | :--- |
| **Monitoreo intensivo del sistema destino** | 2 semanas posteriores a la migración | Líder Técnico / DBA | Revisión diaria de logs (`WahlMirai.Web/logs/`), `backup.log` y disponibilidad ≥ 99 %. |
| **Atención prioritaria de incidentes** | 2 semanas posteriores a la migración | Soporte Técnico | Incidentes críticos (login, votación, PDF/fotos `.enc`, app MAUI) atendidos en ≤ 30 min. |
| **Conservación del sistema origen en solo lectura** | 30 días posteriores a la migración | Administrador de BD | Disponible para consulta de auditoría sin aceptar nuevos votos ni cambios. |
| **Apagado y archivo del servidor origen** | Día 30 posterior a la migración | Líder Técnico | Respaldo final cifrado del origen archivado por 1 año fuera del sitio. |
| **Lecciones aprendidas y actualización documental** | Día 32 posterior a la migración | Equipo WAHL-MIRAI | Bitácora cerrada y actualización de manuales operativos. |

---

## Aprobaciones

| Rol | Nombre | Firma | Fecha |
| :--- | :--- | :--- | :--- |
| **Elaboró** | Equipo Técnico WAHL-MIRAI | | 01/12/2026 |
| **Revisó** | Líder Técnico / Coordinación Académica | | |
| **Aprobó** | Dirección / Rectoría Institucional | | |
