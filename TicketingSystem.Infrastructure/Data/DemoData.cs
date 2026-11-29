using Microsoft.EntityFrameworkCore;
using TicketingSystem.Domain.Entities;
using TicketingSystem.Domain.Enums;

namespace TicketingSystem.Infrastructure.Data;

/// <summary>
/// Стартові дані для порожньої бази. Створюються через доменні операції,
/// тому стани заходів і квитків завжди узгоджені.
/// </summary>
public static class DemoData
{
    public static async Task<bool> SeedAsync(TicketingDbContext db)
    {
        if (await db.Venues.AnyAsync())
            return false;

        var philharmonic = new Venue("Національна філармонія", "Київ", 300);
        var arena = new Venue("Арена Львів", "Львів", 34915);
        var club = new Venue("Клуб «Палац»", "Івано-Франківськ", 120);
        var drama = new Venue("Драмтеатр ім. І. Франка", "Івано-Франківськ", 450);

        var concert = new Event("Новорічний концерт симфонічного оркестру", philharmonic,
            EventCategory.Concert, new DateTime(2026, 12, 30, 19, 0, 0), 12, 650m);
        concert.OpenSales();
        foreach (var seat in new[] { "A-3", "A-4", "B-1", "B-2" })
            concert.SellTicket(seat, $"guest.{seat.ToLower()}@example.com");

        var football = new Event("Футбол: Карпати – Шахтар", arena,
            EventCategory.Sport, new DateTime(2027, 3, 14, 17, 30, 0), 20, 300m);
        football.OpenSales();
        football.SellTicket("A-1", "fan@example.com");

        var standup = new Event("Стендап-вечір у франківському клубі", club,
            EventCategory.StandUp, new DateTime(2027, 1, 22, 20, 0, 0), 60, 350m);

        var play = new Event("Вистава «Конотопська відьма»", drama,
            EventCategory.Theatre, new DateTime(2026, 12, 12, 18, 0, 0), 10, 250m);
        play.OpenSales();
        play.SellTicket("A-5", "viewer1@example.com");
        play.SellTicket("A-6", "viewer2@example.com");
        play.Cancel();

        db.Venues.AddRange(philharmonic, arena, club, drama);
        db.Events.AddRange(concert, football, standup, play);
        await db.SaveChangesAsync();
        return true;
    }
}
