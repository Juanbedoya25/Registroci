-- ============================================================================
-- SCRIPT DE CONSULTAS Y DEMOSTRACION EN VIVO PARA SUSTENTACION (SSMS)
-- PROYECTO: Registro Civil Lite (Entidad 4)
-- SERVIDOR: 13.184.142.153,1433 (AWS)
-- BASE DE DATOS: RegistroCivilLite
-- ============================================================================

USE [RegistroCivilLite];
GO

-- ============================================================================
-- 1. CONSULTA DE LAS 4 TABLAS ESENCIALES (ARQUITECTURA SIMPLIFICADA)
-- ============================================================================

-- Tabla 1: Personas y Usuarios Unificados
SELECT 
    persona_id,
    identificacion AS [Cedula],
    CONCAT(nombres, ' ', apellidos) AS [Nombre Completo],
    sexo,
    fecha_nacimiento,
    correo,
    telefono,
    nombre_usuario AS [Usuario],
    contrasena_hash AS [Password/Hash],
    rol AS [Rol Sistema],
    activo AS [Activo],
    fecha_registro
FROM dbo.persona
ORDER BY persona_id ASC;
GO

-- Tabla 2: Registro Civil (Libros Oficiales de Actos)
SELECT 
    r.registro_id,
    r.tipo_registro AS [Tipo Acta],
    r.numero_inscripcion AS [Nro Inscripcion],
    r.fecha_evento AS [Fecha Evento],
    r.lugar_evento AS [Lugar],
    r.agencia_nombre AS [Agencia],
    CONCAT(p.nombres, ' ', p.apellidos) AS [Funcionario que Registro],
    r.fecha_inscripcion AS [Fecha Asentada],
    r.observaciones
FROM dbo.registro_civil r
INNER JOIN dbo.persona p ON r.usuario_registra_id = p.persona_id;
GO

-- Tabla 3: Registro de Participantes en Actas (Relación M:N)
SELECT 
    rp.registro_id,
    r.numero_inscripcion,
    r.tipo_registro,
    rp.rol_participacion AS [Rol Participante],
    p.identificacion AS [Cedula],
    CONCAT(p.nombres, ' ', p.apellidos) AS [Ciudadano Participante]
FROM dbo.registro_persona rp
INNER JOIN dbo.registro_civil r ON rp.registro_id = r.registro_id
INNER JOIN dbo.persona p ON rp.persona_id = p.persona_id;
GO

-- Tabla 4: Trámites Ciudadanos y Emisión de Cédula
SELECT 
    t.tramite_id,
    t.numero_tramite AS [Nro Tramite],
    p.identificacion AS [Cedula Solicitante],
    CONCAT(p.nombres, ' ', p.apellidos) AS [Ciudadano],
    t.tipo_tramite AS [Tipo Tramite],
    t.estado AS [Estado],
    t.costo AS [Arancel ($)],
    t.codigo_certificado AS [Certificado Cedula Oficial],
    CONCAT(op.nombres, ' ', op.apellidos) AS [Funcionario Asignado],
    t.fecha_solicitud,
    t.fecha_resolucion
FROM dbo.tramite t
INNER JOIN dbo.persona p ON t.persona_id = p.persona_id
LEFT JOIN dbo.persona op ON t.usuario_asignado_id = op.persona_id
ORDER BY t.fecha_solicitud DESC;
GO


-- ============================================================================
-- 2. CONSULTA INTEGRAL CON JOIN (EXPEDIENTE CIUDADANO EN 1 SOLA VISTA)
-- Demuestra a los evaluadores la integridad referencial y cómo se vincula todo
-- ============================================================================
SELECT 
    p.identificacion AS [Cédula],
    CONCAT(p.nombres, ' ', p.apellidos) AS [Ciudadano],
    p.sexo AS [Sexo],
    p.fecha_nacimiento AS [Nacimiento],
    ISNULL(t.estado, 'Sin Trámite') AS [Estado Cédula],
    ISNULL(t.codigo_certificado, 'No Emitida') AS [Código Cédula],
    ISNULL(r.tipo_registro, 'Sin Registro') AS [Último Acto Civil],
    ISNULL(r.numero_inscripcion, 'N/A') AS [Acta Inscripción],
    ISNULL(rp.rol_participacion, 'N/A') AS [Rol en Acta]
