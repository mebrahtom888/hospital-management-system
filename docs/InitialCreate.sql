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
GO

CREATE TABLE [Departments] (
    [DepartmentId] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(250) NULL,
    [Location] nvarchar(100) NULL,
    CONSTRAINT [PK_Departments] PRIMARY KEY ([DepartmentId])
);
GO

CREATE TABLE [Patients] (
    [PatientId] int NOT NULL IDENTITY,
    [FullName] nvarchar(100) NOT NULL,
    [Gender] nvarchar(20) NOT NULL,
    [DateOfBirth] date NOT NULL,
    [Address] nvarchar(250) NOT NULL,
    [PhoneNumber] nvarchar(20) NOT NULL,
    [RegistrationDate] datetime2 NOT NULL DEFAULT (GETUTCDATE()),
    CONSTRAINT [PK_Patients] PRIMARY KEY ([PatientId]),
    CONSTRAINT [CK_Patients_Gender] CHECK ([Gender] IN ('Male', 'Female', 'Other'))
);
GO

CREATE TABLE [Users] (
    [UserId] int NOT NULL IDENTITY,
    [Username] nvarchar(50) NOT NULL,
    [PasswordHash] nvarchar(256) NOT NULL,
    [FullName] nvarchar(100) NOT NULL,
    [Role] nvarchar(20) NOT NULL,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    [CreatedAt] datetime2 NOT NULL DEFAULT (GETUTCDATE()),
    CONSTRAINT [PK_Users] PRIMARY KEY ([UserId]),
    CONSTRAINT [CK_Users_Role] CHECK ([Role] IN ('Admin', 'Staff'))
);
GO

CREATE TABLE [Doctors] (
    [DoctorId] int NOT NULL IDENTITY,
    [FullName] nvarchar(100) NOT NULL,
    [Specialization] nvarchar(100) NOT NULL,
    [PhoneNumber] nvarchar(20) NOT NULL,
    [Email] nvarchar(100) NOT NULL,
    [DepartmentId] int NOT NULL,
    CONSTRAINT [PK_Doctors] PRIMARY KEY ([DoctorId]),
    CONSTRAINT [FK_Doctors_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([DepartmentId]) ON DELETE NO ACTION
);
GO

CREATE TABLE [Admissions] (
    [AdmissionId] int NOT NULL IDENTITY,
    [PatientId] int NOT NULL,
    [AdmissionDate] datetime2 NOT NULL,
    [DischargeDate] datetime2 NULL,
    [Ward] nvarchar(50) NOT NULL,
    [RoomNumber] nvarchar(20) NOT NULL,
    [Notes] nvarchar(500) NULL,
    CONSTRAINT [PK_Admissions] PRIMARY KEY ([AdmissionId]),
    CONSTRAINT [CK_Admissions_Dates] CHECK ([DischargeDate] IS NULL OR [DischargeDate] >= [AdmissionDate]),
    CONSTRAINT [FK_Admissions_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([PatientId]) ON DELETE NO ACTION
);
GO

CREATE TABLE [Bills] (
    [BillId] int NOT NULL IDENTITY,
    [PatientId] int NOT NULL,
    [ServiceDescription] nvarchar(250) NOT NULL,
    [TotalAmount] decimal(18,2) NOT NULL,
    [BillDate] datetime2 NOT NULL DEFAULT (GETUTCDATE()),
    [Status] nvarchar(20) NOT NULL DEFAULT N'Unpaid',
    CONSTRAINT [PK_Bills] PRIMARY KEY ([BillId]),
    CONSTRAINT [CK_Bills_Status] CHECK ([Status] IN ('Unpaid', 'Partial', 'Paid')),
    CONSTRAINT [CK_Bills_TotalAmount] CHECK ([TotalAmount] >= 0),
    CONSTRAINT [FK_Bills_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([PatientId]) ON DELETE NO ACTION
);
GO

CREATE TABLE [Appointments] (
    [AppointmentId] int NOT NULL IDENTITY,
    [PatientId] int NOT NULL,
    [DoctorId] int NOT NULL,
    [AppointmentDateTime] datetime2 NOT NULL,
    [Status] nvarchar(20) NOT NULL DEFAULT N'Scheduled',
    [Notes] nvarchar(500) NULL,
    CONSTRAINT [PK_Appointments] PRIMARY KEY ([AppointmentId]),
    CONSTRAINT [CK_Appointments_Status] CHECK ([Status] IN ('Scheduled', 'Completed', 'Cancelled')),
    CONSTRAINT [FK_Appointments_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([DoctorId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Appointments_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([PatientId]) ON DELETE NO ACTION
);
GO

CREATE TABLE [Payments] (
    [PaymentId] int NOT NULL IDENTITY,
    [BillId] int NOT NULL,
    [AmountPaid] decimal(18,2) NOT NULL,
    [PaymentDate] datetime2 NOT NULL DEFAULT (GETUTCDATE()),
    [PaymentMethod] nvarchar(30) NOT NULL,
    [ReferenceNumber] nvarchar(50) NULL,
    CONSTRAINT [PK_Payments] PRIMARY KEY ([PaymentId]),
    CONSTRAINT [CK_Payments_AmountPaid] CHECK ([AmountPaid] > 0),
    CONSTRAINT [CK_Payments_PaymentMethod] CHECK ([PaymentMethod] IN ('Cash', 'Card', 'BankTransfer')),
    CONSTRAINT [FK_Payments_Bills_BillId] FOREIGN KEY ([BillId]) REFERENCES [Bills] ([BillId]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_Admissions_PatientId] ON [Admissions] ([PatientId]);
GO

CREATE INDEX [IX_Appointments_DoctorId_AppointmentDateTime] ON [Appointments] ([DoctorId], [AppointmentDateTime]);
GO

CREATE INDEX [IX_Appointments_PatientId] ON [Appointments] ([PatientId]);
GO

CREATE INDEX [IX_Bills_PatientId] ON [Bills] ([PatientId]);
GO

CREATE UNIQUE INDEX [IX_Departments_Name] ON [Departments] ([Name]);
GO

CREATE INDEX [IX_Doctors_DepartmentId] ON [Doctors] ([DepartmentId]);
GO

CREATE UNIQUE INDEX [IX_Doctors_Email] ON [Doctors] ([Email]);
GO

CREATE INDEX [IX_Patients_PhoneNumber] ON [Patients] ([PhoneNumber]);
GO

CREATE INDEX [IX_Payments_BillId] ON [Payments] ([BillId]);
GO

CREATE UNIQUE INDEX [IX_Users_Username] ON [Users] ([Username]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261213090749_InitialCreate', N'8.0.11');
GO

COMMIT;
GO

