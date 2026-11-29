using Microsoft.EntityFrameworkCore;
using TicketingSystem.Domain.Entities;
using TicketingSystem.Domain.Enums;

namespace TicketingSystem.Infrastructure.Data;

/// <summary>
/// Контекст бази даних системи квитків (аналог GreenhouseDbContext), провайдер PostgreSQL (Npgsql).
/// Доменні класи не містять атрибутів EF: відображення на таблиці описано у Fluent API.
/// </summary>
public sealed class TicketingDbContext : DbContext
{
    /// <summary>Тіньова колонка для пошуку за назвою без урахування регістру (у класі Event її немає).</summary>
    public const string TitleNormalized = "TitleNormalized";

    /// <summary>Назва порівняння PostgreSQL без урахування регістру.</summary>
    public const string CaseInsensitive = "case_insensitive";

    public TicketingDbContext(DbContextOptions<TicketingDbContext> options) : base(options)
    {
    }

    public DbSet<Venue> Venues => Set<Venue>();

    public DbSet<Event> Events => Set<Event>();

    public DbSet<Ticket> Tickets => Set<Ticket>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Недетерміноване ICU-порівняння: «Арена Львів» і «арена львів» вважаються однаковими,
        // зокрема для кирилиці (у SQLite NOCASE працював лише з латиницею)
        modelBuilder.HasCollation(CaseInsensitive, locale: "und-u-ks-level2", provider: "icu", deterministic: false);

        modelBuilder.Entity<Venue>(v =>
        {
            v.ToTable("Venues", t =>
            {
                t.HasCheckConstraint("CK_Venues_Seats", "\"Seats\" BETWEEN 1 AND 100000");
                t.HasCheckConstraint("CK_Venues_Name", "length(trim(\"Name\")) BETWEEN 2 AND 150");
            });
            v.HasKey(x => x.Id);
            v.Property(x => x.Id).ValueGeneratedOnAdd();
            v.Property(x => x.Name).HasMaxLength(150).IsRequired().UseCollation(CaseInsensitive);
            v.Property(x => x.City).HasMaxLength(100).IsRequired().UseCollation(CaseInsensitive);
            v.Property(x => x.CreatedAt).HasDefaultValueSql("now()");   // timestamp with time zone, UTC
            v.Ignore(x => x.DisplayName);
            v.HasIndex(x => new { x.Name, x.City }).IsUnique().HasDatabaseName("UX_Venues_Name_City");

            // Майданчик із заходами видалити не можна (ON DELETE RESTRICT)
            v.HasMany(x => x.Events)
                .WithOne(e => e.Venue)
                .HasForeignKey(e => e.VenueId)
                .OnDelete(DeleteBehavior.Restrict);
            v.Navigation(x => x.Events).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<Event>(e =>
        {
            e.ToTable("Events", t =>
            {
                t.HasCheckConstraint("CK_Events_Capacity", "\"Capacity\" BETWEEN 1 AND 100000");
                t.HasCheckConstraint("CK_Events_BasePrice", "\"BasePrice\" BETWEEN 0 AND 100000");
                t.HasCheckConstraint("CK_Events_Title", "length(trim(\"Title\")) BETWEEN 5 AND 150");
                t.HasCheckConstraint("CK_Events_Category", $"\"Category\" IN ({InList<EventCategory>()})");
                t.HasCheckConstraint("CK_Events_Status", $"\"CurrentStatus\" IN ({InList<EventStatus>()})");
            });
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();   // Guid створює доменний клас
            e.Property(x => x.Title).HasMaxLength(150).IsRequired();
            e.Property<string>(TitleNormalized).HasMaxLength(150).IsRequired();
            e.Property(x => x.Category).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.CurrentStatus).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.BasePrice).HasPrecision(10, 2);
            // Час початку – місцевий час заходу без часового поясу; службові дати – UTC (timestamptz)
            e.Property(x => x.StartsAt).HasColumnType("timestamp without time zone");
            e.Ignore(x => x.TicketsSold);
            e.Ignore(x => x.TicketsLeft);
            // Пошук вільного часу на майданчику: WHERE VenueId = ? AND StartsAt BETWEEN ...
            e.HasIndex(x => new { x.VenueId, x.StartsAt }).HasDatabaseName("IX_Events_Venue_StartsAt");

            // Колекція квитків доступна ззовні лише для читання, тому EF працює з полем _tickets
            e.HasMany(x => x.Tickets)
                .WithOne()
                .HasForeignKey(t => t.EventId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Navigation(x => x.Tickets).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<Ticket>(t =>
        {
            t.ToTable("Tickets", tb =>
            {
                tb.HasCheckConstraint("CK_Tickets_Price", "\"Price\" >= 0");
                tb.HasCheckConstraint("CK_Tickets_Status", $"\"Status\" IN ({InList<TicketStatus>()})");
                // Проданий, використаний чи повернений квиток обов'язково має власника
                tb.HasCheckConstraint("CK_Tickets_Holder", "\"Status\" IN ('Available', 'Reserved') OR \"HolderEmail\" IS NOT NULL");
            });
            t.HasKey(x => new { x.EventId, x.Id });   // номер квитка унікальний у межах заходу
            t.Property(x => x.Id).ValueGeneratedNever();
            t.Property(x => x.SeatNumber).HasMaxLength(10).IsRequired();
            t.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            t.Property(x => x.Price).HasPrecision(10, 2);
            t.Property(x => x.HolderEmail).HasMaxLength(254);
            t.HasIndex(x => new { x.EventId, x.SeatNumber }).IsUnique().HasDatabaseName("UX_Tickets_Event_Seat");
            t.HasIndex(x => new { x.EventId, x.Status }).HasDatabaseName("IX_Tickets_Event_Status");
        });
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        NormalizeTitles();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        NormalizeTitles();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>Перед збереженням заповнює тіньову колонку назвою у верхньому регістрі.</summary>
    private void NormalizeTitles()
    {
        foreach (var entry in ChangeTracker.Entries<Event>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
                entry.Property<string>(TitleNormalized).CurrentValue = entry.Entity.Title.ToUpperInvariant();
        }
    }

    /// <summary>Перелік допустимих значень enum для обмеження CHECK: 'Concert', 'Theatre', ...</summary>
    private static string InList<T>() where T : struct, Enum =>
        string.Join(", ", Enum.GetNames<T>().Select(n => $"'{n}'"));
}
