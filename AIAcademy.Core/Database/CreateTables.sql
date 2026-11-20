-- Creates the tables for storing the AI Academy world.
-- Run against the AIAcademyDb database on (localdb)\MSSQLLocalDB.

IF OBJECT_ID('dbo.Robots', 'U') IS NOT NULL DROP TABLE dbo.Robots;
IF OBJECT_ID('dbo.Groups', 'U') IS NOT NULL DROP TABLE dbo.Groups;

CREATE TABLE dbo.Groups
(
    Id   INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL UNIQUE
);

CREATE TABLE dbo.Robots
(
    Id            UNIQUEIDENTIFIER PRIMARY KEY,
    Type          NVARCHAR(20)  NOT NULL,
    Name          NVARCHAR(100) NOT NULL,
    BatteryLevel  INT NOT NULL CHECK (BatteryLevel BETWEEN 0 AND 100),
    ReactionCount INT NOT NULL CHECK (ReactionCount >= 0),
    GroupId       INT NOT NULL
        REFERENCES dbo.Groups(Id)   -- foreign key: each robot belongs to one group
);