using System.Globalization;

namespace WahlMirai.Maui.Services;

// Administrador de internacionalización (Español / Inglés) persistente y seguro para trimming/AOT
public static class AppStrings
{
    private const string PreferenceKey = "app_language";

    public static string CurrentLanguage { get; private set; } = ResolveInitialLanguage();
    public static bool IsEnglish => CurrentLanguage == "en";

    public static event EventHandler? LanguageChanged;

    private static string ResolveInitialLanguage()
    {
        var saved = Preferences.Default.Get(PreferenceKey, string.Empty);
        if (saved is "es" or "en")
            return saved;

        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("en", StringComparison.OrdinalIgnoreCase)
            ? "en"
            : "es";
    }

    public static void SetLanguage(string lang)
    {
        var normalized = lang.Equals("en", StringComparison.OrdinalIgnoreCase) ? "en" : "es";
        if (CurrentLanguage == normalized)
            return;

        CurrentLanguage = normalized;
        Preferences.Default.Set(PreferenceKey, normalized);
        LanguageChanged?.Invoke(null, EventArgs.Empty);
    }

    public static void ToggleLanguage() => SetLanguage(IsEnglish ? "es" : "en");

    private static string T(string es, string en) => IsEnglish ? en : es;

    // Comunes / Errores / Sesión
    public static string AppTitle => "WAHL MIRAI";
    public static string AppSubtitle => T("Sistema de Votación Estudiantil", "Student Voting System");
    public static string Ok => T("Aceptar", "OK");
    public static string Retry => T("Reintentar", "Retry");
    public static string Cancel => T("Cancelar", "Cancel");
    public static string SessionExpiredTitle => T("Sesión expirada", "Session expired");
    public static string SessionExpiredBody => T(
        "Su sesión ha expirado. Por favor inicie sesión de nuevo.",
        "Your session has expired. Please sign in again.");
    public static string SessionExpiredRuntime => T("La sesión ha expirado.", "Your session has expired.");
    public static string SessionExpiredDuringDocument => T(
        "Tu sesión expiró mientras se cargaba el documento.",
        "Your session expired while loading the document.");

    // Red / API
    public static string InvalidCredentials => T(
        "Documento o contraseña incorrectos, o cuenta inactiva.",
        "Incorrect document or password, or inactive account.");
    public static string TooManyLoginAttempts => T(
        "Demasiados intentos de inicio de sesión. Espera un minuto.",
        "Too many login attempts. Please wait a minute.");
    public static string ServerError(int code) => T($"Error del servidor ({code}).", $"Server error ({code}).");
    public static string EmptyServerResponse => T("Respuesta vacía del servidor.", "Empty server response.");
    public static string EventsLoadError(int code) => T(
        $"No se pudieron cargar las votaciones ({code}).",
        $"Could not load elections ({code}).");
    public static string EventLoadError(int code) => T(
        $"No se pudo cargar la votación ({code}).",
        $"Could not load election ({code}).");
    public static string EventNotFound => T("Votación no encontrada.", "Election not found.");
    public static string InvalidEventId => T("Identificador de votación inválido.", "Invalid election identifier.");
    public static string InvalidCandidateId => T("Identificador de candidato inválido.", "Invalid candidate identifier.");
    public static string VoteFailed => T("No fue posible registrar tu voto.", "Could not record your vote.");
    public static string VoteSuccessDefault => T(
        "¡Tu voto ha sido registrado exitosamente!",
        "Your vote has been recorded successfully!");
    public static string InvalidDocumentUrl => T("La URL del documento no es válida.", "The document URL is invalid.");
    public static string DocumentDownloadError(int code) => T(
        $"No se pudo descargar el documento ({code}).",
        $"Could not download the document ({code}).");
    public static string PdfSizeLimitExceeded => T(
        "El archivo PDF excede el tamaño máximo permitido de 10 MB.",
        "The PDF file exceeds the maximum allowed size of 10 MB.");
    public static string HostNotFound(Uri baseUri) => T(
        $"No se pudo conectar con el servidor ({baseUri}). Verifica tu conexión a internet o el túnel de Cloudflare.",
        $"Could not connect to the server ({baseUri}). Check your internet connection or Cloudflare tunnel.");
    public static string SslError => T(
        "Error de seguridad SSL/TLS al conectar con el dominio.",
        "SSL/TLS security error when connecting to the domain.");
    public static string NetworkError => T(
        "Error de red al comunicarse con el servidor. Verifica tu conexión.",
        "Network error communicating with the server. Check your connection.");
    public static string TimeoutError => T(
        "El servidor tardó demasiado en responder. Intenta nuevamente.",
        "The server took too long to respond. Please try again.");
    public static string UnexpectedCommError => T(
        "Error inesperado de comunicación.",
        "Unexpected communication error.");

