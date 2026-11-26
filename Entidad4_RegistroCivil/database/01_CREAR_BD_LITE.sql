-- ============================================================================
-- SCRIPT DE CREACION Y POBLADO DE BASE DE DATOS: RegistroCivilLite
-- Servidor: 13.184.142.153,1433 (AWS)
-- Motor: Microsoft SQL Server
-- ============================================================================

-- 1. Crear la Base de Datos si no existe
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'RegistroCivilLite')
BEGIN
    CREATE DATABASE RegistroCivilLite;
END
GO

USE RegistroCivilLite;
GO

-- 2. Limpieza de tablas previas si existen (en orden de dependencia)
IF OBJECT_ID('dbo.tramite', 'U') IS NOT NULL DROP TABLE dbo.tramite;
IF OBJECT_ID('dbo.registro_persona', 'U') IS NOT NULL DROP TABLE dbo.registro_persona;
IF OBJECT_ID('dbo.registro_civil', 'U') IS NOT NULL DROP TABLE dbo.registro_civil;
IF OBJECT_ID('dbo.persona', 'U') IS NOT NULL DROP TABLE dbo.persona;
GO

-- 3. Tabla: dbo.persona
CREATE TABLE dbo.persona (
    persona_id BIGINT IDENTITY(1,1) PRIMARY KEY,
    identificacion NVARCHAR(20) NOT NULL UNIQUE,
    nombres NVARCHAR(100) NOT NULL,
    apellidos NVARCHAR(100) NOT NULL,
    sexo CHAR(1) NOT NULL CHECK (sexo IN ('M', 'F', 'O')),
    fecha_nacimiento DATE NULL,
    correo NVARCHAR(120) NULL,
    telefono NVARCHAR(20) NULL,
    direccion_texto NVARCHAR(200) NULL,
    nombre_usuario NVARCHAR(50) NULL,
    contrasena_hash NVARCHAR(255) NULL,
    rol NVARCHAR(30) NULL CHECK (rol IN ('Administrador', 'Funcionario', 'Supervisor', 'Ciudadano')),
    activo BIT NOT NULL DEFAULT 1,
    fecha_registro DATETIME2 NOT NULL DEFAULT SYSDATETIME()
);
GO

-- Indice unico filtrado para nombre_usuario (permite multiples NULLs si alguien no tiene usuario de acceso)
CREATE UNIQUE INDEX IX_persona_nombre_usuario ON dbo.persona(nombre_usuario) WHERE nombre_usuario IS NOT NULL;
GO

-- 4. Tabla: dbo.registro_civil
CREATE TABLE dbo.registro_civil (
    registro_id BIGINT IDENTITY(1,1) PRIMARY KEY,
    tipo_registro NVARCHAR(30) NOT NULL CHECK (tipo_registro IN ('Nacimiento', 'Matrimonio', 'Defuncion', 'Disolucion')),
    numero_inscripcion NVARCHAR(30) NOT NULL UNIQUE,
    fecha_evento DATE NOT NULL,
    hora_evento TIME NULL,
    lugar_evento NVARCHAR(200) NULL,
    agencia_nombre NVARCHAR(120) NULL,
    usuario_registra_id BIGINT NOT NULL CONSTRAINT FK_registro_civil_usuario FOREIGN KEY REFERENCES dbo.persona(persona_id),
    fecha_inscripcion DATE NOT NULL DEFAULT CAST(SYSDATETIME() AS DATE),
    observaciones NVARCHAR(500) NULL
);
GO

-- 5. Tabla: dbo.registro_persona
CREATE TABLE dbo.registro_persona (
    registro_id BIGINT NOT NULL CONSTRAINT FK_registro_persona_registro FOREIGN KEY REFERENCES dbo.registro_civil(registro_id) ON DELETE CASCADE,
    persona_id BIGINT NOT NULL CONSTRAINT FK_registro_persona_persona FOREIGN KEY REFERENCES dbo.persona(persona_id),
    rol_participacion NVARCHAR(30) NOT NULL,
    PRIMARY KEY (registro_id, persona_id, rol_participacion),
    CONSTRAINT CK_participacion_rol CHECK (rol_participacion IN ('Inscrito', 'Madre', 'Padre', 'Contrayente', 'Fallecido', 'Testigo'))
);
GO

