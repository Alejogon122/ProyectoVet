-- Actualización aditiva para bases existentes creadas con EnsureCreated.
-- Las citas anteriores conservan IdServicio = NULL. No se insertan servicios ficticios.
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @lockResult int;
    EXEC @lockResult = sys.sp_getapplock
        @Resource = N'ProyectoVet_CatalogoServicios_v1',
        @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000;
    IF @lockResult < 0 THROW 51000, 'No se pudo bloquear la actualización del catálogo de servicios.', 1;

    IF OBJECT_ID(N'dbo.Servicios', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Servicios (
            IdServicio int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Servicios PRIMARY KEY,
            NombreServicio nvarchar(120) NOT NULL,
            Descripcion nvarchar(1000) NOT NULL,
            DuracionMinutos int NOT NULL,
            Activo bit NOT NULL CONSTRAINT DF_Servicios_Activo DEFAULT (1),
            CONSTRAINT CK_Servicios_Duracion CHECK (DuracionMinutos BETWEEN 5 AND 480),
            CONSTRAINT CK_Servicios_Nombre CHECK (LEN(LTRIM(RTRIM(NombreServicio))) > 0),
            CONSTRAINT CK_Servicios_Descripcion CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0)
        );
    END;
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Servicios') AND name = N'UQ_Servicios_Nombre')
        CREATE UNIQUE INDEX UQ_Servicios_Nombre ON dbo.Servicios(NombreServicio);
    IF COL_LENGTH(N'dbo.Citas', N'IdServicio') IS NULL
        ALTER TABLE dbo.Citas ADD IdServicio int NULL;
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.Citas') AND name = N'FK_Citas_Servicios')
        EXEC(N'ALTER TABLE dbo.Citas ADD CONSTRAINT FK_Citas_Servicios FOREIGN KEY (IdServicio) REFERENCES dbo.Servicios(IdServicio)');
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Citas') AND name = N'IX_Citas_IdServicio')
        EXEC(N'CREATE INDEX IX_Citas_IdServicio ON dbo.Citas(IdServicio)');
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
