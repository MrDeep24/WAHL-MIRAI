# Manual de Usuario
## Sistema de Votaciones Digitales Estudiantiles (Wahl Mirai)
*Guía de uso del software para el usuario final (Electores, Candidatos y Administradores)*

---

## Control del Documento

### Metadatos del Documento
| Campo | Detalle |
| :--- | :--- |
| **Proyecto / Software** | Wahl Mirai — Sistema de Votaciones Digitales Estudiantiles |
| **Versión del documento** | 3.1 |
| **Fecha** | 28 de octubre de 2026 |
| **Elaborado por** | Equipo de Desarrollo de Software Wahl Mirai (SENA ADSO Ficha 228118) |
| **Revisado por** | Líder Técnico de Arquitectura y Auditoría Electoral |
| **Aprobado por** | Dirección de Tecnologías de la Información y Coordinación Electoral |

### Historial de Cambios
| Versión | Fecha | Descripción del cambio | Autor |
| :--- | :--- | :--- | :--- |
| **0.1** | 28/09/2026 | Borrador inicial: módulos de acceso, autenticación por documento y pantalla del elector. | Equipo de Desarrollo |
| **2.8** | 10/10/2026 | Incorporación de autopostulación, catálogo de cargos, requisitos y aprobación administrativa. | Equipo de Desarrollo |
| **3.0** | 20/10/2026 | Integración de auto-registro por lista blanca, código OTP, sesión única y roles jerárquicos. | Equipo de Desarrollo |
| **3.1** | 28/10/2026 | Versión oficial liberada: retroalimentación explícita censal, chatbot (M08) y escrutinio en vivo. | Equipo de Desarrollo |

---

## 1. Introducción

| Característica | Detalle |
| :--- | :--- |
| **Nombre del software** | Wahl Mirai — Sistema de Votaciones Digitales Estudiantiles |
| **Versión** | 3.1.0 |
| **¿Para qué sirve?** | Plataforma institucional digital para gestionar procesos electorales escolares de forma transparente, ágil y segura: auto-registro mediante lista blanca del censo escolar con validación OTP, postulación y verificación de candidaturas, votación electrónica secreta con voto único inalterable, escrutinio automatizado en tiempo real vía WebSockets/SignalR y soporte al usuario asistido por chatbot interactivo y PQRS, sin requerir urnas físicas ni conteos manuales. |
| **Dirigido a** | **Usuarios finales según su rol:**<br>• **Electores:** Estudiantes de la institución habilitados en el censo para consultar propuestas, seguir comicios y emitir su voto.<br>• **Candidatos:** Estudiantes que se autopostulan formalmente, cargan sus propuestas de gobierno y soportes documentales de elegibilidad.<br>• **Administradores:** Docentes y directivos que cargan el censo escolar, configuran elecciones y auditan candidaturas.<br>• **Súper Administradores:** Coordinadores generales encargados de la gestión jerárquica de cuentas directivas y auditoría global. |

---

## 2. Requisitos para Usar el Sistema

* **Dispositivo y navegador compatibles:** Computador de escritorio, portátil, tableta o teléfono inteligente con Google Chrome, Microsoft Edge, Mozilla Firefox (últimas 2 versiones) o Apple Safari 16+. JavaScript y Cookies habilitadas. Lector de PDF recomendado para visualización de planes de gobierno y actas.
* **Conexión a internet / red escolar:** Conexión estable de 2 Mbps o superior, o conexión a la red de área local (LAN/Wi-Fi) del colegio. No requiere instalación de programas adicionales.
* **Credenciales de acceso del Elector:** Número de documento de identidad oficial registrado en el censo institucional y contraseña personal establecida durante el auto-registro.
* **Credenciales de Administradores:** Número de documento institucional y contraseña maestra provista por la coordinación escolar.

---

## 3. Acceso al Sistema

### 3.1 Flujo de Auto-registro de Nuevos Electores (Lista Blanca)
1. Ingrese a la dirección oficial del sistema y presione **«Crear mi cuenta (Auto-registro)»** (`/Auth/SelfRegister`).
2. Digite su número de documento de identidad oficial (sin puntos ni guiones) y pulse **«Validar documento»**.
3. El sistema verificará la Lista Blanca escolar. Si figura en ella, mostrará su identidad y correo de contacto de forma enmascarada (ej. `a***z@colegio.edu.co`).
4. Se despachará un código OTP temporal de 6 dígitos a su correo.
5. Ingrese el código OTP en la casilla de verificación (temporizador de 60 segundos para reenvío).
6. Defina su contraseña personal segura (mínimo 8 caracteres, mayúscula, minúscula, número y símbolo). Su cuenta quedará activa inmediatamente.

