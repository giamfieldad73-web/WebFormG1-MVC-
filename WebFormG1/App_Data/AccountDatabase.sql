IF DB_ID('AccountDemo') IS NULL
BEGIN
	CREATE DATABASE AccountDemo;
END
GO

USE AccountDemo;
GO

IF OBJECT_ID('dbo.Login', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.Login
	(
		LoginId INT IDENTITY(1,1) PRIMARY KEY,
		Username NVARCHAR(50) NOT NULL UNIQUE,
		Password NVARCHAR(100) NOT NULL
	);
END
GO

IF OBJECT_ID('dbo.Registration', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.Registration
	(
		RegistrationId INT IDENTITY(1,1) PRIMARY KEY,
		LoginId INT NOT NULL UNIQUE,
		FirstName NVARCHAR(50) NOT NULL,
		MiddleName NVARCHAR(50) NULL,
		LastName NVARCHAR(50) NOT NULL,
		Birthday DATE NOT NULL,
		Address NVARCHAR(150) NOT NULL,
		Barangay NVARCHAR(100) NOT NULL,
		Municipality NVARCHAR(100) NOT NULL,
		CONSTRAINT FK_Registration_Login FOREIGN KEY (LoginId)
			REFERENCES dbo.Login(LoginId)
	);
END
GO

IF OBJECT_ID('dbo.PasswordRecovery', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.PasswordRecovery
	(
		RecoveryId INT IDENTITY(1,1) PRIMARY KEY,
		LoginId INT NOT NULL UNIQUE,
		Email NVARCHAR(100) NOT NULL,
		PhoneNumber NVARCHAR(30) NOT NULL,
		CONSTRAINT FK_PasswordRecovery_Login FOREIGN KEY (LoginId)
			REFERENCES dbo.Login(LoginId)
	);
END
GO

