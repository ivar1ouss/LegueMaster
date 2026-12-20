IF DB_ID(N'LeagueMaster') IS NULL
    CREATE DATABASE LeagueMaster;
GO

USE LeagueMaster;
GO

CREATE TABLE dbo.competitions (
    id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_competitions PRIMARY KEY,
    name nvarchar(200) NOT NULL,
    CONSTRAINT CK_competitions_name CHECK (LEN(LTRIM(RTRIM(name))) > 0)
);

CREATE TABLE dbo.teams (
    id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_teams PRIMARY KEY,
    name nvarchar(200) NOT NULL,
    CONSTRAINT CK_teams_name CHECK (LEN(LTRIM(RTRIM(name))) > 0)
);

CREATE TABLE dbo.players (
    id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_players PRIMARY KEY,
    team_id int NOT NULL,
    name nvarchar(200) NOT NULL,
    CONSTRAINT FK_players_teams FOREIGN KEY (team_id) REFERENCES dbo.teams(id),
    CONSTRAINT CK_players_name CHECK (LEN(LTRIM(RTRIM(name))) > 0)
);

CREATE TABLE dbo.competition_teams (
    competition_id int NOT NULL,
    team_id int NOT NULL,
    played int NOT NULL CONSTRAINT DF_competition_teams_played DEFAULT 0,
    wins int NOT NULL CONSTRAINT DF_competition_teams_wins DEFAULT 0,
    draws int NOT NULL CONSTRAINT DF_competition_teams_draws DEFAULT 0,
    losses int NOT NULL CONSTRAINT DF_competition_teams_losses DEFAULT 0,
    points int NOT NULL CONSTRAINT DF_competition_teams_points DEFAULT 0,
    CONSTRAINT PK_competition_teams PRIMARY KEY (competition_id, team_id),
    CONSTRAINT FK_competition_teams_competitions FOREIGN KEY (competition_id) REFERENCES dbo.competitions(id),
    CONSTRAINT FK_competition_teams_teams FOREIGN KEY (team_id) REFERENCES dbo.teams(id),
    CONSTRAINT CK_competition_teams_standings CHECK (
        played >= 0 AND wins >= 0 AND draws >= 0 AND losses >= 0 AND points >= 0
        AND CONVERT(bigint, played) = CONVERT(bigint, wins) + draws + losses
        AND CONVERT(bigint, points) = CONVERT(bigint, wins) * 3 + draws
    )
);

CREATE TABLE dbo.matches (
    id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_matches PRIMARY KEY,
    competition_id int NOT NULL,
    home_team_id int NOT NULL,
    away_team_id int NOT NULL,
    scheduled_at datetime2(0) NOT NULL,
    CONSTRAINT FK_matches_home_participant FOREIGN KEY (competition_id, home_team_id)
        REFERENCES dbo.competition_teams(competition_id, team_id),
    CONSTRAINT FK_matches_away_participant FOREIGN KEY (competition_id, away_team_id)
        REFERENCES dbo.competition_teams(competition_id, team_id),
    CONSTRAINT CK_matches_different_teams CHECK (home_team_id <> away_team_id)
);

CREATE TABLE dbo.match_results (
    match_id int NOT NULL CONSTRAINT PK_match_results PRIMARY KEY,
    home_score int NOT NULL,
    away_score int NOT NULL,
    CONSTRAINT FK_match_results_matches FOREIGN KEY (match_id) REFERENCES dbo.matches(id),
    CONSTRAINT CK_match_results_scores CHECK (home_score >= 0 AND away_score >= 0)
);
GO