### 3.2 Inicio de Sesión Ordinario
1. Ingrese su número de documento en el campo **Número de Documento**.
2. Escriba su contraseña personal.
3. Presione el botón **«Iniciar Sesión»** (`/Auth/Login`). El sistema validará su rol y lo redirigirá a su panel de control.

### 3.3 Recuperación de Contraseña Olvidada
1. Haga clic en **«¿Olvidó su contraseña? Recuperar acceso»** (`/RecuperacionAcceso/Solicitar`).
2. Ingrese su número de documento de identidad y pulse **«Enviar enlace de recuperación»**.
3. Recibirá en su correo un enlace con un token seguro de un solo uso válido por 30 minutos.
4. Abra el enlace y establezca su nueva contraseña.

> 🔒 **Mecanismo de Seguridad:** Tras 5 intentos fallidos consecutivos de contraseña, la cuenta se bloquea preventivamente por 15 minutos. Las solicitudes de recuperación poseen un temporizador de protección en memoria de 5 minutos por documento.

---

## 4. Conociendo la Pantalla Principal

| Elemento de la Interfaz | Descripción y Funcionalidad |
| :--- | :--- |
| **1. Barra de Navegación** | Accesos rápidos a Inicio, Elecciones Activas, Mis Postulaciones, Resultados en Vivo, PQRS y Administración. |
| **2. Selector de Idioma (i18n)** | Permite alternar instantáneamente entre Español (ES), Inglés (EN), Francés (FR), Alemán (DE), Japonés (JA) y Chino Simplificado (ZH). |
| **3. Badges de Etapa Electoral** | Insignias que identifican la fase activa: `INSCRIPCIÓN` (amarillo), `PROPUESTAS` (azul), `VOTACIÓN` (verde) y `FINALIZADA` (gris). |
| **4. Menú de Usuario y Perfil** | Muestra el nombre, rol y grado. Da acceso a «Mi Perfil» (cambio de clave y correo) y al botón «Cerrar Sesión». |
| **5. Tarjetas de Elección** | Bloques centrales con el nombre de la elección, fecha límite, estado de sufragio y botón de acción («Ir a Votar» o «Voto Registrado»). |

---

## 5. Funcionalidades del Sistema

### 5.1 Auto-registro en Lista Blanca y Activación de Cuenta
* **¿Para qué sirve?** Permitir a los estudiantes del censo institucional activar su cuenta de forma autónoma mediante código OTP.
* **¿Quién puede usarla?** Estudiantes en Lista Blanca no registrados previamente.
* **Pasos:**
  1. Acceda a `/Auth/SelfRegister`.
  2. Digite su documento y confirme el correo institucional enmascarado.
  3. Digite el código OTP recibido por correo.
  4. Defina su contraseña personal y confirme el registro.

### 5.2 Consulta de Elecciones y Etapas Cronológicas
* **¿Para qué sirve?** Explorar los comicios programados para su grado y consultar las fechas de cada etapa.
* **¿Quién puede usarla?** Todos los electores y administradores.
* **Pasos:**
  1. Revise la lista de elecciones en el panel principal.
  2. Identifique el cargo y la etapa actual.
  3. En etapa `PROPUESTAS` descargue los planes de gobierno; en etapa `VOTACIÓN` ingrese al tarjetón.

### 5.3 Autopostulación de Candidaturas y Carga de Requisitos
* **¿Para qué sirve?** Permitir a estudiantes postularse a un cargo electoral adjuntando propuesta y certificados.
* **¿Quién puede usarla?** Electores habilitados para el cargo durante la etapa de Inscripción.
* **Pasos:**
  1. Haga clic en **«Postularme a Candidato»** en la elección en etapa de inscripción.
  2. Ingrese su Lema de Campaña.
  3. Adjunte su Plan de Gobierno en formato PDF (máximo 5 MB).
  4. Adjunte los certificados requeridos por el cargo (ej. certificado de matrícula de grado 11°).
  5. Presione **«Enviar Postulación para Aprobación»**.

