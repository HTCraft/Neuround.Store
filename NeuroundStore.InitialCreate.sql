IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
CREATE TABLE [UserAccounts] (
    [Id] uniqueidentifier NOT NULL,
    [Email] nvarchar(255) NOT NULL,
    [NormalizedEmail] nvarchar(255) NOT NULL,
    [UserName] nvarchar(64) NOT NULL,
    [NormalizedUserName] nvarchar(64) NOT NULL,
    [PasswordHash] nvarchar(max) NOT NULL,
    [IsEmailVerified] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [LastLoginAtUtc] datetime2 NULL,
    [FailedLoginAttempts] int NOT NULL DEFAULT 0,
    [LockoutEndUtc] datetime2 NULL,
    CONSTRAINT [PK_UserAccounts] PRIMARY KEY ([Id])
);

CREATE TABLE [EmailVerificationCodes] (
    [Id] uniqueidentifier NOT NULL,
    [UserAccountId] uniqueidentifier NOT NULL,
    [CodeHash] nvarchar(128) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [ExpiresAtUtc] datetime2 NOT NULL,
    [UsedAtUtc] datetime2 NULL,
    [Attempts] int NOT NULL DEFAULT 0,
    CONSTRAINT [PK_EmailVerificationCodes] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EmailVerificationCodes_UserAccounts_UserAccountId] FOREIGN KEY ([UserAccountId]) REFERENCES [UserAccounts] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [RefreshTokens] (
    [Id] uniqueidentifier NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    [TokenHash] nvarchar(64) NOT NULL,
    [FamilyId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [ExpiresAtUtc] datetime2 NOT NULL,
    [RevokedAtUtc] datetime2 NULL,
    [ReplacedByTokenId] uniqueidentifier NULL,
    CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RefreshTokens_RefreshTokens_ReplacedByTokenId] FOREIGN KEY ([ReplacedByTokenId]) REFERENCES [RefreshTokens] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RefreshTokens_UserAccounts_UserId] FOREIGN KEY ([UserId]) REFERENCES [UserAccounts] ([Id]) ON DELETE CASCADE
);

CREATE INDEX [IX_EmailVerificationCodes_ExpiresAtUtc] ON [EmailVerificationCodes] ([ExpiresAtUtc]);

CREATE INDEX [IX_EmailVerificationCodes_UserAccountId] ON [EmailVerificationCodes] ([UserAccountId]);

CREATE INDEX [IX_RefreshTokens_ExpiresAtUtc] ON [RefreshTokens] ([ExpiresAtUtc]);

CREATE INDEX [IX_RefreshTokens_FamilyId] ON [RefreshTokens] ([FamilyId]);

CREATE INDEX [IX_RefreshTokens_ReplacedByTokenId] ON [RefreshTokens] ([ReplacedByTokenId]);

CREATE UNIQUE INDEX [IX_RefreshTokens_TokenHash] ON [RefreshTokens] ([TokenHash]);

CREATE INDEX [IX_RefreshTokens_UserId] ON [RefreshTokens] ([UserId]);

CREATE UNIQUE INDEX [IX_UserAccounts_NormalizedEmail] ON [UserAccounts] ([NormalizedEmail]);

CREATE UNIQUE INDEX [IX_UserAccounts_NormalizedUserName] ON [UserAccounts] ([NormalizedUserName]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261222171550_InitialCreate', N'10.0.0');

COMMIT;
GO

