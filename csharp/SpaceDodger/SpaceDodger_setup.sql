-- Script pentru SQL Server Management Studio (SSMS)
-- Optional: jocul creeaza singur baza de date si tabelele la prima pornire.
-- Ruleaza scriptul doar daca vrei sa le creezi manual.

IF DB_ID(N'SpaceDodger') IS NULL
    CREATE DATABASE SpaceDodger;
GO

USE SpaceDodger;
GO

IF OBJECT_ID(N'dbo.Players', N'U') IS NULL
    CREATE TABLE dbo.Players (
        Id   INT IDENTITY(1,1) PRIMARY KEY,
        Name NVARCHAR(20) NOT NULL UNIQUE
    );
GO

IF OBJECT_ID(N'dbo.Scores', N'U') IS NULL
    CREATE TABLE dbo.Scores (
        Id       INT IDENTITY(1,1) PRIMARY KEY,
        PlayerId INT NOT NULL REFERENCES dbo.Players(Id),
        Score    INT NOT NULL,
        PlayedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
    );
GO

-- Interogari utile pentru verificare / prezentare:

-- Top 10 scoruri
SELECT TOP 10 p.Name, s.Score, s.PlayedAt
FROM dbo.Scores s JOIN dbo.Players p ON p.Id = s.PlayerId
ORDER BY s.Score DESC;

-- Recordul si numarul de partide pentru fiecare jucator
SELECT p.Name, COUNT(*) AS Partide, MAX(s.Score) AS Record, AVG(s.Score) AS ScorMediu
FROM dbo.Scores s JOIN dbo.Players p ON p.Id = s.PlayerId
GROUP BY p.Name
ORDER BY Record DESC;