### 5.4 Ejercicio del Voto Digital y Tarjetón Interactivo
* **¿Para qué sirve?** Emitir el sufragio secreto, seguro e inalterable mediante tarjetón digital con confirmación modal.
* **¿Quién puede usarla?** Electores habilitados que no hayan votado en la elección activa.
* **Pasos:**
  1. Haga clic en **«Ir a Votar»** en la tarjeta de la elección en votación.
  2. Seleccione la tarjeta de su candidato preferido o la casilla de **Voto en Blanco**.
  3. En la ventana modal de confirmación, verifique su selección.
  4. Haga clic en **«Confirmar y Emitir Voto»**. Su voto se almacena encriptado y el sistema bloquea cualquier segundo sufragio.

### 5.5 Escrutinio y Resultados en Tiempo Real (SignalR)
* **¿Para qué sirve?** Monitorear en vivo la participación y distribución de votos sin recargar la página.
* **¿Quién puede usarla?** Electores, candidatos, docentes y administradores.
* **Pasos:**
  1. Ingrese a **«Resultados en Vivo»** (`/Results/Index/{id}`).
  2. Observe el porcentaje de participación del censo y los votos emitidos.
  3. Consulte el líder parcial y los gráficos dinámicos de barras por candidato y voto en blanco.

### 5.6 Parametrización de Elecciones, Cargos y Etapas (Administrador)
* **¿Para qué sirve?** Crear y configurar elecciones, asociándolas a cargos, requisitos, grados y ventanas cronológicas.
* **¿Quién puede usarla?** Administrador y Súper Administrador.
* **Pasos:**
  1. Diríjase a `/AdminEvents` y pulse **«Nueva Elección»**.
  2. Seleccione el Cargo Electoral y configure los grados habilitados.
  3. Fije las fechas de apertura y cierre de Inscripción, Propuestas y Votación.
  4. Presione **«Guardar Elección»**.

### 5.7 Carga y Gestión del Censo Escolar — Lista Blanca (Administrador)
* **¿Para qué sirve?** Importar la nómina estudiantil oficial autorizada para auto-registrarse y votar.
* **¿Quién puede usarla?** Administrador y Súper Administrador.
* **Pasos:**
  1. Ingrese a `/AdminCensus`.
  2. Descargue la plantilla de estructura (Documento, Nombre, Grado, Correo Preautorizado).
  3. Pulse **«Cargar Archivo CSV / Excel»** y seleccione el archivo.
  4. Verifique la auditoría: total de habilitados, cuentas activadas y pendientes.

### 5.8 Revisión y Aprobación de Candidaturas (Administrador)
* **¿Para qué sirve?** Auditar planes de gobierno y soportes para habilitar a los candidatos en el tarjetón.
* **¿Quién puede usarla?** Administrador y Súper Administrador.
* **Pasos:**
  1. Ingrese a `/AdminCandidates`.
  2. Abra la postulación y revise el plan de gobierno PDF y soportes.
  3. Seleccione **«Aprobar Candidatura»**, **«Aprobar con Excepción»** (con justificación obligatoria) o **«Rechazar Candidatura»** (con motivo obligatorio).

### 5.9 Gestión Jerárquica de Cuentas (Súper Administrador)
* **¿Para qué sirve?** Crear y administrar cuentas docentes/directivas con asignación de cargo institucional.
* **¿Quién puede usarla?** Exclusivo Súper Administrador.
* **Pasos:**
  1. Ingrese a `/AdminAccounts`.
  2. Pulse **«Nuevo Administrador»**, diligencie documento, nombre, correo y Cargo Institucional.
  3. Asigne el rol (`ADMIN` o `SUPER_ADMIN`). El sistema prohíbe la autoeliminación de la cuenta en uso.

### 5.10 Chatbot Asistente de Ayuda y PQRS (M08)
* **¿Para qué sirve?** Resolver dudas comunes mediante asistente por reglas y radicar tickets formales de PQRS.
* **¿Quién puede usarla?** Todos los usuarios.
* **Pasos:**
  1. Pulse el botón flotante **«💬 Ayuda»** o vaya a `/Pqr`.
  2. Seleccione preguntas guiadas (voto, postulación, censo, contraseña).
  3. Si requiere escalamiento, presione **«Crear Ticket PQRS»** y conserve su código de radicado.