-- 6. Tabla: dbo.tramite
CREATE TABLE dbo.tramite (
    tramite_id BIGINT IDENTITY(1,1) PRIMARY KEY,
    numero_tramite NVARCHAR(30) NOT NULL UNIQUE,
    persona_id BIGINT NOT NULL CONSTRAINT FK_tramite_persona FOREIGN KEY REFERENCES dbo.persona(persona_id),
    tipo_tramite NVARCHAR(100) NOT NULL,
    estado NVARCHAR(30) NOT NULL DEFAULT 'Pendiente' CHECK (estado IN ('Pendiente', 'En revisión', 'Aprobado', 'Rechazado', 'Finalizado', 'Cancelado')),
    costo DECIMAL(10,2) NOT NULL DEFAULT 0.00 CHECK (costo >= 0),
    pago_monto DECIMAL(10,2) NULL CHECK (pago_monto >= 0),
    pago_metodo NVARCHAR(30) NULL,
    pago_referencia NVARCHAR(100) NULL,
    codigo_certificado NVARCHAR(40) NULL UNIQUE,
    registro_id BIGINT NULL CONSTRAINT FK_tramite_registro FOREIGN KEY REFERENCES dbo.registro_civil(registro_id),
    agencia_nombre NVARCHAR(120) NULL,
    usuario_asignado_id BIGINT NULL CONSTRAINT FK_tramite_asignado FOREIGN KEY REFERENCES dbo.persona(persona_id),
    fecha_solicitud DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    fecha_resolucion DATETIME2 NULL,
    observaciones NVARCHAR(500) NULL
);
GO

-- 7. Poblado de datos iniciales esenciales
-- A) Usuario Administrador
INSERT INTO dbo.persona (
    identificacion, nombres, apellidos, sexo, fecha_nacimiento, 
    correo, telefono, direccion_texto, nombre_usuario, contrasena_hash, rol, activo
) VALUES (
    '0800000000', 'Administrador', 'Principal DIGERCIC', 'O', '1985-01-01',
    'admin@registrocivil.gob.ec', '022999999', 'Av. Amazonas N37-61 y Villalengua, Quito',
    'admin', '12345', 'Administrador', 1
);

-- B) Ciudadano de prueba (Juan Carlos Pérez Mendoza)
INSERT INTO dbo.persona (
    identificacion, nombres, apellidos, sexo, fecha_nacimiento, 
    correo, telefono, direccion_texto, nombre_usuario, contrasena_hash, rol, activo
) VALUES (
    '0801000001', 'Juan Carlos', 'Pérez Mendoza', 'M', '1990-05-12',
    'juan.perez@ejemplo.com', '0987654321', 'Av. 9 de Octubre 123 y Malecón, Guayaquil',
    'juan.perez', '12345', 'Ciudadano', 1
);

-- Obtener IDs generados
DECLARE @AdminId BIGINT = (SELECT persona_id FROM dbo.persona WHERE identificacion = '0800000000');
DECLARE @CiudadanoId BIGINT = (SELECT persona_id FROM dbo.persona WHERE identificacion = '0801000001');

-- C) Acta de Nacimiento para el ciudadano Juan Carlos
INSERT INTO dbo.registro_civil (
    tipo_registro, numero_inscripcion, fecha_evento, hora_evento, 
    lugar_evento, agencia_nombre, usuario_registra_id, fecha_inscripcion, observaciones
) VALUES (
    'Nacimiento', 'NAC-2026-0001', '1990-05-12', '08:30:00',
    'Quito, Pichincha', 'Agencia Matriz Quito', @AdminId, '1990-05-20',
    'Inscripción de nacimiento certificada en libro oficial'
);

DECLARE @RegistroId BIGINT = SCOPE_IDENTITY();

-- Vincular como 'Inscrito' en registro_persona
INSERT INTO dbo.registro_persona (registro_id, persona_id, rol_participacion)
VALUES (@RegistroId, @CiudadanoId, 'Inscrito');

-- D) Trámite de Cédula finalizada para Juan Carlos
INSERT INTO dbo.tramite (
    numero_tramite, persona_id, tipo_tramite, estado, costo, 
    pago_monto, pago_metodo, pago_referencia, codigo_certificado, 
    registro_id, agencia_nombre, usuario_asignado_id, fecha_solicitud, fecha_resolucion, observaciones
) VALUES (
    'TRM-2026-0001', @CiudadanoId, 'Emisión de Cédula', 'Finalizado', 16.00,
    16.00, 'Transferencia', 'DEP-2026-9874', 'CED-0801000001-2026',
    @RegistroId, 'Agencia Matriz Quito', @AdminId, '2026-01-10 09:00:00', '2026-01-10 10:30:00',
    'Cédula de identidad física y electrónica emitida satisfactoriamente'
);
GO