    // Login
    public static string DocumentLabel => T("Número de documento", "Document number");
    public static string DocumentPlaceholder => T("Ej: 1001234567", "Ex: 1001234567");
    public static string PasswordLabel => T("Contraseña", "Password");
    public static string SignInButton => T("Acceder al sistema", "Sign in");
    public static string FillAllFields => T("Por favor ingrese todos los campos", "Please fill in all fields");

    // Lista de Votaciones
    public static string VotingsTitle => T("Votaciones", "Elections");
    public static string VotingsSubtitle => T("Participa en las votaciones activas", "Participate in active elections");
    public static string FilterActive => T("Activas", "Active");
    public static string FilterResults => T("Resultados", "Results");
    public static string OfflineCacheTitle => T("Sin conexión: copia local", "Offline: local copy");
    public static string OfflineListBody => T(
        "Puedes consultar las votaciones guardadas. Para emitir un voto necesitas conexión.",
        "You can browse saved elections. An internet connection is required to vote.");
    public static string EmptyResults => T(
        "No has participado en ninguna votación.",
        "You haven't participated in any election yet.");
    public static string EmptyActive => T("No hay votaciones activas", "No active elections");
    public static string StatusAlreadyVoted => T("Ya votaste ✓", "Voted ✓");
    public static string StatusActive => T("En curso", "Active");
    public static string StatusScheduled => T("Programada", "Scheduled");
    public static string StatusRegistration => T("Inscripción", "Registration");
    public static string StatusProposals => T("Propuestas", "Proposals");
    public static string StatusEnded => T("Finalizada", "Ended");
    public static string ActionViewResults => T("Ver resultados", "View results");
    public static string ActionViewProposals => T("Ver propuestas", "View proposals");
    public static string ActionVote => T("Votar", "Vote");
    public static string ActionComingSoon => T("Próximamente", "Coming soon");