FROM dbo.persona p
LEFT JOIN dbo.tramite t ON p.persona_id = t.persona_id
LEFT JOIN dbo.registro_persona rp ON p.persona_id = rp.persona_id
LEFT JOIN dbo.registro_civil r ON rp.registro_id = r.registro_id
WHERE p.rol = 'Ciudadano'
ORDER BY p.persona_id ASC;
GO


-- ============================================================================
-- 3. INSERT MANUAL DESDE SSMS PARA DEMOSTRAR EN VIVO (CONTRASEÑA EN TEXTO PLANO)
-- Demuestra que la API acepta tanto contraseñas en texto plano ('12345') como hashes
-- ============================================================================

-- A) Insertar un nuevo ciudadano manualmente:
DECLARE @NuevaCedula NVARCHAR(20) = '0802767129'; -- Cédula válida (Módulo 10)

IF NOT EXISTS (SELECT 1 FROM dbo.persona WHERE identificacion = @NuevaCedula)
BEGIN
    INSERT INTO dbo.persona (
        identificacion, nombres, apellidos, sexo, fecha_nacimiento, 
        correo, telefono, direccion_texto, nombre_usuario, contrasena_hash, rol, activo
    ) VALUES (
        @NuevaCedula, 
        'Jimar Alexis', 
        'Mina Caicedo', 
        'M', 
        '1996-08-22',
        'jimar.mina@ejemplo.com', 
        '0994567890', 
        'Av. San Rafael y Las Palmas, Esmeraldas',
        'jimar.mina', 
        '12345',          -- <== CONTRASEÑA EN TEXTO PLANO (La API la valida directo)
        'Ciudadano', 
        1
    );

    PRINT 'Ciudadano creado manualmente en SSMS con clave 12345. Puede iniciar sesión de inmediato en la web.';
END
ELSE
BEGIN
    PRINT 'El ciudadano ya existía en la base de datos.';
END
GO


-- ============================================================================
-- 4. INSERT MANUAL DE SOLICITUD DE CÉDULA DIRECTO EN SSMS
-- ============================================================================
DECLARE @CiudadanoId BIGINT = (SELECT persona_id FROM dbo.persona WHERE identificacion = '0802767129');

IF @CiudadanoId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.tramite WHERE persona_id = @CiudadanoId)
BEGIN
    INSERT INTO dbo.tramite (
        numero_tramite,
        persona_id,
        tipo_tramite,
        estado,
        costo,
        pago_monto,
        pago_metodo,
        pago_referencia,
        agencia_nombre,
        fecha_solicitud,
        observaciones
    ) VALUES (
        'TRM-SSMS-2026',
        @CiudadanoId,
        'Emisión de Cédula',
        'Pendiente',
        16.00,
        16.00,
        'Ventanilla',
        'DEP-SSMS-001',
        'Agencia Matriz Quito',
        SYSDATETIME(),
        'Solicitud ingresada manualmente para prueba en vivo'
    );

    PRINT 'Trámite pendiente creado en SSMS. Al actualizar la pantalla de Administrador, aparecerá en la lista.';
END
GO


-- ============================================================================
-- 5. RESOLVER / EMITIR CÉDULA MANUALMENTE MEDIANTE UPDATE EN SSMS
-- ============================================================================
DECLARE @AdminId BIGINT = (SELECT persona_id FROM dbo.persona WHERE nombre_usuario = 'admin');

UPDATE dbo.tramite
SET 
    estado = 'Finalizado',
    codigo_certificado = 'CED-0802767129-SSMS-OK',
    usuario_asignado_id = @AdminId,
    fecha_resolucion = SYSDATETIME(),
    observaciones = 'Cédula aprobada y resuelta directamente desde SSMS'
WHERE numero_tramite = 'TRM-SSMS-2026';

PRINT 'Trámite resuelto en SSMS. En la pantalla del Ciudadano aparecerá de inmediato como Emitida.';
GO
