USE LeagueMaster;
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;

INSERT INTO dbo.competitions (name) VALUES (N'Кубок города');
DECLARE @city_cup int = SCOPE_IDENTITY();
INSERT INTO dbo.competitions (name) VALUES (N'Осенний турнир');
DECLARE @autumn int = SCOPE_IDENTITY();

INSERT INTO dbo.teams (name) VALUES (N'Сокол');
DECLARE @sokol int = SCOPE_IDENTITY();
INSERT INTO dbo.teams (name) VALUES (N'Олимп');
DECLARE @olimp int = SCOPE_IDENTITY();
INSERT INTO dbo.teams (name) VALUES (N'Витязь');
DECLARE @vityaz int = SCOPE_IDENTITY();
INSERT INTO dbo.teams (name) VALUES (N'Старт');
DECLARE @start int = SCOPE_IDENTITY();

INSERT INTO dbo.players (team_id, name)
VALUES (@sokol, N'Алексей Иванов'), (@sokol, N'Иван Петров'),
       (@olimp, N'Дмитрий Соколов'), (@olimp, N'Максим Орлов'),
       (@vityaz, N'Павел Смирнов'), (@start, N'Никита Волков');

INSERT INTO dbo.competition_teams (competition_id, team_id, played, wins, draws, losses, points)
VALUES (@city_cup, @sokol, 2, 1, 1, 0, 4),
       (@city_cup, @olimp, 2, 0, 1, 1, 1),
       (@city_cup, @vityaz, 2, 0, 2, 0, 2),
       (@city_cup, @start, 0, 0, 0, 0, 0),
       (@autumn, @olimp, 0, 0, 0, 0, 0),
       (@autumn, @start, 0, 0, 0, 0, 0);

INSERT INTO dbo.matches (competition_id, home_team_id, away_team_id, scheduled_at)
VALUES (@city_cup, @sokol, @olimp, '2026-11-01T12:00:00');
DECLARE @match1 int = SCOPE_IDENTITY();
INSERT INTO dbo.matches (competition_id, home_team_id, away_team_id, scheduled_at)
VALUES (@city_cup, @vityaz, @sokol, '2026-11-02T12:00:00');
DECLARE @match2 int = SCOPE_IDENTITY();
INSERT INTO dbo.matches (competition_id, home_team_id, away_team_id, scheduled_at)
VALUES (@city_cup, @olimp, @vityaz, '2026-11-03T12:00:00');
DECLARE @match3 int = SCOPE_IDENTITY();
INSERT INTO dbo.matches (competition_id, home_team_id, away_team_id, scheduled_at)
VALUES (@city_cup, @start, @sokol, '2026-11-10T12:00:00'),
       (@autumn, @olimp, @start, '2026-11-15T12:00:00');

INSERT INTO dbo.match_results (match_id, home_score, away_score)
VALUES (@match1, 2, 1), (@match2, 1, 1), (@match3, 0, 0);

COMMIT TRANSACTION;
GO
