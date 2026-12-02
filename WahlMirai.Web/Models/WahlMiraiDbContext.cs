using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace WahlMirai.Web.Models;

public partial class WahlMiraiDbContext : DbContext
{
    public WahlMiraiDbContext()
    {
    }

    public WahlMiraiDbContext(DbContextOptions<WahlMiraiDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AcademicYear> AcademicYears { get; set; }

    public virtual DbSet<AuditLog> AuditLogs { get; set; }

    /// <summary>
    /// Census whitelist loaded by the Administrator (M02-00).
    /// Self-registration (M01-00) reads and claims entries from this set.
    /// </summary>
    public virtual DbSet<CensusWhitelist> CensusWhitelists { get; set; }

    public virtual DbSet<Candidate> Candidates { get; set; }

    public virtual DbSet<CandidateProposal> CandidateProposals { get; set; }

    public virtual DbSet<EmailQueue> EmailQueues { get; set; }

    public virtual DbSet<PqrTicket> PqrTickets { get; set; }

    public virtual DbSet<EventGrade> EventGrades { get; set; }

    public virtual DbSet<Grade> Grades { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<Vote> Votes { get; set; }

    public virtual DbSet<Voter> Voters { get; set; }

    public virtual DbSet<VoterEventParticipation> VoterEventParticipations { get; set; }

    public virtual DbSet<VotingEvent> VotingEvents { get; set; }

    public virtual DbSet<ElectionPosition> ElectionPositions { get; set; }

    public virtual DbSet<PositionRequirement> PositionRequirements { get; set; }

    public virtual DbSet<CandidacyDocument> CandidacyDocuments { get; set; }

    public virtual DbSet<VwActiveCensu> VwActiveCensus { get; set; }

    public virtual DbSet<VwPendingWhitelist> VwPendingWhitelists { get; set; }

    public virtual DbSet<VwPendingEmailQueue> VwPendingEmailQueues { get; set; }

    public virtual DbSet<VwVoteCount> VwVoteCounts { get; set; }

    public virtual DbSet<VwPendingCandidacy> VwPendingCandidacies { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile("appsettings.Development.json", optional: true)
                .AddEnvironmentVariables()
                .Build();

            var connectionString = configuration.GetConnectionString("WahlMiraiDb");

            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                optionsBuilder.UseMySql(
                    connectionString,
                    WahlMirai.Web.Services.DatabaseServerVersionResolver.Resolve(configuration, connectionString),
                    mySqlOptions => mySqlOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery));
            }
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder
            .UseCollation("utf8mb4_unicode_ci")
            .HasCharSet("utf8mb4");

        modelBuilder.Entity<AcademicYear>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("academic_years", tb => tb.HasComment("Año lectivo vigente; controla bloqueo de doble promoción"));

            entity.HasIndex(e => e.Year, "uq_academic_years_year").IsUnique();

            entity.Property(e => e.Id)
                .HasColumnType("smallint(5) unsigned")
                .HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("current_timestamp()")
                .HasColumnType("datetime")
                .HasColumnName("created_at");
            entity.Property(e => e.IsCurrent)
                .HasComment("1 = año lectivo activo, solo uno a la vez")
                .HasColumnName("is_current");
            entity.Property(e => e.PromotionExecutedAt)
                .HasComment("NULL = aún no se corre la promoción este año")
                .HasColumnType("datetime")
                .HasColumnName("promotion_executed_at");
            entity.Property(e => e.Year)
                .HasComment("Ej: 2026")
                .HasColumnType("smallint(5) unsigned")
                .HasColumnName("year");
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("audit_log", tb => tb.HasComment("Auditoría criptográfica de operaciones sensibles del sistema"));

            entity.HasIndex(e => e.Action, "idx_al_action");

            entity.HasIndex(e => e.OccurredAt, "idx_al_occurred_at");

            entity.HasIndex(e => e.VoterId, "idx_al_user_id");

            entity.Property(e => e.Id)
                .HasColumnType("bigint(20) unsigned")
                .HasColumnName("id");
            entity.Property(e => e.Action)
                .HasMaxLength(100)
                .HasComment("LOGIN, VOTE_CAST, VOTER_CREATED, VOTER_UPDATED, VOTER_DELETED, VOTER_RESTORED, PROMOTION_RUN, PASSWORD_REASSIGNED, PROFILE_UPDATED...")
                .HasColumnName("action");
            entity.Property(e => e.Details)
                .HasComment("Contexto adicional en JSON (ej. resumen de promoción masiva)")
                .HasColumnType("text")
                .HasColumnName("details");
            entity.Property(e => e.FieldName)
                .HasMaxLength(100)
                .HasComment("Campo modificado; NULL si no aplica")
                .HasColumnName("field_name");
            entity.Property(e => e.IpAddress)
                .HasMaxLength(45)
                .HasComment("IP IPv4/IPv6 del cliente")
                .HasColumnName("ip_address");
            entity.Property(e => e.NewValue)
                .HasComment("Valor nuevo del campo")
                .HasColumnType("text")
                .HasColumnName("new_value");
            entity.Property(e => e.OccurredAt)
                .HasDefaultValueSql("current_timestamp()")
                .HasColumnType("datetime")
                .HasColumnName("occurred_at");
            entity.Property(e => e.OldValue)
                .HasComment("Valor anterior del campo")
                .HasColumnType("text")
                .HasColumnName("old_value");
            entity.Property(e => e.TargetEntity)
                .HasMaxLength(200)
                .HasComment("Tabla/entidad afectada")
                .HasColumnName("target_entity");
            entity.Property(e => e.TargetId)
                .HasComment("ID del registro afectado")
                .HasColumnType("int(11)")
                .HasColumnName("target_id");
            entity.Property(e => e.VoterId)
                .HasComment("NULL si fue el sistema (ej. promoción automática)")
                .HasColumnType("int(10) unsigned")
                .HasColumnName("user_id");

            entity.HasOne(d => d.Voter).WithMany(p => p.AuditLogs)
                .HasForeignKey(d => d.VoterId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("fk_al_user");
        });