### 5.11 Autogestión de Perfil y Cambio de Contraseña
* **¿Para qué sirve?** Actualizar el correo de contacto y cambiar la clave en un flujo seguro de dos pasos.
* **¿Quién puede usarla?** Todos los usuarios autenticados.
* **Pasos:**
  1. Ingrese a **«Mi Perfil»** (`/Profile`).
  2. Actualice su correo de contacto y guarde cambios.
  3. Para cambiar clave: ingrese contraseña actual (Paso 1) y luego defina la nueva clave de 8+ caracteres con símbolos (Paso 2).

---

## 6. Mensajes y Errores Frecuentes

| Mensaje en pantalla | ¿Qué significa? | ¿Qué debo hacer? |
| :--- | :--- | :--- |
| **Credenciales inválidas o contraseña incorrecta** | Documento no existe o la contraseña no coincide. | Verifique que digitó solo números sin puntos. Revise mayúsculas o use «Recuperar acceso». |
| **Documento no registrado en el censo escolar** | El documento no figura en la Lista Blanca cargada por el colegio. | Acérquese a secretaría académica o coordinación electoral para validar su matrícula en el censo. |
| **El documento ya completó su auto-registro** | Ya existe una cuenta creada para ese número de documento. | Inicie sesión directamente con su contraseña. Si no la recuerda, use «Recuperar acceso». |
| **Código OTP incorrecto o expirado** | El código no coincide o superó el tiempo de validez. | Espere los 60 segundos del temporizador y pulse «Reenviar OTP». Ingrese el código más reciente. |
| **Cuenta bloqueada temporalmente por seguridad** | Se superaron 5 intentos fallidos consecutivos de contraseña. | Espere 15 minutos para el desbloqueo automático o use «Recuperar acceso» para cambiar la clave. |
| **Su sesión ha expirado por inactividad** | La sesión caducó tras 20 minutos de inactividad. | Vuelva a iniciar sesión. Los votos emitidos previamente quedan guardados de forma permanente. |
| **Usted ya ha registrado su voto en este proceso** | Ya se ejerció el voto para esta elección (regla de Voto Único RN-5). | El sistema prohíbe el voto duplicado. Puede seguir el escrutinio en «Resultados en Vivo». |
| **La elección no se encuentra en etapa de votación** | El proceso está en etapa de Inscripción, Propuestas o ya cerró. | Verifique el cronograma oficial de la institución para conocer la hora de votación. |
| **El archivo excede el tamaño máximo (5 MB)** | El PDF o imagen supera los 5 Megabytes permitidos. | Comprima el archivo PDF utilizando una herramienta web o reduzca la calidad de las imágenes. |
| **Formato de archivo no admitido** | Extensión de archivo diferente a .pdf, .jpg o .png. | Convierta su documento a formato PDF estándar o imagen antes de subirlo. |
| **Acceso denegado / Sin permisos suficientes (403)** | Su rol no tiene autorización para acceder a funciones administrativas. | Verifique que navega en la sección de su rol. Si requiere permisos docentes, consulte al Súper Admin. |

---

## 7. Preguntas Frecuentes (FAQ)

1. **¿Cómo creo mi cuenta si soy estudiante nuevo?**  
   Si está matriculado, su documento ya figura en la Lista Blanca. Ingrese a «Crear mi cuenta (Auto-registro)», valide su documento, introduzca el código OTP enviado a su correo y defina su clave.
2. **¿Puedo votar desde mi teléfono celular o tableta?**  
   Sí. Wahl Mirai cuenta con diseño responsivo completo y funciona en cualquier navegador móvil sin instalar aplicaciones.
3. **¿Alguien puede saber por quién voté?**  
   No. El voto es estrictamente secreto y anónimo, resguardado mediante algoritmos de hashing criptográfico unidireccional.
4. **¿Puedo cambiar o anular mi voto tras confirmarlo?**  
   No. Por seguridad y equidad democrática, una vez confirmado el sufragio en la ventana modal, este queda asentado de forma irrevocable.
5. **¿Qué ocurre si gana el Voto en Blanco?**  
   Es una opción plenamente válida. Si obtiene mayoría absoluta, la reglamentación institucional ordena repetir los comicios con nuevos aspirantes.
6. **¿Cómo me postulo para Personero o Contralor?**  
   Durante la etapa de Inscripción, ingrese a la elección y pulse «Postularme a Candidato». Adjunte su lema, Plan de Gobierno en PDF y certificados exigidos.
