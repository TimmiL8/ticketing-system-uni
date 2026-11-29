namespace TicketingSystem.Infrastructure.Data;

/// <summary>
/// Правило, яке зачіпає дві таблиці (кількість місць заходу не більша за місткість майданчика),
/// не можна описати обмеженням CHECK, тому в PostgreSQL його забезпечує тригер PL/pgSQL.
/// SQL додається до міграції InitialCreate викликом migrationBuilder.Sql(...).
/// </summary>
public static class SqlTriggers
{
    public const string Create = """
        CREATE OR REPLACE FUNCTION check_event_capacity() RETURNS trigger AS $$
        BEGIN
            IF NEW."Capacity" > (SELECT "Seats" FROM "Venues" WHERE "Id" = NEW."VenueId") THEN
                RAISE EXCEPTION 'Кількість місць заходу перевищує місткість майданчика'
                    USING ERRCODE = 'check_violation';
            END IF;
            RETURN NEW;
        END;
        $$ LANGUAGE plpgsql;

        CREATE TRIGGER "TR_Events_Capacity"
            BEFORE INSERT OR UPDATE OF "Capacity", "VenueId" ON "Events"
            FOR EACH ROW EXECUTE FUNCTION check_event_capacity();
        """;

    public const string Drop = """
        DROP TRIGGER IF EXISTS "TR_Events_Capacity" ON "Events";
        DROP FUNCTION IF EXISTS check_event_capacity();
        """;
}