    public static string FormatTimeDisplay(VotingItem item)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var (stamp, prefix) = item.Status switch
        {
            nameof(VotingStatus.PROGRAMADA) => (item.RegistrationStartDate, T("Inscripciones inician en", "Registration starts in")),
            nameof(VotingStatus.INSCRIPCION) => (item.RegistrationEndDate, T("Inscripciones cierran en", "Registration closes in")),
            nameof(VotingStatus.PROPUESTAS) => (item.ProposalsEndDate, T("Propuestas cierran en", "Proposals close in")),
            nameof(VotingStatus.ACTIVA) => (item.VotingEndDate, T("Votación cierra en", "Voting closes in")),
            _ => (item.VotingEndDate, "")
        };
        if (string.IsNullOrEmpty(prefix))
        {
            var dateStr = DateTimeOffset.FromUnixTimeMilliseconds(stamp).ToLocalTime().ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            return T($"Finalizó el {dateStr}", $"Ended on {dateStr}");
        }
        var hoursTotal = Math.Max(0, (stamp - now) / 3_600_000);
        return hoursTotal >= 24
            ? $"{prefix} {hoursTotal / 24}d {hoursTotal % 24}h"
            : $"{prefix} {hoursTotal}h";
    }

    public static string FormatExtraOptions(int hiddenCount) => IsEnglish
        ? $"+{hiddenCount} {(hiddenCount == 1 ? "additional option" : "additional options")}"
        : $"+{hiddenCount} {(hiddenCount == 1 ? "opción adicional" : "opciones adicionales")}";

    public static string FormatTotalCast(int totalVotes) => IsEnglish
        ? $"Total cast: {totalVotes} {(totalVotes == 1 ? "vote" : "votes")}"
        : $"Total emitidos: {totalVotes} voto(s)";

    public static string FormatWinnerCardBanner(Candidate winner, int totalVotes)
    {
        var pct = totalVotes > 0 ? (int)((winner.Votes * 100f) / totalVotes) : 0;
        return IsEnglish
            ? $"Winner: {winner.Name} • {winner.Votes} votes ({pct}%)"
            : $"Ganador: {winner.Name} • {winner.Votes} votos ({pct}%)";
    }

    public static string FormatTieCardBanner(int votes) => IsEnglish
        ? $"Tie for 1st place ({votes} votes)"
        : $"Empate técnico en 1° lugar ({votes} votos)";

    public static string FinalizedNoVotesCard => T(
        "Proceso finalizado sin votos registrados",
        "Process ended with no votes recorded");

    // Detalle de Votación
    public static string DetailTitle => T("Detalle de Votación", "Election Details");
    public static string DetailLoadingButton => T("Cargando votación...", "Loading election...");
    public static string DetailSubtitleVoted => T(
        "Ya registraste tu voto. Resultados actuales:",
        "You have already voted. Current results:");
    public static string DetailSubtitleFinalized => T(
        "Resultados finales del proceso:",
        "Final election results:");
    public static string DetailSubtitleProposals => T(
        "Consulta las propuestas antes de la votación:",
        "Review proposals before voting opens:");
    public static string DetailSubtitleNotActive => T(
        "Esta votación aún no está habilitada para votar.",
        "This election is not open for voting yet.");
    public static string DetailSubtitleChooseTopic => T(
        "Selecciona una opción para votar:",
        "Select an option to vote:");
    public static string DetailSubtitleChooseCandidate => T(
        "Selecciona tu candidato para votar:",
        "Select your candidate to vote:");
    public static string OfflineDetailTitle => T("Sin conexión: mostrando copia local", "Offline: showing local copy");
    public static string OfflineDetailBody => T(
        "La votación se puede consultar, pero no se puede emitir un voto sin conexión.",
        "You can inspect this election, but voting requires an internet connection.");
    public static string WhiteVoteSubtitle => T("Opción institucional de neutralidad", "Neutral institutional option");
    public static string PillWinner => T("Ganador", "Winner");
    public static string PillTie => T("Empate", "Tie");
    public static string PillSelected => T("Elegido", "Selected");
    public static string ViewGovernmentPlan => T("Ver plan de gobierno", "View government plan");
    public static string ResultsLabel => T("Resultados:", "Results:");
    public static string FormatCandidateVotes(int pctInt, int votes) => IsEnglish
        ? $"{pctInt}% ({votes} {(votes == 1 ? "vote" : "votes")})"
        : $"{pctInt}% ({votes} votos)";
    public static string CandidateMeta(string number, string grade) => T(
        $"N° {number} • Grado {grade}",
        $"No. {number} • Grade {grade}");
    public static string VoteButtonFinalized => T("Finalizada", "Ended");
    public static string VoteButtonStage(string status) => T(
        $"Etapa de {status.ToLowerInvariant()}",
        $"Stage: {status.ToLowerInvariant()}");
    public static string VoteButtonSelectPrompt => T(
        "Selecciona una opción para votar",
        "Select an option to vote");
    public static string CastVoteButton => T("Emitir voto", "Cast vote");

    // Banner de resultados detallados
    public static string BannerFinalizedWinnerHeadline(bool isAbsoluteMajority) => IsEnglish
        ? $"OFFICIAL WINNER • {(isAbsoluteMajority ? "Absolute Majority (50% + 1)" : "Simple Majority")}"
        : $"GANADOR DEFINITIVO • {(isAbsoluteMajority ? "Mayoría Absoluta (50% + 1)" : "Mayoría Simple")}";
    public static string BannerFinalizedWinnerSubtitle(int votes, float pct, int total) => IsEnglish
        ? $"{votes} vote(s) ({pct:0.0}% of {total} cast)"
        : $"{votes} voto(s) ({pct:0.0}% de {total} emitidos)";
    public static string BannerTieHeadline => T("EMPATE TÉCNICO (RN-17)", "TECHNICAL TIE (RN-17)");
    public static string BannerTieTitle => T("Empate en el primer lugar", "Tie for first place");
    public static string BannerTieSubtitle(int votes, int total) => IsEnglish
        ? $"Two or more options received {votes} vote(s) out of {total} cast."
        : $"Dos o más opciones obtuvieron {votes} voto(s) de {total} emitidos.";
    public static string BannerNoVotesHeadline => T("ELECCIÓN FINALIZADA", "ELECTION ENDED");
    public static string BannerNoVotesTitle => T("Sin votos registrados", "No votes recorded");
    public static string BannerNoVotesSubtitle => T(
        "No se emitieron votos en este proceso electoral.",
        "No votes were cast in this election.");
    public static string BannerLiveHeadline(bool isLive) => isLive
        ? T("● EN VIVO • ESCRUTINIO EN TIEMPO REAL", "● LIVE • REAL-TIME COUNT")
        : T("ESCRUTINIO PARCIAL", "PARTIAL COUNT");
    public static string BannerLiveLeader(string name) => T($"Lidera parcialmente: {name}", $"Currently leading: {name}");
    public static string BannerLiveTotal(int total) => T($"Total emitidos: {total} voto(s)", $"Total cast: {total} vote(s)");
    public static string BannerLiveSubtitle(int total) => IsEnglish
        ? $"Total: {total} vote(s) • Official winner is declared upon closing."
        : $"Total: {total} voto(s) • El ganador oficial se define al finalizar.";

    // Modales de votación
    public static string ConfirmVoteTitle => T("Confirmar tu voto", "Confirm your vote");
    public static string ConfirmVoteIntro => T(
        "Estás a punto de emitir tu voto definitivo por:",
        "You are about to cast your final vote for:");
    public static string ConfirmVoteWarning => T(
        "Tu voto es definitivo y no se podrá cambiar.",
        "Your vote is final and cannot be changed.");
    public static string ConfirmVoteButton => T("Confirmar Voto", "Confirm Vote");
    public static string ReceiptTitle => T("¡Voto registrado!", "Vote recorded!");
    public static string ReceiptConfirmed(string timestamp) => T(
        $"Participación confirmada • {timestamp}",
        $"Participation confirmed • {timestamp}");
    public static string ReceiptSecret => T(
        "Tu voto fue almacenado de forma anónima, secreta y definitiva.",
        "Your vote was stored anonymously, secretly, and permanently.");
    public static string BackToElections => T("Volver a votaciones", "Back to elections");

    // Plan de Gobierno
    public static string PlanTitle => T("Plan de Gobierno", "Government Plan");
    public static string CandidateNotFound => T("No se encontró el candidato seleccionado.", "Selected candidate was not found.");
    public static string OfflinePlanBody => T(
        "Las propuestas guardadas están disponibles; los documentos remotos requieren conexión.",
        "Saved proposals are available; remote documents require an internet connection.");
    public static string PlanCandidateMeta(string number, string grade) => T(
        $"Candidato N° {number} • Grado {grade}",
        $"Candidate No. {number} • Grade {grade}");
    public static string PdfCardTitle => T("Plan de Gobierno (PDF)", "Government Plan (PDF)");
    public static string PdfUploadedSubtitle(int pages) => IsEnglish
        ? $"Candidate uploaded document ({pages} {(pages == 1 ? "page" : "pages")})"
        : $"Documento subido por el candidato ({pages} pág.)";
    public static string PdfSummarySubtitle(int pages) => IsEnglish
        ? $"Proposals summary ({pages} {(pages == 1 ? "page" : "pages")})"
        : $"Resumen de propuestas ({pages} pág.)";
    public static string PdfOfficialSubtitle => T("Documento oficial del candidato", "Official candidate document");
    public static string PdfDefaultFileName => T("plan_gobierno.pdf", "government_plan.pdf");
    public static string HidePdf => T("Ocultar documento PDF", "Hide PDF document");
    public static string ShowPdf => T("Seleccionar para abrir PDF completo", "Tap to view full PDF");
    public static string LoadingPdf => T("Cargando documento PDF...", "Loading PDF document...");
    public static string OpenGeneratedPdf => T("Abrir plan de gobierno PDF", "Open government plan PDF");
    public static string OpenOfficialDoc => T("Abrir documento oficial", "Open official document");
    public static string ProposalsHeader => T("Propuestas de gobierno", "Government proposals");
    public static string ProposalSummaryTitle => T("Resumen de propuesta", "Proposal summary");
    public static string NoWrittenProposalsNotice => T(
        "El candidato no registró propuestas en texto; consulta su documento oficial arriba.",
        "This candidate has no written proposals; please review their official document above.");
    public static string VoteForCandidate(string name) => T($"Votar por {name}", $"Vote for {name}");
    public static string PdfNoPages => T("El documento no contiene páginas para mostrar.", "The document has no pages to display.");
    public static string PdfPreviewAndroidOnly => T(
        "La vista previa integrada está disponible en Android. Pulsa 'Abrir documento' para verlo.",
        "Built-in preview is available on Android. Tap 'Open document' to view it.");
    public static string UnsupportedDocumentFormat => T(
        "El archivo descargado no es un PDF ni una imagen compatible.",
        "The downloaded file is not a supported PDF or image.");
    public static string PdfOpenError => T("No se pudo abrir el documento PDF.", "Could not open the PDF document.");
    public static string PdfPrepareError => T("No se pudo preparar la vista previa del PDF.", "Could not prepare the PDF preview.");
    public static string PdfEncodeError => T("No se pudo codificar la vista previa del PDF.", "Could not encode the PDF preview.");
    public static string PdfBannerTitle => T("PLAN DE GOBIERNO ESTUDIANTIL", "STUDENT GOVERNMENT PLAN");
    public static string PdfCandidateLine(string number, string grade) => T(
        $"Candidato No. {number} - Grado {grade}",
        $"Candidate No. {number} - Grade {grade}");
    public static string PdfSummarySection => T("RESUMEN DE PROPUESTA", "PROPOSAL SUMMARY");
    public static string PdfProposalsSection => T("PROPUESTAS PRINCIPALES", "MAIN PROPOSALS");

    // Perfil
    public static string ProfileTitle => T("Perfil de Usuario", "User Profile");
    public static string StatusAccountActive => T("Activo", "Active");
    public static string StatusAccountInactive => T("Inactivo", "Inactive");
    public static string ProfileDocumentLabel => T("Número de Documento", "Document Number");
    public static string ProfileNameLabel => T("Nombre", "Name");
    public static string ProfileGradeLabel => T("Grado", "Grade");
    public static string ProfileHelpText => T(
        "Si necesitas modificar información o ayuda, accede a https://wahl-mirai.lat/",
        "If you need to update your information or get help, visit https://wahl-mirai.lat/");
    public static string SignOutButton => T("Cerrar Sesión", "Sign Out");
    public static string SignOutConfirmTitle => T("Cerrar sesión", "Sign out");
    public static string SignOutConfirmBody => T("¿Deseas cerrar tu sesión actual?", "Do you want to sign out of your current session?");
    public static string SignOutConfirmAction => T("Cerrar sesión", "Sign out");
    public static string LanguageSectionLabel => T("Idioma / Language", "Language / Idioma");
}