7. **¿Por qué mi candidatura no aparece aún en el tarjetón?**  
   Toda postulación queda en estado «Pendiente» hasta que el Comité Electoral o Administrador verifique los requisitos y la apruebe.
8. **¿Dónde consulto las propuestas de campaña?**  
   En la etapa de «Consulta de Propuestas», pulse «Ver Propuestas» en la tarjeta de la elección para descargar los planes de gobierno.
9. **¿Cómo cambio mi contraseña o correo de notificaciones?**  
   Despliegue el menú superior con su nombre, ingrese a «Mi Perfil» y use las opciones de cambio de contraseña o actualización de correo.
10. **¿Qué hago si no tengo acceso a mi correo institucional?**  
    Acérquese de forma presencial ante la coordinación escolar para validar su identidad y actualizar su correo en la Lista Blanca.

---

## 8. Buenas Prácticas y Seguridad

* **Confidencialidad absoluta:** Su documento y contraseña son intransferibles. Nadie del personal docente o directivo le solicitará su clave.
* **Voto libre e individual:** Ejerza su voto de forma autónoma, sin presiones de terceros ni permitiendo que manipulen su pantalla.
* **Cierre de sesión obligatorio:** Al utilizar computadores de salas de sistemas o dispositivos compartidos, cierre su sesión antes de retirarse.
* **Verificación de URL:** Compruebe que la dirección en el navegador comience por el dominio o protocolo oficial institucional.
* **Contraseñas seguras:** Utilice al menos 8 caracteres combinando mayúsculas, minúsculas, números y símbolos especiales.
* **Reporte de anomalías:** Si observa incongruencias censales o fallas, notifíquelo de inmediato mediante el módulo de PQRS.

---

## 9. Glosario de Términos

| Término | Definición Conceptual |
| :--- | :--- |
| **Censo Escolar** | Nómina consolidada de estudiantes formalmente matriculados con derecho a sufragio. |
| **Lista Blanca (Whitelist)** | Mecanismo de validación previa que autoriza el auto-registro seguro mediante documento y correo preautorizado. |
| **Elector** | Estudiante habilitado para ejercer el voto en las elecciones correspondientes a su grado. |
| **Candidato** | Estudiante postulado a un cargo electoral con plan de gobierno y aprobación oficial. |
| **Cargo Electoral** | Dignidad en disputa (ej. Personero, Contralor, Representante de Curso). |
| **Plan de Gobierno** | Documento oficial en PDF con las metas, propuestas y compromisos del candidato. |
| **Etapa de Inscripción** | Ventana cronológica para la radicación de autopostulaciones estudiantiles. |
| **Etapa de Propuestas** | Periodo de divulgación y conocimiento de los planes de gobierno antes del sufragio. |
| **Etapa de Votación** | Horario oficial habilitado para la emisión de los votos en la urna digital. |
| **Tarjetón Digital** | Interfaz visual interactiva con candidatos, números, fotos y casilla de voto en blanco. |
| **Voto en Blanco** | Opción democrática que manifiesta el desacuerdo con los aspirantes postulados. |
| **Voto Único** | Principio criptográfico que impide emitir más de un sufragio por elector en un mismo proceso. |
| **Código OTP** | Clave temporal de un solo uso despachada al correo para verificar la identidad en el auto-registro. |
| **SignalR / WebSockets** | Mecanismo de comunicación en tiempo real que refresca el escrutinio en vivo instantáneamente. |

---

## 10. Soporte y Canales de Atención

| Canal / Parámetro | Detalle Institucional |
| :--- | :--- |
| **Correo / Teléfono / Canal Virtual** | • **Correo Institucional:** soporte.elecciones@colegio.edu.co<br>• **PBX Telefónico:** (601) 555-0199, Ext. 104 (Comité Electoral Escolar)<br>• **Portal Virtual / Chatbot:** Módulo de Ayuda y PQRS (`/Pqr`) |
| **Horario de Atención** | • **Jornada Ordinaria:** Lunes a viernes de 7:00 a 16:30 hrs (Hora de Colombia, UTC-5)<br>• **Jornada Electoral:** Atención y soporte presencial continuo en sala de sistemas durante toda la votación. |
| **Información a la Mano** | • Número de documento de identidad del estudiante.<br>• Nombre completo y grado escolar.<br>• Descripción puntual de la solicitud o incidencia.<br>• Captura de pantalla legible en caso de mensaje de error. |