        // ── CensusWhitelist — maps census_whitelist (M01-00 reads/claims; M02-00 owns writes) ──
        modelBuilder.Entity<CensusWhitelist>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("census_whitelist", tb => tb.HasComment(
                "Lista blanca del censo: autoriza el auto-registro; no constituye cuenta de acceso (RN-1)"));

            entity.HasIndex(e => e.DocumentHash, "uq_whitelist_document_hash").IsUnique();
            entity.HasIndex(e => e.GradeId, "idx_whitelist_grade_id");
            entity.HasIndex(e => e.ClaimedAt, "idx_whitelist_claimed_at");

            entity.Property(e => e.Id)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("id");
            entity.Property(e => e.DocumentHash)
                .HasMaxLength(64)
                .IsFixedLength()
                .HasComment("SHA-256 determinístico del documento, para búsqueda en el auto-registro")
                .HasColumnName("document_hash");
            entity.Property(e => e.EncryptedDocument)
                .HasMaxLength(500)
                .HasComment("Documento cifrado AES-256, mostrado en paneles administrativos")
                .HasColumnName("encrypted_document");
            entity.Property(e => e.FullName)
                .HasMaxLength(150)
                .HasColumnName("full_name");
            entity.Property(e => e.ContactEmail)
                .HasMaxLength(150)
                .HasComment("Correo de contacto preautorizado para verificación OTP en auto-registro (v3.0)")
                .HasColumnName("contact_email");
            entity.Property(e => e.GradeId)
                .HasColumnType("tinyint(3) unsigned")
                .HasColumnName("grade_id");
            entity.Property(e => e.ExcluirDePromocion)
                .HasComment("1 = repitente, se omite en la promoción masiva mientras no se auto-registre")
                .HasColumnName("excluir_de_promocion");
            entity.Property(e => e.Status)
                .HasDefaultValueSql("'PENDIENTE'")
                .HasComment("Estado de la entrada en lista blanca; EGRESADO bloquea el auto-registro")
                .HasColumnType("enum('PENDIENTE','RECLAMADO','EGRESADO')")
                .HasColumnName("status");
            entity.Property(e => e.ClaimedAt)
                .HasComment("NULL = aún no reclamado; se completa al auto-registrarse (RN-1.1)")
                .HasColumnType("datetime")
                .HasColumnName("claimed_at");
            entity.Property(e => e.ClaimedByUserId)
                .HasComment("FK a users.id una vez reclamado")
                .HasColumnType("int(10) unsigned")
                .HasColumnName("claimed_by_user_id");
            entity.Property(e => e.UploadedByUserId)
                .HasComment("Administrador que cargó esta entrada")
                .HasColumnType("int(10) unsigned")
                .HasColumnName("uploaded_by_user_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("current_timestamp()")
                .HasColumnType("datetime")
                .HasColumnName("created_at");

            entity.HasOne(d => d.Grade).WithMany()
                .HasForeignKey(d => d.GradeId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_whitelist_grade");

            entity.HasOne(d => d.ClaimedByVoter).WithMany()
                .HasForeignKey(d => d.ClaimedByUserId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("fk_whitelist_claimed_by");

            entity.HasOne(d => d.UploadedByVoter).WithMany()
                .HasForeignKey(d => d.UploadedByUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_whitelist_uploaded_by");
        });

        modelBuilder.Entity<Candidate>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("candidates", tb => tb.HasComment("Candidatos postulados en cada elección, incluyendo el voto en blanco"));

            entity.HasIndex(e => e.IsBlankVote, "idx_cand_is_blank");

            entity.HasIndex(e => e.Status, "idx_cand_status");

            entity.HasIndex(e => e.VotingEventId, "idx_cand_voting_event_id");

            entity.HasIndex(e => e.ReviewedByUserId, "idx_cand_reviewed_by");

            entity.HasIndex(e => new { e.VoterId, e.VotingEventId }, "uq_cand_user_event").IsUnique();

            entity.Property(e => e.Id)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("id");
            entity.Property(e => e.EnrolledAt)
                .HasDefaultValueSql("current_timestamp()")
                .HasColumnType("datetime")
                .HasColumnName("enrolled_at");
            entity.Property(e => e.IsBlankVote)
                .HasComment("1 = Voto en Blanco")
                .HasColumnName("is_blank_vote");
            entity.Property(e => e.Name)
                .HasMaxLength(150)
                .HasComment("Nombre visible en el tarjetón")
                .HasColumnName("name");
            entity.Property(e => e.PhotoUrl)
                .HasMaxLength(500)
                .HasComment("URL foto o avatar")
                .HasColumnName("photo_url");
            entity.Property(e => e.GovernmentPlanUrl)
                .HasMaxLength(500)
                .HasComment("Documento del plan de gobierno cargado por el candidato")
                .HasColumnName("government_plan_url");
            entity.Property(e => e.ApprovedWithExceptions)
                .HasComment("1 = aprobado pese a requisitos documentales faltantes (RN-10.1)")
                .HasColumnName("approved_with_exceptions");
            entity.Property(e => e.ExceptionsDetail)
                .HasComment("Detalle de qué requisitos quedaron pendientes al aprobar con excepción")
                .HasColumnType("text")
                .HasColumnName("exceptions_detail");
            entity.Property(e => e.RejectionReason)
                .HasComment("Motivo obligatorio si status = RECHAZADO (RN-10)")
                .HasColumnType("text")
                .HasColumnName("rejection_reason");
            entity.Property(e => e.AllowCorrection)
                .HasDefaultValue(false)
                .HasComment("Si es true, el elector puede volver a inscribirse subsanando los requisitos")
                .HasColumnName("allow_correction");
            entity.Property(e => e.ReviewedByUserId)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("reviewed_by_user_id");
            entity.Property(e => e.ReviewedAt)
                .HasColumnType("datetime")
                .HasColumnName("reviewed_at");
            entity.Property(e => e.Slogan)
                .HasComment("Lema de campaña")
                .HasColumnType("text")
                .HasColumnName("slogan");
            entity.Property(e => e.Status)
                .HasDefaultValueSql("'PENDIENTE'")
                .HasColumnType("enum('PENDIENTE','APROBADO','RECHAZADO')")
                .HasColumnName("status");
            entity.Property(e => e.VoterId)
                .HasComment("NULL si es voto en blanco")
                .HasColumnType("int(10) unsigned")
                .HasColumnName("user_id");
            entity.Property(e => e.VotingEventId)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("voting_event_id");

            entity.HasOne(d => d.Voter).WithMany(p => p.Candidates)
                .HasForeignKey(d => d.VoterId)
                .HasConstraintName("fk_cand_user");

            entity.HasOne(d => d.ReviewedByVoter).WithMany()
                .HasForeignKey(d => d.ReviewedByUserId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("fk_cand_reviewed_by");

            entity.HasOne(d => d.VotingEvent).WithMany(p => p.Candidates)
                .HasForeignKey(d => d.VotingEventId)
                .HasConstraintName("fk_cand_voting_event");
        });

        modelBuilder.Entity<CandidateProposal>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("candidate_proposals", tb => tb.HasComment("Propuestas de campaña de cada candidato, mostradas antes de confirmar el voto"));

            entity.HasIndex(e => new { e.CandidateId, e.DisplayOrder }, "uq_cp_candidate_order").IsUnique();

            entity.Property(e => e.Id)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("id");
            entity.Property(e => e.CandidateId)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("candidate_id");
            entity.Property(e => e.Content)
                .HasComment("Un punto de la propuesta")
                .HasColumnType("text")
                .HasColumnName("content");
            entity.Property(e => e.DisplayOrder)
                .HasDefaultValueSql("'1'")
                .HasComment("Orden de aparición en la ventana emergente")
                .HasColumnType("tinyint(3) unsigned")
                .HasColumnName("display_order");

            entity.HasOne(d => d.Candidate).WithMany(p => p.CandidateProposals)
                .HasForeignKey(d => d.CandidateId)
                .HasConstraintName("fk_cp_candidate");
        });

        modelBuilder.Entity<EmailQueue>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("email_queue", tb => tb.HasComment("Cola de envío progresivo de correos de credenciales, con control de tasa (RN-9)"));

            entity.HasIndex(e => e.CreatedAt, "idx_eq_created_at");

            entity.HasIndex(e => e.Status, "idx_eq_status");

            entity.HasIndex(e => e.VoterId, "idx_eq_user");

            entity.Property(e => e.Id)
                .HasColumnType("bigint(20) unsigned")
                .HasColumnName("id");
            entity.Property(e => e.Attempts)
                .HasComment("Número de intentos de envío realizados")
                .HasColumnType("tinyint(3) unsigned")
                .HasColumnName("attempts");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("current_timestamp()")
                .HasColumnType("datetime")
                .HasColumnName("created_at");
            entity.Property(e => e.EmailType)
                .HasColumnType("enum('RECUPERACION_ACCESO','REASIGNACION_ADMIN','CAMBIO_PERFIL','RESPUESTA_PQR','CANDIDATURA_APROBADA','CANDIDATURA_RECHAZADA')")
                .HasColumnName("email_type");
            entity.Property(e => e.ErrorMessage)
                .HasComment("Detalle del fallo; NULL si fue exitoso o aún no se procesa")
                .HasColumnType("text")
                .HasColumnName("error_message");
            entity.Property(e => e.SentAt)
                .HasComment("NULL hasta que la cola lo procese exitosamente")
                .HasColumnType("datetime")
                .HasColumnName("sent_at");
            entity.Property(e => e.Status)
                .HasDefaultValueSql("'PENDIENTE'")
                .HasColumnType("enum('PENDIENTE','ENVIADO','FALLIDO')")
                .HasColumnName("status");
            entity.Property(e => e.VoterId)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("user_id");

            entity.HasOne(d => d.Voter).WithMany(p => p.EmailQueues)
                .HasForeignKey(d => d.VoterId)
                .HasConstraintName("fk_eq_user");
        });

            modelBuilder.Entity<PqrTicket>(entity =>
            {
                entity.HasKey(e => e.Id).HasName("PRIMARY");

                entity.ToTable("pqr_tickets", tb => tb.HasComment("Peticiones, Quejas o Reclamos radicadas por electores y resueltas por el Administrador (M08)"));

                entity.HasIndex(e => e.UserId, "idx_pqr_user_id");
                entity.HasIndex(e => e.Status, "idx_pqr_status");
                entity.HasIndex(e => e.CreatedAt, "idx_pqr_created_at");

                entity.Property(e => e.Id)
                    .HasColumnType("bigint(20) unsigned")
                    .HasColumnName("id");
                entity.Property(e => e.UserId)
                    .HasColumnType("int(10) unsigned")
                    .HasColumnName("user_id");
                entity.Property(e => e.Subject)
                    .HasMaxLength(200)
                    .HasColumnName("subject");
                entity.Property(e => e.Message)
                    .HasColumnType("text")
                    .HasColumnName("message");
                entity.Property(e => e.Status)
                    .HasDefaultValueSql("'ABIERTO'")
                    .HasColumnType("enum('ABIERTO','RESUELTO')")
                    .HasColumnName("status");
                entity.Property(e => e.AdminResponse)
                    .HasColumnType("text")
                    .HasColumnName("admin_response");
                entity.Property(e => e.RespondedByVoterId)
                    .HasColumnType("int(10) unsigned")
                    .HasColumnName("responded_by_user_id");
                entity.Property(e => e.RespondedAt)
                    .HasColumnType("datetime")
                    .HasColumnName("responded_at");
                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("current_timestamp()")
                    .HasColumnType("datetime")
                    .HasColumnName("created_at");
                entity.Property(e => e.UpdatedAt)
                    .HasColumnType("datetime")
                    .HasColumnName("updated_at");

                entity.HasOne(d => d.Voter).WithMany(p => p.PqrTickets)
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("fk_pqr_user");

                entity.HasOne(d => d.RespondedBy).WithMany()
                    .HasForeignKey(d => d.RespondedByVoterId)
                    .OnDelete(DeleteBehavior.SetNull)
                    .HasConstraintName("fk_pqr_responded_by");
            });

        modelBuilder.Entity<EventGrade>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("event_grades", tb => tb.HasComment("Grados escolares habilitados para participar en cada elección"));

            entity.HasIndex(e => e.GradeId, "idx_eg_grade_id");

            entity.HasIndex(e => new { e.VotingEventId, e.GradeId }, "uq_eg_event_grade").IsUnique();

            entity.Property(e => e.Id)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("id");
            entity.Property(e => e.GradeId)
                .HasColumnType("tinyint(3) unsigned")
                .HasColumnName("grade_id");
            entity.Property(e => e.VotingEventId)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("voting_event_id");

            entity.HasOne(d => d.Grade).WithMany(p => p.EventGrades)
                .HasForeignKey(d => d.GradeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_eg_grade");

            entity.HasOne(d => d.VotingEvent).WithMany(p => p.EventGrades)
                .HasForeignKey(d => d.VotingEventId)
                .HasConstraintName("fk_eg_voting_event");
        });

        modelBuilder.Entity<Grade>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("grades", tb => tb.HasComment("Catálogo de grados escolares en orden, base de la promoción automática"));

            entity.HasIndex(e => e.Name, "uq_grades_name").IsUnique();

            entity.HasIndex(e => e.SequenceOrder, "uq_grades_sequence_order").IsUnique();

            entity.Property(e => e.Id)
                .ValueGeneratedOnAdd()
                .HasColumnType("tinyint(3) unsigned")
                .HasColumnName("id");
            entity.Property(e => e.IsLastGrade)
                .HasComment("1 = al promover, el elector pasa a EGRESADO")
                .HasColumnName("is_last_grade");
            entity.Property(e => e.Name)
                .HasMaxLength(10)
                .HasComment("Ej: 6°, 7°, ..., 11°")
                .HasColumnName("name");
            entity.Property(e => e.SequenceOrder)
                .HasComment("Orden para calcular el siguiente grado al promover")
                .HasColumnType("tinyint(3) unsigned")
                .HasColumnName("sequence_order");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("roles", tb => tb.HasComment("Catálogo de roles del sistema"));

            entity.HasIndex(e => e.Name, "uq_roles_name").IsUnique();

            entity.Property(e => e.Id)
                .ValueGeneratedOnAdd()
                .HasColumnType("tinyint(3) unsigned")
                .HasColumnName("id");
            entity.Property(e => e.Description)
                .HasMaxLength(100)
                .HasColumnName("description");
            entity.Property(e => e.Name)
                .HasMaxLength(30)
                .HasComment("Ej: ADMIN, ELECTOR")
                .HasColumnName("name");
        });

        modelBuilder.Entity<Vote>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("votes", tb => tb.HasComment("Votos emitidos — inmutables y sin referencia directa al elector"));

            entity.HasIndex(e => e.CandidateId, "idx_votes_candidate_id");

            entity.HasIndex(e => e.VotingEventId, "idx_votes_event_id");

            entity.HasIndex(e => e.VotedAt, "idx_votes_voted_at");

            entity.HasIndex(e => e.VoteHash, "uq_votes_hash").IsUnique();

            entity.Property(e => e.Id)
                .HasColumnType("bigint(20) unsigned")
                .HasColumnName("id");
            entity.Property(e => e.CandidateId)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("candidate_id");
            entity.Property(e => e.VoteHash)
                .HasMaxLength(64)
                .HasComment("SHA-256 para integridad criptográfica")
                .HasColumnName("vote_hash");
            entity.Property(e => e.VotedAt)
                .HasDefaultValueSql("current_timestamp()")
                .HasColumnType("datetime")
                .HasColumnName("voted_at");
            entity.Property(e => e.VotingEventId)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("voting_event_id");

            entity.HasOne(d => d.Candidate).WithMany(p => p.Votes)
                .HasForeignKey(d => d.CandidateId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_votes_candidate");

            entity.HasOne(d => d.VotingEvent).WithMany(p => p.Votes)
                .HasForeignKey(d => d.VotingEventId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_votes_voting_event");
        });

        modelBuilder.Entity<Voter>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("users", tb => tb.HasComment("Cuentas del sistema: electores auto-registrados y cuentas administrativas (antes voters)"));

            entity.HasIndex(e => e.GradeId, "idx_users_grade_id");

            entity.HasIndex(e => e.RoleId, "idx_users_role_id");

            entity.HasIndex(e => e.Status, "idx_users_status");

            entity.HasIndex(e => e.ContactEmail, "idx_users_contact_email");

            entity.HasIndex(e => e.DocumentHash, "uq_users_document_hash").IsUnique();

            entity.Property(e => e.Id)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("id");
            entity.Property(e => e.ContactEmail)
                .HasMaxLength(150)
                .HasComment("Correo de contacto. Solo recuperación/notificaciones (RN-2.1), nunca login")
                .HasColumnName("contact_email");
            entity.Property(e => e.DeletedAt)
                .HasComment("Fecha de eliminación lógica; NULL si no aplica")
                .HasColumnType("datetime")
                .HasColumnName("deleted_at");
            entity.Property(e => e.DocumentHash)
                .HasMaxLength(64)
                .IsFixedLength()
                .HasComment("SHA-256 determinístico del documento, usado para login/búsqueda")
                .HasColumnName("document_hash");
            entity.Property(e => e.EncryptedDocument)
                .HasMaxLength(500)
                .HasComment("Documento cifrado AES-256 para mostrar/editar en UI")
                .HasColumnName("encrypted_document");
            entity.Property(e => e.PositionTitle)
                .HasMaxLength(100)
                .HasComment("Cargo institucional en texto libre (solo ADMIN/SUPER_ADMIN); no otorga permisos (RN-13)")
                .HasColumnName("position_title");
            entity.Property(e => e.ExcluirDePromocion)
                .HasComment("1 = repitente, se omite en la promoción masiva")
                .HasColumnName("excluir_de_promocion");
            entity.Property(e => e.FullName)
                .HasMaxLength(150)
                .HasColumnName("full_name");
            entity.Property(e => e.GradeId)
                .HasComment("NULL para cuentas administrativas")
                .HasColumnType("tinyint(3) unsigned")
                .HasColumnName("grade_id");
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(255)
                .HasComment("Hash BCrypt; para electores la define el propio usuario en el auto-registro (RN-2)")
                .HasColumnName("password_hash");
            entity.Property(e => e.RegisteredAt)
                .HasDefaultValueSql("current_timestamp()")
                .HasColumnType("datetime")
                .HasColumnName("registered_at");
            entity.Property(e => e.RoleId)
                .HasColumnType("tinyint(3) unsigned")
                .HasColumnName("role_id");
            entity.Property(e => e.Status)
                .HasDefaultValueSql("'ACTIVO'")
                .HasColumnType("enum('ACTIVO','INACTIVO','ELIMINADO','EGRESADO')")
                .HasColumnName("status");
            entity.Property(e => e.UpdatedAt)
                .ValueGeneratedOnAddOrUpdate()
                .HasColumnType("datetime")
                .HasColumnName("updated_at");

            entity.HasOne(d => d.Grade).WithMany(p => p.Voters)
                .HasForeignKey(d => d.GradeId)
                .HasConstraintName("fk_users_grade");

            entity.HasOne(d => d.Role).WithMany(p => p.Voters)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_users_role");
        });

        modelBuilder.Entity<VoterEventParticipation>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("event_participations", tb => tb.HasComment("Control anti-duplicado: usuario ya ejerció su voto en la elección"));

            entity.HasIndex(e => e.VotingEventId, "idx_ep_voting_event_id");

            entity.HasIndex(e => new { e.VoterId, e.VotingEventId }, "uq_ep_user_event").IsUnique();

            entity.Property(e => e.Id)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("id");
            entity.Property(e => e.ParticipatedAt)
                .HasDefaultValueSql("current_timestamp()")
                .HasColumnType("datetime")
                .HasColumnName("participated_at");
            entity.Property(e => e.VoterId)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("user_id");
            entity.Property(e => e.VotingEventId)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("voting_event_id");

            entity.HasOne(d => d.Voter).WithMany(p => p.VoterEventParticipations)
                .HasForeignKey(d => d.VoterId)
                .HasConstraintName("fk_ep_user");

            entity.HasOne(d => d.VotingEvent).WithMany(p => p.VoterEventParticipations)
                .HasForeignKey(d => d.VotingEventId)
                .HasConstraintName("fk_ep_voting_event");
        });

        modelBuilder.Entity<ElectionPosition>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");
            entity.ToTable("election_positions", tb => tb.HasComment("Catálogo reutilizable de cargos electorales"));
            entity.HasIndex(e => e.Name, "uq_positions_name").IsUnique();

            entity.Property(e => e.Id).HasColumnType("int(10) unsigned").HasColumnName("id");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("current_timestamp()").HasColumnType("datetime").HasColumnName("created_at");
            entity.Property(e => e.Description).HasColumnType("text").HasColumnName("description");
            entity.Property(e => e.Name).HasMaxLength(100).HasColumnName("name");
            entity.Property(e => e.Status).HasDefaultValueSql("'ACTIVO'").HasColumnType("enum('ACTIVO','INACTIVO')").HasColumnName("status");
        });

        modelBuilder.Entity<PositionRequirement>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");
            entity.ToTable("position_requirements", tb => tb.HasComment("Requisitos de elegibilidad exigidos por cada cargo electoral"));
            entity.HasIndex(e => new { e.PositionId, e.DisplayOrder }, "uq_pr_position_order").IsUnique();

            entity.Property(e => e.Id).HasColumnType("int(10) unsigned").HasColumnName("id");
            entity.Property(e => e.PositionId).HasColumnType("int(10) unsigned").HasColumnName("position_id");
            entity.Property(e => e.Description).HasMaxLength(255).HasColumnName("description");
            entity.Property(e => e.IsMandatory).HasDefaultValue(true).HasColumnName("is_mandatory");
            entity.Property(e => e.DisplayOrder).HasDefaultValue((byte)1).HasColumnType("tinyint(3) unsigned").HasColumnName("display_order");

            entity.HasOne(d => d.Position).WithMany(p => p.PositionRequirements)
                .HasForeignKey(d => d.PositionId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_pr_position");
        });

        modelBuilder.Entity<CandidacyDocument>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");
            entity.ToTable("candidacy_documents", tb => tb.HasComment("Documentos de soporte cargados por el candidato"));
            entity.HasIndex(e => new { e.CandidateId, e.RequirementId }, "uq_cd_candidate_requirement").IsUnique();

            entity.Property(e => e.Id).HasColumnType("int(10) unsigned").HasColumnName("id");
            entity.Property(e => e.CandidateId).HasColumnType("int(10) unsigned").HasColumnName("candidate_id");
            entity.Property(e => e.RequirementId).HasColumnType("int(10) unsigned").HasColumnName("requirement_id");
            entity.Property(e => e.FileUrl).HasMaxLength(500).HasColumnName("file_url");
            entity.Property(e => e.UploadedAt).HasDefaultValueSql("current_timestamp()").HasColumnType("datetime").HasColumnName("uploaded_at");

            entity.HasOne(d => d.Candidate).WithMany(p => p.CandidacyDocuments)
                .HasForeignKey(d => d.CandidateId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_cd_candidate");

            entity.HasOne(d => d.Requirement).WithMany(p => p.CandidacyDocuments)
                .HasForeignKey(d => d.RequirementId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_cd_requirement");
        });

        modelBuilder.Entity<VotingEvent>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("voting_events", tb => tb.HasComment("Procesos electorales configurados por el administrador"));

            entity.HasIndex(e => e.CreatedByVoterId, "idx_ve_created_by");

            entity.HasIndex(e => e.PositionId, "idx_ve_position_id");

            entity.HasIndex(e => e.Status, "idx_ve_status");

            entity.Property(e => e.Id)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("id");
            entity.Property(e => e.PositionId)
                .HasComment("Cargo electoral asociado (RF-M03-00)")
                .HasColumnType("int(10) unsigned")
                .HasColumnName("position_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("current_timestamp()")
                .HasColumnType("datetime")
                .HasColumnName("created_at");
            entity.Property(e => e.CreatedByVoterId)
                .HasComment("Cuenta administrativa creadora")
                .HasColumnType("int(10) unsigned")
                .HasColumnName("created_by_user_id");
            entity.Property(e => e.DeletedAt)
                .HasComment("Fecha de eliminación lógica; NULL si no aplica (mismo patrón que users.deleted_at)")
                .HasColumnType("datetime")
                .HasColumnName("deleted_at");
            entity.Property(e => e.Description)
                .HasColumnType("text")
                .HasColumnName("description");
            entity.Property(e => e.ElectionType)
                .HasDefaultValueSql("'PERSONAS'")
                .HasComment("RF-M03-01")
                .HasColumnType("enum('PERSONAS','TEMAS')")
                .HasColumnName("election_type");
            entity.Property(e => e.RegistrationStartDate).HasColumnName("registration_start_date");
            entity.Property(e => e.RegistrationStartTime)
                .HasColumnType("time")
                .HasColumnName("registration_start_time");
            entity.Property(e => e.RegistrationEndDate).HasColumnName("registration_end_date");
            entity.Property(e => e.RegistrationEndTime)
                .HasColumnType("time")
                .HasColumnName("registration_end_time");

            entity.Property(e => e.ProposalsStartDate).HasColumnName("proposals_start_date");
            entity.Property(e => e.ProposalsStartTime)
                .HasColumnType("time")
                .HasColumnName("proposals_start_time");
            entity.Property(e => e.ProposalsEndDate).HasColumnName("proposals_end_date");
            entity.Property(e => e.ProposalsEndTime)
                .HasColumnType("time")
                .HasColumnName("proposals_end_time");

            entity.Property(e => e.VotingStartDate).HasColumnName("voting_start_date");
            entity.Property(e => e.VotingStartTime)
                .HasColumnType("time")
                .HasColumnName("voting_start_time");
            entity.Property(e => e.VotingEndDate).HasColumnName("voting_end_date");
            entity.Property(e => e.VotingEndTime)
                .HasColumnType("time")
                .HasColumnName("voting_end_time");
            entity.Property(e => e.Status)
                .HasDefaultValueSql("'PROGRAMADA'")
                .HasComment("ELIMINADO = soft-delete (RN-7.1); el proceso deja de ser visible/operable pero sus votos son inmutables")
                .HasColumnType("enum('PROGRAMADA','INSCRIPCION','PROPUESTAS','ACTIVA','FINALIZADA','ELIMINADO')")
                .HasColumnName("status");
            entity.Property(e => e.Title)
                .HasMaxLength(200)
                .HasComment("Nombre de la elección")
                .HasColumnName("title");
            entity.Property(e => e.UpdatedAt)
                .ValueGeneratedOnAddOrUpdate()
                .HasColumnType("datetime")
                .HasColumnName("updated_at");

            entity.HasOne(d => d.CreatedByVoter).WithMany(p => p.VotingEvents)
                .HasForeignKey(d => d.CreatedByVoterId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_ve_created_by");

            entity.HasOne(d => d.Position).WithMany(p => p.VotingEvents)
                .HasForeignKey(d => d.PositionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_ve_position");
        });

        modelBuilder.Entity<VwActiveCensu>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_active_census");

            entity.Property(e => e.ContactEmail)
                .HasMaxLength(150)
                .HasComment("Correo de contacto (elector o acudiente). Solo credenciales/recuperación (RN-2.1), nunca login")
                .HasColumnName("contact_email");
            entity.Property(e => e.ExcluirDePromocion)
                .HasComment("1 = repitente, se omite en la promoción masiva")
                .HasColumnName("excluir_de_promocion");
            entity.Property(e => e.FullName)
                .HasMaxLength(150)
                .HasColumnName("full_name");
            entity.Property(e => e.Grade)
                .HasMaxLength(10)
                .HasComment("Ej: 6°, 7°, ..., 11°")
                .HasColumnName("grade");
            entity.Property(e => e.Id)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("id");
            entity.Property(e => e.RegisteredAt)
                .HasDefaultValueSql("current_timestamp()")
                .HasColumnType("datetime")
                .HasColumnName("registered_at");
            entity.Property(e => e.Status)
                .HasDefaultValueSql("'ACTIVO'")
                .HasColumnType("enum('ACTIVO','INACTIVO','ELIMINADO','EGRESADO')")
                .HasColumnName("status");
            entity.Property(e => e.UpdatedAt)
                .HasColumnType("datetime")
                .HasColumnName("updated_at");
        });

        modelBuilder.Entity<VwPendingWhitelist>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_pending_whitelist");

            entity.Property(e => e.Id)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("id");
            entity.Property(e => e.DocumentHash)
                .HasMaxLength(64)
                .IsFixedLength()
                .HasColumnName("document_hash");
            entity.Property(e => e.EncryptedDocument)
                .HasMaxLength(500)
                .HasColumnName("encrypted_document");
            entity.Property(e => e.FullName)
                .HasMaxLength(150)
                .HasColumnName("full_name");
            entity.Property(e => e.ContactEmail)
                .HasMaxLength(150)
                .HasColumnName("contact_email");
            entity.Property(e => e.GradeId)
                .HasColumnType("tinyint(3) unsigned")
                .HasColumnName("grade_id");
            entity.Property(e => e.Grade)
                .HasMaxLength(10)
                .HasColumnName("grade");
            entity.Property(e => e.ExcluirDePromocion)
                .HasColumnName("excluir_de_promocion");
            entity.Property(e => e.CreatedAt)
                .HasColumnType("datetime")
                .HasColumnName("created_at");
        });

        modelBuilder.Entity<VwPendingEmailQueue>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_pending_email_queue");

            entity.Property(e => e.Attempts)
                .HasComment("Número de intentos de envío realizados")
                .HasColumnType("tinyint(3) unsigned")
                .HasColumnName("attempts");
            entity.Property(e => e.ContactEmail)
                .HasMaxLength(150)
                .HasComment("Correo de contacto (elector o acudiente). Solo credenciales/recuperación (RN-2.1), nunca login")
                .HasColumnName("contact_email");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("current_timestamp()")
                .HasColumnType("datetime")
                .HasColumnName("created_at");
            entity.Property(e => e.EmailType)
                .HasColumnType("enum('RECUPERACION_ACCESO','REASIGNACION_ADMIN','CAMBIO_PERFIL','RESPUESTA_PQR','CANDIDATURA_APROBADA','CANDIDATURA_RECHAZADA')")
                .HasColumnName("email_type");
            entity.Property(e => e.FullName)
                .HasMaxLength(150)
                .HasColumnName("full_name");
            entity.Property(e => e.Id)
                .HasColumnType("bigint(20) unsigned")
                .HasColumnName("id");
            entity.Property(e => e.VoterId)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("user_id");
        });

        modelBuilder.Entity<VwVoteCount>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_vote_counts");

            entity.Property(e => e.CandidateId)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("candidate_id");
            entity.Property(e => e.CandidateName)
                .HasMaxLength(150)
                .HasComment("Nombre visible en el tarjetón")
                .HasColumnName("candidate_name");
            entity.Property(e => e.EventId)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("event_id");
            entity.Property(e => e.EventStatus)
                .HasDefaultValueSql("'PROGRAMADA'")
                .HasComment("ELIMINADO = soft-delete (RN-7.1); el proceso deja de ser visible/operable pero sus votos son inmutables")
                .HasColumnType("enum('PROGRAMADA','ACTIVA','FINALIZADA','ELIMINADO')")
                .HasColumnName("event_status");
            entity.Property(e => e.EventTitle)
                .HasMaxLength(200)
                .HasComment("Nombre de la elección")
                .HasColumnName("event_title");
            entity.Property(e => e.IsBlankVote)
                .HasComment("1 = Voto en Blanco")
                .HasColumnName("is_blank_vote");
            entity.Property(e => e.TotalVotes)
                .HasColumnType("bigint(21)")
                .HasColumnName("total_votes");
            entity.Property(e => e.VotePercentage)
                .HasPrecision(26, 2)
                .HasColumnName("vote_percentage");
        });

        modelBuilder.Entity<VwPendingCandidacy>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_pending_candidacies");

            entity.Property(e => e.CandidateId)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("candidate_id");
            entity.Property(e => e.VotingEventId)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("voting_event_id");
            entity.Property(e => e.EventTitle)
                .HasMaxLength(200)
                .HasColumnName("event_title");
            entity.Property(e => e.PositionId)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("position_id");
            entity.Property(e => e.PositionName)
                .HasMaxLength(100)
                .HasColumnName("position_name");
            entity.Property(e => e.CandidateName)
                .HasMaxLength(150)
                .HasColumnName("candidate_name");
            entity.Property(e => e.EnrolledAt)
                .HasColumnType("datetime")
                .HasColumnName("enrolled_at");
            entity.Property(e => e.MandatoryRequirements)
                .HasColumnType("bigint(21)")
                .HasColumnName("mandatory_requirements");
            entity.Property(e => e.MandatoryDocumentsUploaded)
                .HasColumnType("bigint(21)")
                .HasColumnName("mandatory_documents_uploaded");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
