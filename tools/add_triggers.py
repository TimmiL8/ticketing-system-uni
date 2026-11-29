#!/usr/bin/env python3
"""Додає до згенерованої міграції InitialCreate SQL тригера (SqlTriggers.Create / Drop)."""
import glob

path = glob.glob('TicketingSystem.Infrastructure/Data/Migrations/*_InitialCreate.cs')[0]
s = open(path, encoding='utf-8').read()
if 'SqlTriggers' not in s:
    up = s.index('protected override void Up(MigrationBuilder migrationBuilder)')
    down = s.index('protected override void Down(MigrationBuilder migrationBuilder)')
    end_up = s.rindex('        }', up, down)
    s = (s[:end_up]
         + '\n            // Правило для двох таблиць (місця заходу <= місткість майданчика) забезпечує тригер\n'
         + '            migrationBuilder.Sql(SqlTriggers.Create);\n' + s[end_up:])
    down = s.index('protected override void Down(MigrationBuilder migrationBuilder)')
    body = s.index('{', down) + 1
    s = s[:body] + '\n            migrationBuilder.Sql(SqlTriggers.Drop);\n' + s[body:]
    open(path, 'w', encoding='utf-8').write(s)
print(path.split('/')[-1] + ': додано migrationBuilder.Sql(SqlTriggers.Create) в Up() і SqlTriggers.Drop в Down()')
