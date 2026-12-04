-- Operaciones del ERP. Ejecutar después del esquema, triggers, passkeys y migración 007.
SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Acceso_Ingresar
    @usuario nvarchar(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT u.id_usuario,e.nombre,u.contrasena_hash,u.activo,e.activo AS empleado_activo,
    u.bloqueado_hasta,u.debe_cambiar_contrasena,u.version_fila,u.intentos_fallidos
    FROM dbo.Usuario u WITH (UPDLOCK,HOLDLOCK) JOIN dbo.Empleado e ON e.id_empleado=u.id_empleado
    WHERE u.nombre_usuario_normalizado=UPPER(LTRIM(RTRIM(@usuario)))
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Acceso_Ingresar_2
AS
BEGIN
    SET NOCOUNT ON;
    SELECT SYSUTCDATETIME()
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Acceso_Ingresar_3
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Usuario SET intentos_fallidos=CASE WHEN bloqueado_hasta IS NOT NULL AND bloqueado_hasta<=SYSUTCDATETIME() THEN 1 ELSE intentos_fallidos+1 END,
    bloqueado_hasta=CASE WHEN bloqueado_hasta IS NOT NULL AND bloqueado_hasta<=SYSUTCDATETIME() THEN NULL
        WHEN intentos_fallidos>=4 THEN DATEADD(minute,15,SYSUTCDATETIME()) ELSE NULL END
    WHERE id_usuario=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Acceso_Ingresar_4
    @id int = NULL,
    @usuario nvarchar(50) = NULL,
    @resultado varchar(30) = NULL,
    @equipo nvarchar(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.EventoAcceso(id_usuario,nombre_intentado,resultado,equipo) VALUES(@id,@usuario,@resultado,@equipo)
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Acceso_Ingresar_5
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT r.nombre FROM dbo.UsuarioRol ur JOIN dbo.Rol r ON r.id_rol=ur.id_rol WHERE ur.id_usuario=@id AND ur.activo=1 AND r.activo=1 ORDER BY r.nombre
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Acceso_Ingresar_6
    @id int = NULL,
    @token binary(32) = NULL,
    @equipo nvarchar(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Usuario SET intentos_fallidos=0,bloqueado_hasta=NULL,ultimo_acceso_en=SYSUTCDATETIME() WHERE id_usuario=@id;
    INSERT dbo.SesionUsuario(id_usuario,token_hash,version_seguridad,expira_en,equipo)
    SELECT id_usuario,@token,version_seguridad,DATEADD(hour,8,SYSUTCDATETIME()),@equipo FROM dbo.Usuario WHERE id_usuario=@id;
    SELECT CONVERT(bigint,SCOPE_IDENTITY());
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Acceso_CrearAdministradorTemporal
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM dbo.Usuario WITH (UPDLOCK,HOLDLOCK)
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Acceso_CrearAdministradorTemporal_2
    @hash nvarchar(512) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @tienda int, @empleado int, @rol int, @usuario int;
    SELECT @rol=id_rol FROM dbo.Rol WITH (UPDLOCK,HOLDLOCK) WHERE codigo='ADMINISTRADOR' AND activo=1;
    IF @rol IS NULL
    BEGIN
        IF EXISTS(SELECT 1 FROM dbo.Rol WHERE codigo='ADMINISTRADOR')
            THROW 50001, 'El rol ADMINISTRADOR esta inactivo. Reactivelo mediante administracion de la base.', 1;
        INSERT dbo.Rol(codigo,nombre,descripcion) VALUES('ADMINISTRADOR',N'Administrador',N'Administracion del sistema');
        SET @rol=CONVERT(int,SCOPE_IDENTITY());
    END;
    SELECT @empleado=id_empleado FROM dbo.Empleado WITH (UPDLOCK,HOLDLOCK) WHERE codigo='ADMIN-INICIAL' AND activo=1;
    IF @empleado IS NULL
    BEGIN
        IF EXISTS(SELECT 1 FROM dbo.Empleado WHERE codigo='ADMIN-INICIAL')
            THROW 50002, 'El empleado ADMIN-INICIAL esta inactivo. Revise la configuracion inicial.', 1;
        SELECT TOP(1) @tienda=id_tienda FROM dbo.Tienda WITH (UPDLOCK,HOLDLOCK) WHERE activo=1 ORDER BY id_tienda;
        IF @tienda IS NULL
        BEGIN
            IF EXISTS(SELECT 1 FROM dbo.Tienda WHERE codigo='INICIAL')
                THROW 50003, 'La tienda INICIAL esta inactiva. Revise la configuracion inicial.', 1;
            INSERT dbo.Tienda(codigo,nombre) VALUES('INICIAL',N'Tienda inicial');
            SET @tienda=CONVERT(int,SCOPE_IDENTITY());
        END;
        INSERT dbo.Empleado(codigo,nombre,id_tienda) VALUES('ADMIN-INICIAL',N'Administrador temporal',@tienda);
        SET @empleado=CONVERT(int,SCOPE_IDENTITY());
    END;
    INSERT dbo.Usuario(id_empleado,nombre_usuario,contrasena_hash,debe_cambiar_contrasena)
        VALUES(@empleado,N'admin',@hash,1);
    SET @usuario=CONVERT(int,SCOPE_IDENTITY());
    INSERT dbo.UsuarioRol(id_usuario,id_rol) VALUES(@usuario,@rol);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Acceso_CambiarClave
    @hash nvarchar(512) = NULL,
    @id int = NULL,
    @version varbinary(32) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    EXEC sys.sp_set_session_context @key=N'id_usuario',@value=@id;
    UPDATE u SET contrasena_hash=@hash,debe_cambiar_contrasena=0,intentos_fallidos=0,bloqueado_hasta=NULL,
    contrasena_actualizada_en=SYSUTCDATETIME(),actualizado_en=SYSUTCDATETIME()
    FROM dbo.Usuario u JOIN dbo.Empleado e ON e.id_empleado=u.id_empleado
    WHERE u.id_usuario=@id AND u.version_fila=@version AND u.activo=1 AND e.activo=1 AND u.debe_cambiar_contrasena=1;
    SELECT CONVERT(int,@@ROWCOUNT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Acceso_Vigente
    @sesion bigint = NULL,
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM dbo.SesionUsuario s JOIN dbo.Usuario u ON u.id_usuario=s.id_usuario
    JOIN dbo.Empleado e ON e.id_empleado=u.id_empleado
    WHERE s.id_sesion=@sesion AND s.id_usuario=@id AND s.revocada_en IS NULL AND s.expira_en>SYSUTCDATETIME()
    AND s.version_seguridad=u.version_seguridad AND u.activo=1 AND e.activo=1 AND u.debe_cambiar_contrasena=0
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Acceso_Cerrar
    @sesion bigint = NULL,
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    EXEC sys.sp_set_session_context @key=N'id_usuario',@value=@id;
    UPDATE dbo.SesionUsuario SET revocada_en=SYSUTCDATETIME()
    WHERE id_sesion=@sesion AND id_usuario=@id AND revocada_en IS NULL;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_ClientesActivos
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_cliente,nombre,telefono,correo,documento_fiscal
    FROM dbo.Cliente WHERE activo=1 ORDER BY nombre,id_cliente
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Listar
    @estado varchar(20) = NULL,
    @buscar nvarchar(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT a.id_apartado AS Id,c.nombre AS Cliente,t.nombre AS Tienda,a.fecha AS FechaUTC,a.vence_en AS VenceUTC,a.estado AS Estado,
        total.total AS Total,ISNULL(ab.Monto,0) AS Abonado,total.total-ISNULL(ab.Monto,0) AS Saldo,
        ISNULL(ab.Monto,0)-ISNULL(re.Monto,0) AS Reembolsable,a.id_venta AS Venta,a.version_fila,a.id_tienda,a.id_cliente
    FROM dbo.Apartado a JOIN dbo.Cliente c ON c.id_cliente=a.id_cliente JOIN dbo.Tienda t ON t.id_tienda=a.id_tienda
    JOIN dbo.vw_ApartadoTotal total ON total.id_apartado=a.id_apartado
    OUTER APPLY(SELECT SUM(monto) AS Monto FROM dbo.AbonoApartado WHERE id_apartado=a.id_apartado) ab
    OUTER APPLY(SELECT SUM(r.monto) AS Monto FROM dbo.Reembolso r JOIN dbo.AbonoApartado b ON b.id_abono=r.id_abono WHERE b.id_apartado=a.id_apartado) re
    WHERE (@estado='' OR a.estado=@estado) AND (@buscar='' OR CHARINDEX(@buscar,c.nombre)>0
        OR CHARINDEX(@buscar,t.nombre)>0 OR CHARINDEX(@buscar,CONVERT(nvarchar(20),a.id_apartado))>0)
    ORDER BY a.id_apartado DESC
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Obtener
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT a.id_apartado AS Id,c.nombre AS Cliente,t.nombre AS Tienda,a.fecha AS FechaUTC,a.vence_en AS VenceUTC,a.estado AS Estado,
        total.total AS Total,ISNULL(ab.Monto,0) AS Abonado,total.total-ISNULL(ab.Monto,0) AS Saldo,
        ISNULL(ab.Monto,0)-ISNULL(re.Monto,0) AS Reembolsable,a.id_venta AS Venta,a.version_fila,a.id_tienda,a.id_cliente
    FROM dbo.Apartado a JOIN dbo.Cliente c ON c.id_cliente=a.id_cliente JOIN dbo.Tienda t ON t.id_tienda=a.id_tienda
    JOIN dbo.vw_ApartadoTotal total ON total.id_apartado=a.id_apartado
    OUTER APPLY(SELECT SUM(monto) AS Monto FROM dbo.AbonoApartado WHERE id_apartado=a.id_apartado) ab
    OUTER APPLY(SELECT SUM(r.monto) AS Monto FROM dbo.Reembolso r JOIN dbo.AbonoApartado b ON b.id_abono=r.id_abono WHERE b.id_apartado=a.id_apartado) re WHERE a.id_apartado=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Obtener_2
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.nombre AS Producto,d.cantidad AS Cantidad,d.precio_unitario AS Precio,d.subtotal AS Subtotal,d.tasa_isv AS TasaISV,d.isv AS ISV,d.total_linea AS Importe
    FROM dbo.DetalleApartado d JOIN dbo.Producto p ON p.id_producto=d.id_producto WHERE d.id_apartado=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Obtener_3
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT a.id_abono AS Id,a.fecha AS FechaUTC,m.nombre AS Metodo,a.monto AS Monto,a.referencia AS Referencia,a.id_pago_venta AS PagoVenta,
        a.monto-ISNULL((SELECT SUM(r.monto) FROM dbo.Reembolso r WHERE r.id_abono=a.id_abono),0) AS Reembolsable
    FROM dbo.AbonoApartado a JOIN dbo.MetodoPago m ON m.id_metodo_pago=a.id_metodo_pago WHERE a.id_apartado=@id ORDER BY a.id_abono
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Obtener_4
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT r.id_reembolso AS Id,r.fecha AS FechaUTC,r.id_abono AS Abono,r.monto AS Monto,r.motivo AS Motivo
    FROM dbo.Reembolso r JOIN dbo.AbonoApartado a ON a.id_abono=r.id_abono WHERE a.id_apartado=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Crear
    @vence datetime2(3) = NULL,
    @tienda int = NULL,
    @cliente int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @vence<=SYSUTCDATETIME() THROW 50001,'El vencimiento debe ser posterior a la fecha actual.',1;
    IF NOT EXISTS(SELECT 1 FROM dbo.Tienda WITH(HOLDLOCK) WHERE id_tienda=@tienda AND activo=1)
        OR NOT EXISTS(SELECT 1 FROM dbo.Cliente WITH(HOLDLOCK) WHERE id_cliente=@cliente AND activo=1)
        THROW 50001,'La tienda y el cliente deben estar activos.',1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Crear_2
    @tienda int = NULL,
    @cliente int = NULL,
    @usuario int = NULL,
    @vence datetime2(3) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Apartado(id_tienda,id_cliente,id_usuario,vence_en) VALUES(@tienda,@cliente,@usuario,@vence);
    SELECT CONVERT(int,SCOPE_IDENTITY());
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Crear_3
    @id int = NULL,
    @tienda int = NULL,
    @producto int = NULL,
    @cantidad int = NULL,
    @precio decimal(18,2) = NULL,
    @tasa decimal(5,2) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.DetalleApartado(id_apartado,id_producto,cantidad,precio_unitario,tasa_isv)
    SELECT @id,p.id_producto,@cantidad,p.precio_unitario,@tasa FROM dbo.Producto p WITH(HOLDLOCK)
    JOIN dbo.InventarioTienda i WITH(UPDLOCK,HOLDLOCK) ON i.id_producto=p.id_producto AND i.id_tienda=@tienda
    WHERE p.id_producto=@producto AND p.activo=1 AND p.precio_unitario=@precio AND i.existencia-i.reservado>=@cantidad;
    IF @@ROWCOUNT<>1 THROW 50001,'El precio o stock cambió. Recarga los productos antes de reservar.',1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Bloquear
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM dbo.Apartado WITH(UPDLOCK,HOLDLOCK) WHERE id_apartado=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Vigente
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS(SELECT 1 FROM dbo.Apartado WHERE id_apartado=@id AND vence_en<=SYSUTCDATETIME()) THROW 50001,'El apartado venció. Márcalo como vencido para liberar la reserva.',1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Abonar
    @id int = NULL,
    @metodo int = NULL,
    @monto decimal(18,2) = NULL,
    @usuario int = NULL,
    @referencia nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.AbonoApartado(id_apartado,id_metodo_pago,monto,id_usuario,referencia) VALUES(@id,@metodo,@monto,@usuario,@referencia);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Cerrar
    @id int = NULL,
    @estado varchar(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @estado='VENCIDO' AND EXISTS(SELECT 1 FROM dbo.Apartado WHERE id_apartado=@id AND vence_en>SYSUTCDATETIME())
        THROW 50001,'El apartado todavía no ha vencido.',1;
    UPDATE dbo.Apartado SET estado=@estado WHERE id_apartado=@id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Entregar
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS(SELECT 1 FROM dbo.DetalleApartado WHERE id_apartado=@id)
        THROW 50001,'El apartado no contiene productos.',1;
    IF EXISTS(SELECT 1 FROM dbo.Apartado a JOIN dbo.Tienda t WITH(HOLDLOCK) ON t.id_tienda=a.id_tienda
        JOIN dbo.Cliente c WITH(HOLDLOCK) ON c.id_cliente=a.id_cliente WHERE a.id_apartado=@id AND (t.activo=0 OR c.activo=0))
        OR EXISTS(SELECT 1 FROM dbo.DetalleApartado d JOIN dbo.Producto p WITH(HOLDLOCK) ON p.id_producto=d.id_producto WHERE d.id_apartado=@id AND p.activo=0)
        THROW 50001,'La tienda, el cliente y los productos deben estar activos para facturar.',1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Entregar_2
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT total, total-ISNULL((SELECT SUM(monto) FROM dbo.AbonoApartado WHERE id_apartado=@id),0) AS saldo FROM dbo.vw_ApartadoTotal WHERE id_apartado=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Entregar_3
    @numero varchar(40) = NULL,
    @tienda int = NULL,
    @cliente int = NULL,
    @usuario int = NULL,
    @texto nvarchar(1000) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Venta(numero,id_tienda,id_cliente,cai,id_usuario,observaciones)
    VALUES(@numero,@tienda,@cliente,(SELECT cai FROM dbo.ConfiguracionFacturacion WITH(HOLDLOCK) WHERE id_tienda=@tienda),@usuario,@texto);
    SELECT CONVERT(int,SCOPE_IDENTITY());
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Entregar_4
    @id int = NULL,
    @venta int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.DetalleVenta(id_venta,id_producto,cantidad,precio_unitario,nombre_producto,tasa_isv)
    SELECT @venta,d.id_producto,d.cantidad,d.precio_unitario,p.nombre,d.tasa_isv FROM dbo.DetalleApartado d JOIN dbo.Producto p ON p.id_producto=d.id_producto WHERE d.id_apartado=@id;
    UPDATE dbo.Apartado SET id_venta=@venta WHERE id_apartado=@id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Entregar_5
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM dbo.AbonoApartado WITH(UPDLOCK,HOLDLOCK) WHERE id_apartado=@id ORDER BY id_abono
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Entregar_6
    @venta int = NULL,
    @metodo int = NULL,
    @monto decimal(18,2) = NULL,
    @referencia nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.PagoVenta(id_venta,id_metodo_pago,monto,monto_recibido,referencia) VALUES(@venta,@metodo,@monto,@monto,@referencia);
    SELECT CONVERT(int,SCOPE_IDENTITY());
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Entregar_7
    @pago int = NULL,
    @abono int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.AbonoApartado SET id_pago_venta=@pago WHERE id_abono=@abono
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Entregar_8
    @venta int = NULL,
    @metodo int = NULL,
    @monto decimal(18,2) = NULL,
    @recibido decimal(18,2) = NULL,
    @referencia nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.PagoVenta(id_venta,id_metodo_pago,monto,monto_recibido,referencia) VALUES(@venta,@metodo,@monto,@recibido,@referencia)
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Entregar_9
    @venta int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Venta SET estado='CONFIRMADA' WHERE id_venta=@venta
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Reembolsar
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT b.id_abono,b.id_metodo_pago,b.monto-ISNULL((SELECT SUM(r.monto) FROM dbo.Reembolso r WHERE r.id_abono=b.id_abono),0) AS pendiente
    FROM dbo.AbonoApartado b WITH(UPDLOCK,HOLDLOCK) WHERE b.id_apartado=@id AND b.id_pago_venta IS NULL ORDER BY b.id_abono
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Apartado_Reembolsar_2
    @abono int = NULL,
    @monto decimal(18,2) = NULL,
    @metodo int = NULL,
    @usuario int = NULL,
    @motivo nvarchar(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Reembolso(id_abono,monto,id_metodo_pago,id_usuario,motivo) VALUES(@abono,@monto,@metodo,@usuario,@motivo)
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Auditoria_RegistrarExportacion
    @usuario int = NULL,
    @modulo varchar(50) = NULL,
    @entidad varchar(80) = NULL,
    @id nvarchar(100) = NULL,
    @descripcion nvarchar(1000) = NULL,
    @equipo nvarchar(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Auditoria(id_usuario,modulo,accion,entidad,id_registro,descripcion,equipo)
    VALUES(@usuario,@modulo,'EXPORTAR',@entidad,@id,@descripcion,@equipo)
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Auditoria_RegistrarNavegacion
    @usuario int = NULL,
    @pantalla nvarchar(100) = NULL,
    @descripcion nvarchar(1000) = NULL,
    @equipo nvarchar(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Auditoria(id_usuario,modulo,accion,entidad,id_registro,descripcion,equipo)
    VALUES(@usuario,'NAVEGACION','ABRIR','Pantalla',@pantalla,@descripcion,@equipo)
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Auditoria_Listar
    @antes bigint = NULL,
    @buscar nvarchar(150) = NULL,
    @desde datetime2(7) = NULL,
    @hasta datetime2(7) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP(200) a.id_auditoria AS Id,a.fecha AS [Fecha UTC],
    COALESCE(u.nombre_usuario,N'Sistema / acceso sin autenticar') AS Usuario,
    m.modulo AS Modulo,a.accion AS Accion,a.entidad AS Entidad,a.id_registro AS Registro,
    a.descripcion AS Descripcion,a.equipo AS Equipo
    FROM dbo.Auditoria a LEFT JOIN dbo.Usuario u ON u.id_usuario=a.id_usuario
    CROSS APPLY (VALUES(CASE WHEN a.modulo IN ('DOCUMENTOS','CATALOGO') THEN
        CASE a.entidad WHEN 'Compra' THEN 'COMPRAS' WHEN 'Venta' THEN 'VENTAS'
        WHEN 'Traspaso' THEN 'TRASPASOS' WHEN 'Apartado' THEN 'APARTADOS'
        WHEN 'Devolucion' THEN 'DEVOLUCIONES' WHEN 'Categoria' THEN 'PRODUCTOS' ELSE a.modulo END
        ELSE a.modulo END)) m(modulo)
    WHERE a.id_auditoria<@antes AND (@desde IS NULL OR a.fecha>=@desde) AND (@hasta IS NULL OR a.fecha<@hasta)
        AND (@buscar=N'' OR CHARINDEX(@buscar,a.descripcion)>0
        OR CHARINDEX(@buscar,m.modulo)>0 OR CHARINDEX(@buscar,a.entidad)>0
        OR CHARINDEX(@buscar,a.id_registro)>0 OR CHARINDEX(@buscar,a.equipo)>0
        OR CHARINDEX(@buscar,a.accion)>0 OR CHARINDEX(@buscar,u.nombre_usuario)>0)
    ORDER BY a.id_auditoria DESC
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Autorizacion_Obtener
    @usuario int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT r.codigo,p.codigo
    FROM dbo.UsuarioRol ur WITH(HOLDLOCK)
    JOIN dbo.Rol r WITH(HOLDLOCK) ON r.id_rol=ur.id_rol AND r.activo=1
    LEFT JOIN dbo.RolPermiso rp WITH(HOLDLOCK) ON rp.id_rol=r.id_rol AND rp.activo=1
    LEFT JOIN dbo.Permiso p WITH(HOLDLOCK) ON p.id_permiso=rp.id_permiso AND p.activo=1
    WHERE ur.id_usuario=@usuario AND ur.activo=1
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_CargaMasiva_CodigosExistentes
AS
BEGIN
    SET NOCOUNT ON;
    SELECT codigo_barras FROM Producto
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_CargaMasiva_MapaCategorias
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_categoria, nombre FROM dbo.Categoria WHERE activo=1
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_CargaMasiva_MapaProveedoresPorRtn
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_proveedor, rtn FROM dbo.Proveedor WHERE activo=1 AND rtn IS NOT NULL
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_CargaMasiva_ImportarProductos
    @usuario int = NULL,
    @tienda int = NULL,
    @conStock bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    EXEC sys.sp_set_session_context @key=N'id_usuario',@value=@usuario;
    EXEC sys.sp_set_session_context @key=N'motivo',@value=N'Importación de productos desde Excel';
    IF @tienda>0 AND NOT EXISTS(SELECT 1 FROM dbo.Tienda WITH(HOLDLOCK) WHERE id_tienda=@tienda AND activo=1)
        THROW 50001,'Selecciona una tienda activa para el stock inicial.',1;
    IF @conStock=1 AND EXISTS(SELECT 1 FROM (VALUES('trg_MovimientoInventario_aplicar'),('trg_MovimientoInventario_validar'),
        ('trg_MovimientoInventario_documento'),('trg_MovimientoInventario_inmutable')) r(nombre)
        WHERE NOT EXISTS(SELECT 1 FROM sys.triggers WHERE object_id=OBJECT_ID('dbo.'+r.nombre) AND is_disabled=0))
        THROW 50001,'Instala Triggers2.sql antes de importar stock inicial.',1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_CargaMasiva_ImportarProductos_2
    @archivo nvarchar(260) = NULL,
    @hash varbinary(32) = NULL,
    @usuario int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Importacion(nombre_archivo,archivo_hash,id_usuario,estado) VALUES(@archivo,@hash,@usuario,'VALIDANDO');
    SELECT CONVERT(int,SCOPE_IDENTITY());
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_CargaMasiva_ImportarProductos_3
    @usuario int = NULL,
    @codigo nvarchar(50) = NULL,
    @nombre nvarchar(150) = NULL,
    @precio decimal(18,2) = NULL,
    @idCategoria int = NULL,
    @idProveedor int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS(SELECT 1 FROM dbo.Categoria WITH(HOLDLOCK) WHERE id_categoria=@idCategoria AND activo=1)
        OR NOT EXISTS(SELECT 1 FROM dbo.Proveedor WITH(HOLDLOCK) WHERE id_proveedor=@idProveedor AND activo=1)
        THROW 50001,'La categoría o el proveedor ya no están activos. Vuelve a cargar el archivo.',1;
    INSERT dbo.Producto(codigo_barras,nombre,precio_unitario,id_categoria,id_proveedor,creado_por)
    VALUES(@codigo,@nombre,@precio,@idCategoria,@idProveedor,@usuario);
    SELECT CONVERT(int,SCOPE_IDENTITY());
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_CargaMasiva_ImportarProductos_4
    @tienda int = NULL,
    @producto int = NULL,
    @cantidad int = NULL,
    @usuario int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.MovimientoInventario(id_tienda,id_producto,tipo,cantidad_delta,id_usuario,motivo)
    VALUES(@tienda,@producto,'AJUSTE',@cantidad,@usuario,N'Stock inicial de carga masiva');
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_CargaMasiva_ImportarProductos_5
    @id int = NULL,
    @fila int = NULL,
    @json nvarchar(max) = NULL,
    @producto int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.DetalleImportacion(id_importacion,numero_fila,datos_originales_json,estado,id_producto)
    VALUES(@id,@fila,@json,'IMPORTADA',@producto);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_CargaMasiva_ImportarProductos_6
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Importacion SET estado='COMPLETADA' WHERE id_importacion=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Compra_Proveedores
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_proveedor,nombre_empresa AS nombre FROM dbo.Proveedor
    WHERE activo=1 ORDER BY nombre_empresa
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Compra_Tiendas
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_tienda,nombre FROM dbo.Tienda WHERE activo=1 ORDER BY nombre
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Compra_Productos
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_producto,codigo_barras,nombre,precio_unitario FROM dbo.Producto
    WHERE activo=1 ORDER BY nombre
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Compra_Listar
    @estado varchar(20) = NULL,
    @buscar nvarchar(150) = NULL,
    @desde date = NULL,
    @hasta date = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT c.id_compra,p.nombre_empresa AS Proveedor,t.nombre AS Tienda,
           c.numero_factura,c.fecha_factura,c.registrado_en,u.nombre_usuario AS Usuario,
           c.estado,c.observaciones,c.motivo_anulacion,c.id_proveedor,c.id_tienda,
           total.total AS Total,HASHBYTES('SHA2_256',(
        SELECT c.id_compra,c.id_proveedor,c.id_tienda,c.numero_factura,c.fecha_factura,
               c.registrado_en,c.id_usuario,c.estado,c.observaciones,
               c.anulado_en,c.anulado_por,c.motivo_anulacion,
               (SELECT dc.id_detalle_compra,dc.id_producto,dc.cantidad,dc.costo_unitario
                FROM dbo.DetalleCompra dc WHERE dc.id_compra=c.id_compra
                ORDER BY dc.id_detalle_compra FOR JSON PATH) AS detalle
        FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES)) AS version_fila
    FROM dbo.Compra c
    JOIN dbo.Proveedor p ON p.id_proveedor=c.id_proveedor
    JOIN dbo.Tienda t ON t.id_tienda=c.id_tienda
    JOIN dbo.Usuario u ON u.id_usuario=c.id_usuario
    JOIN dbo.vw_CompraTotal total ON total.id_compra=c.id_compra
    WHERE (@estado='' OR c.estado=@estado)
    AND (@desde IS NULL OR c.fecha_factura>=@desde)
    AND (@hasta IS NULL OR c.fecha_factura<=@hasta)
    AND (@buscar=N'' OR CHARINDEX(@buscar,c.numero_factura)>0
        OR CHARINDEX(@buscar,p.nombre_empresa)>0 OR CHARINDEX(@buscar,t.nombre)>0
        OR CHARINDEX(@buscar,ISNULL(c.observaciones,N''))>0
        OR CHARINDEX(@buscar,CONVERT(nvarchar(20),c.id_compra))>0)
    ORDER BY c.id_compra DESC
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Compra_Obtener
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT c.id_compra,p.nombre_empresa AS Proveedor,t.nombre AS Tienda,
           c.numero_factura,c.fecha_factura,c.registrado_en,u.nombre_usuario AS Usuario,
           c.estado,c.observaciones,c.motivo_anulacion,c.id_proveedor,c.id_tienda,
           total.total AS Total,HASHBYTES('SHA2_256',(
        SELECT c.id_compra,c.id_proveedor,c.id_tienda,c.numero_factura,c.fecha_factura,
               c.registrado_en,c.id_usuario,c.estado,c.observaciones,
               c.anulado_en,c.anulado_por,c.motivo_anulacion,
               (SELECT dc.id_detalle_compra,dc.id_producto,dc.cantidad,dc.costo_unitario
                FROM dbo.DetalleCompra dc WHERE dc.id_compra=c.id_compra
                ORDER BY dc.id_detalle_compra FOR JSON PATH) AS detalle
        FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES)) AS version_fila
    FROM dbo.Compra c
    JOIN dbo.Proveedor p ON p.id_proveedor=c.id_proveedor
    JOIN dbo.Tienda t ON t.id_tienda=c.id_tienda
    JOIN dbo.Usuario u ON u.id_usuario=c.id_usuario
    JOIN dbo.vw_CompraTotal total ON total.id_compra=c.id_compra WHERE c.id_compra=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Compra_Obtener_2
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT d.id_detalle_compra,d.id_producto,p.codigo_barras AS Codigo,
           p.nombre AS Producto,d.cantidad,d.costo_unitario,d.subtotal,p.activo AS Activo
    FROM dbo.DetalleCompra d JOIN dbo.Producto p ON p.id_producto=d.id_producto
    WHERE d.id_compra=@id ORDER BY d.id_detalle_compra
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Compra_Guardar
    @id int = NULL,
    @proveedor int = NULL,
    @tienda int = NULL,
    @factura nvarchar(50) = NULL,
    @fecha date = NULL,
    @usuario int = NULL,
    @texto nvarchar(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Compra SET numero_factura=@factura,fecha_factura=@fecha,observaciones=@texto
    WHERE id_compra=@id AND estado='BORRADOR' AND id_proveedor=@proveedor AND id_tienda=@tienda;
    IF @@ROWCOUNT=0 THROW 50001, 'No se permite cambiar proveedor ni tienda de una compra existente.', 1;
    SELECT @id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Compra_Guardar_2
    @id int = NULL,
    @proveedor int = NULL,
    @tienda int = NULL,
    @factura nvarchar(50) = NULL,
    @fecha date = NULL,
    @usuario int = NULL,
    @texto nvarchar(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Compra(id_proveedor,id_tienda,numero_factura,fecha_factura,id_usuario,observaciones)
    VALUES(@proveedor,@tienda,@factura,@fecha,@usuario,@texto);
    SELECT CAST(SCOPE_IDENTITY() AS int);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Compra_Guardar_3
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DELETE dbo.DetalleCompra WHERE id_compra=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Compra_Guardar_4
    @id int = NULL,
    @producto int = NULL,
    @cantidad int = NULL,
    @costo decimal(18,2) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.DetalleCompra(id_compra,id_producto,cantidad,costo_unitario)
    VALUES(@id,@producto,@cantidad,@costo)
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Compra_Confirmar
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS(SELECT 1 FROM dbo.DetalleCompra WHERE id_compra=@id)
        THROW 50001, 'Agrega al menos un producto antes de confirmar.', 1;
    IF EXISTS(SELECT 1 FROM dbo.Compra c JOIN dbo.Proveedor p WITH(HOLDLOCK) ON p.id_proveedor=c.id_proveedor
        JOIN dbo.Tienda t WITH(HOLDLOCK) ON t.id_tienda=c.id_tienda
        WHERE c.id_compra=@id AND (p.activo=0 OR t.activo=0))
        THROW 50001, 'El proveedor y la tienda deben estar activos para confirmar.', 1;
    IF EXISTS(SELECT 1 FROM dbo.DetalleCompra d JOIN dbo.Producto p WITH(HOLDLOCK) ON p.id_producto=d.id_producto
        WHERE d.id_compra=@id AND p.activo=0)
        THROW 50001, 'La compra contiene productos inactivos. Actualiza su detalle antes de confirmar.', 1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Compra_Confirmar_2
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Compra SET estado='CONFIRMADA' WHERE id_compra=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Compra_Anular
    @id int = NULL,
    @usuario int = NULL,
    @motivo nvarchar(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Compra SET estado='ANULADA',anulado_en=SYSUTCDATETIME(),
        anulado_por=@usuario,motivo_anulacion=@motivo WHERE id_compra=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Compra_ValidarEntidades
    @proveedor int = NULL,
    @tienda int = NULL,
    @producto int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS(SELECT 1 FROM dbo.Proveedor WITH(HOLDLOCK) WHERE id_proveedor=@proveedor AND activo=1)
        OR NOT EXISTS(SELECT 1 FROM dbo.Tienda WITH(HOLDLOCK) WHERE id_tienda=@tienda AND activo=1)
        THROW 50001, 'El proveedor y la tienda deben estar activos.', 1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Compra_ValidarEntidades_2
    @proveedor int = NULL,
    @tienda int = NULL,
    @producto int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS(SELECT 1 FROM dbo.Producto WITH(HOLDLOCK) WHERE id_producto=@producto AND activo=1)
        THROW 50001, 'Un producto ya no está activo. Recarga los catálogos y revisa el detalle.', 1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Compra_ComprobarVersion
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_compra FROM dbo.Compra WITH(UPDLOCK,HOLDLOCK) WHERE id_compra=@id;
    SELECT id_detalle_compra FROM dbo.DetalleCompra WITH(UPDLOCK,HOLDLOCK) WHERE id_compra=@id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Compra_ComprobarVersion_2
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT c.estado,HASHBYTES('SHA2_256',(
        SELECT c.id_compra,c.id_proveedor,c.id_tienda,c.numero_factura,c.fecha_factura,
               c.registrado_en,c.id_usuario,c.estado,c.observaciones,
               c.anulado_en,c.anulado_por,c.motivo_anulacion,
               (SELECT dc.id_detalle_compra,dc.id_producto,dc.cantidad,dc.costo_unitario
                FROM dbo.DetalleCompra dc WHERE dc.id_compra=c.id_compra
                ORDER BY dc.id_detalle_compra FOR JSON PATH) AS detalle
        FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES)) AS version_fila FROM dbo.Compra c WHERE c.id_compra=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Compra_Preparar
    @usuario int = NULL,
    @motivo nvarchar(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF (SELECT value_in_use FROM sys.configurations WHERE name='nested triggers')<>1
        OR DATABASEPROPERTYEX(DB_NAME(),'IsRecursiveTriggersEnabled')=1
        THROW 50004, 'Compras requiere nested triggers habilitado y RECURSIVE_TRIGGERS OFF, como indica Triggers2.sql.', 1;
    IF EXISTS(SELECT requerido.nombre FROM (VALUES
        (N'trg_Compra_alta_baja'),(N'trg_Compra_cabecera'),(N'trg_Compra_estado'),
        (N'trg_DetalleCompra_bloqueo'),(N'trg_Compra_contabilizar'),(N'trg_Compra_auditoria'),
        (N'trg_MovimientoInventario_validar'),(N'trg_MovimientoInventario_documento'),
        (N'trg_MovimientoInventario_aplicar'),(N'trg_MovimientoInventario_inmutable')) requerido(nombre)
        WHERE NOT EXISTS(SELECT 1 FROM sys.triggers t
            WHERE t.object_id=OBJECT_ID(N'dbo.'+requerido.nombre) AND t.is_disabled=0))
        THROW 50004, 'Instale todos los triggers de compras e inventario de Triggers2.sql antes de operar.', 1;
    EXEC sys.sp_set_session_context @key=N'id_usuario',@value=@usuario;
    EXEC sys.sp_set_session_context @key=N'motivo',@value=@motivo;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Conexion_AbrirConexion
    @usuario int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    EXEC sys.sp_set_session_context @key=N'id_usuario',@value=@usuario; EXEC sys.sp_set_session_context @key=N'motivo',@value=NULL;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_ConfiguracionFacturacion_Obtener
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT cai,version_fila FROM dbo.ConfiguracionFacturacion WHERE id_tienda=@tienda
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_ConfiguracionFacturacion_Guardar
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT version_fila FROM dbo.ConfiguracionFacturacion WITH(UPDLOCK,HOLDLOCK) WHERE id_tienda=@tienda
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_ConfiguracionFacturacion_Guardar_2
    @tienda int = NULL,
    @cai varchar(50) = NULL,
    @usuario int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    EXEC sys.sp_set_session_context @key=N'id_usuario',@value=@usuario;
    IF NOT EXISTS(SELECT 1 FROM dbo.Tienda WITH(HOLDLOCK) WHERE id_tienda=@tienda AND activo=1)
        THROW 50001,'Selecciona una tienda activa.',1;
    IF EXISTS(SELECT 1 FROM dbo.ConfiguracionFacturacion WHERE id_tienda=@tienda)
        UPDATE dbo.ConfiguracionFacturacion SET cai=@cai,actualizado_en=SYSUTCDATETIME(),actualizado_por=@usuario WHERE id_tienda=@tienda;
    ELSE INSERT dbo.ConfiguracionFacturacion(id_tienda,cai,actualizado_por) VALUES(@tienda,@cai,@usuario);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Devolucion_Listar
    @estado varchar(20) = NULL,
    @buscar nvarchar(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT d.id_devolucion AS Id,v.numero AS Factura,c.nombre AS Cliente,t.nombre AS Tienda,d.fecha AS FechaUTC,
        d.estado AS Estado,d.motivo AS Motivo,total.total AS Total,ISNULL(re.Monto,0) AS Reembolsado,
        total.total-ISNULL(re.Monto,0) AS Pendiente,d.id_venta,HASHBYTES('SHA2_256',(SELECT d.id_devolucion,d.id_venta,d.estado,d.motivo,d.anulado_en,d.motivo_anulacion,
        (SELECT x.id_detalle_devolucion,x.id_detalle_venta,x.cantidad,x.reintegra_stock,x.isv FROM dbo.DetalleDevolucion x
            WHERE x.id_devolucion=d.id_devolucion ORDER BY x.id_detalle_devolucion FOR JSON PATH) AS lineas,
        (SELECT r.id_reembolso,r.monto FROM dbo.Reembolso r WHERE r.id_devolucion=d.id_devolucion ORDER BY r.id_reembolso FOR JSON PATH) AS reembolsos
        FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES)) AS version_fila
    FROM dbo.Devolucion d JOIN dbo.Venta v ON v.id_venta=d.id_venta JOIN dbo.Cliente c ON c.id_cliente=v.id_cliente
    JOIN dbo.Tienda t ON t.id_tienda=d.id_tienda JOIN dbo.vw_DevolucionTotal total ON total.id_devolucion=d.id_devolucion
    OUTER APPLY(SELECT SUM(monto) AS Monto FROM dbo.Reembolso WHERE id_devolucion=d.id_devolucion) re
    WHERE (@estado='' OR d.estado=@estado) AND (@buscar='' OR CHARINDEX(@buscar,v.numero)>0
        OR CHARINDEX(@buscar,c.nombre)>0 OR CHARINDEX(@buscar,CONVERT(nvarchar(20),d.id_devolucion))>0)
    ORDER BY d.id_devolucion DESC
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Devolucion_Ventas
AS
BEGIN
    SET NOCOUNT ON;
    SELECT v.id_venta,CONCAT(v.numero,N' · ',c.nombre,N' · ',t.nombre) AS nombre
    FROM dbo.Venta v JOIN dbo.Cliente c ON c.id_cliente=v.id_cliente JOIN dbo.Tienda t ON t.id_tienda=v.id_tienda
    WHERE v.estado='CONFIRMADA' ORDER BY v.id_venta DESC
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Devolucion_LineasVenta
    @venta int = NULL,
    @devolucion int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT dv.id_detalle_venta AS Id,dv.nombre_producto AS Producto,dv.cantidad AS Vendido,dv.precio_unitario AS Precio,dv.tasa_isv AS TasaISV,
        CONVERT(int,dv.cantidad-ISNULL(dev.cantidad,0)) AS Disponible,
        ISNULL(editar.cantidad,0) AS Devolver,ISNULL(editar.reintegra_stock,CONVERT(bit,1)) AS Reintegrar
    FROM dbo.DetalleVenta dv
    OUTER APPLY(SELECT SUM(CONVERT(bigint,x.cantidad)) AS cantidad FROM dbo.DetalleDevolucion x
        JOIN dbo.Devolucion d ON d.id_devolucion=x.id_devolucion
        WHERE x.id_detalle_venta=dv.id_detalle_venta AND d.estado<>'ANULADA' AND (@devolucion=0 OR d.id_devolucion<>@devolucion)) dev
    OUTER APPLY(SELECT cantidad,reintegra_stock FROM dbo.DetalleDevolucion WHERE id_detalle_venta=dv.id_detalle_venta AND id_devolucion=@devolucion) editar
    WHERE dv.id_venta=@venta ORDER BY dv.id_detalle_venta
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Devolucion_Obtener
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT d.id_devolucion AS Id,v.numero AS Factura,c.nombre AS Cliente,t.nombre AS Tienda,d.fecha AS FechaUTC,
        d.estado AS Estado,d.motivo AS Motivo,total.total AS Total,ISNULL(re.Monto,0) AS Reembolsado,
        total.total-ISNULL(re.Monto,0) AS Pendiente,d.id_venta,HASHBYTES('SHA2_256',(SELECT d.id_devolucion,d.id_venta,d.estado,d.motivo,d.anulado_en,d.motivo_anulacion,
        (SELECT x.id_detalle_devolucion,x.id_detalle_venta,x.cantidad,x.reintegra_stock,x.isv FROM dbo.DetalleDevolucion x
            WHERE x.id_devolucion=d.id_devolucion ORDER BY x.id_detalle_devolucion FOR JSON PATH) AS lineas,
        (SELECT r.id_reembolso,r.monto FROM dbo.Reembolso r WHERE r.id_devolucion=d.id_devolucion ORDER BY r.id_reembolso FOR JSON PATH) AS reembolsos
        FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES)) AS version_fila
    FROM dbo.Devolucion d JOIN dbo.Venta v ON v.id_venta=d.id_venta JOIN dbo.Cliente c ON c.id_cliente=v.id_cliente
    JOIN dbo.Tienda t ON t.id_tienda=d.id_tienda JOIN dbo.vw_DevolucionTotal total ON total.id_devolucion=d.id_devolucion
    OUTER APPLY(SELECT SUM(monto) AS Monto FROM dbo.Reembolso WHERE id_devolucion=d.id_devolucion) re WHERE d.id_devolucion=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Devolucion_Obtener_2
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT dv.nombre_producto AS Producto,x.cantidad AS Cantidad,dv.precio_unitario AS Precio,
        x.cantidad*dv.precio_unitario AS Subtotal,x.isv AS ISV,x.cantidad*dv.precio_unitario+x.isv AS Importe,x.reintegra_stock AS Reintegrar
    FROM dbo.DetalleDevolucion x JOIN dbo.DetalleVenta dv ON dv.id_detalle_venta=x.id_detalle_venta WHERE x.id_devolucion=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Devolucion_Obtener_3
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT r.id_reembolso AS Id,r.fecha AS FechaUTC,m.nombre AS Metodo,r.monto AS Monto,r.id_pago_venta AS Pago,r.motivo AS Motivo
    FROM dbo.Reembolso r JOIN dbo.MetodoPago m ON m.id_metodo_pago=r.id_metodo_pago WHERE r.id_devolucion=@id ORDER BY r.id_reembolso
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Devolucion_Bloquear
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT v.id_venta FROM dbo.Venta v WITH(UPDLOCK,HOLDLOCK) JOIN dbo.Devolucion d ON d.id_venta=v.id_venta WHERE d.id_devolucion=@id;
    SELECT id_devolucion FROM dbo.Devolucion WITH(UPDLOCK,HOLDLOCK) WHERE id_devolucion=@id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Devolucion_Bloquear_2
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT d.id_devolucion AS Id,v.numero AS Factura,c.nombre AS Cliente,t.nombre AS Tienda,d.fecha AS FechaUTC,
        d.estado AS Estado,d.motivo AS Motivo,total.total AS Total,ISNULL(re.Monto,0) AS Reembolsado,
        total.total-ISNULL(re.Monto,0) AS Pendiente,d.id_venta,HASHBYTES('SHA2_256',(SELECT d.id_devolucion,d.id_venta,d.estado,d.motivo,d.anulado_en,d.motivo_anulacion,
        (SELECT x.id_detalle_devolucion,x.id_detalle_venta,x.cantidad,x.reintegra_stock,x.isv FROM dbo.DetalleDevolucion x
            WHERE x.id_devolucion=d.id_devolucion ORDER BY x.id_detalle_devolucion FOR JSON PATH) AS lineas,
        (SELECT r.id_reembolso,r.monto FROM dbo.Reembolso r WHERE r.id_devolucion=d.id_devolucion ORDER BY r.id_reembolso FOR JSON PATH) AS reembolsos
        FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES)) AS version_fila
    FROM dbo.Devolucion d JOIN dbo.Venta v ON v.id_venta=d.id_venta JOIN dbo.Cliente c ON c.id_cliente=v.id_cliente
    JOIN dbo.Tienda t ON t.id_tienda=d.id_tienda JOIN dbo.vw_DevolucionTotal total ON total.id_devolucion=d.id_devolucion
    OUTER APPLY(SELECT SUM(monto) AS Monto FROM dbo.Reembolso WHERE id_devolucion=d.id_devolucion) re WHERE d.id_devolucion=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Devolucion_Guardar
    @venta int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_tienda FROM dbo.Venta WITH(UPDLOCK,HOLDLOCK) WHERE id_venta=@venta AND estado='CONFIRMADA'
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Devolucion_Guardar_2
    @id int = NULL,
    @motivo nvarchar(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DELETE dbo.DetalleDevolucion WHERE id_devolucion=@id; UPDATE dbo.Devolucion SET motivo=@motivo WHERE id_devolucion=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Devolucion_Guardar_3
    @venta int = NULL,
    @tienda int = NULL,
    @usuario int = NULL,
    @motivo nvarchar(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Devolucion(id_venta,id_tienda,id_usuario,motivo) VALUES(@venta,@tienda,@usuario,@motivo);
    SELECT CONVERT(int,SCOPE_IDENTITY());
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Devolucion_Guardar_4
    @id int = NULL,
    @venta int = NULL,
    @detalle int = NULL,
    @cantidad int = NULL,
    @stock bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS(SELECT 1 FROM dbo.DetalleVenta WITH(UPDLOCK,HOLDLOCK) WHERE id_detalle_venta=@detalle AND id_venta=@venta)
        THROW 50001,'Una línea no pertenece a la factura seleccionada.',1;
    INSERT dbo.DetalleDevolucion(id_devolucion,id_detalle_venta,cantidad,reintegra_stock,isv)
    SELECT @id,@detalle,@cantidad,@stock,
        CASE WHEN calculo.acumulado>ISNULL(prev.isv,0) THEN calculo.acumulado-ISNULL(prev.isv,0) ELSE 0 END
    FROM dbo.DetalleVenta dv
    OUTER APPLY(SELECT SUM(CONVERT(bigint,x.cantidad)) AS cantidad,SUM(x.isv) AS isv
        FROM dbo.DetalleDevolucion x JOIN dbo.Devolucion d ON d.id_devolucion=x.id_devolucion
        WHERE x.id_detalle_venta=dv.id_detalle_venta AND d.estado<>'ANULADA') prev
    CROSS APPLY(VALUES(CONVERT(decimal(18,2),ROUND(dv.isv*(CONVERT(decimal(18,4),ISNULL(prev.cantidad,0))+@cantidad)/dv.cantidad,2)))) calculo(acumulado)
    WHERE dv.id_detalle_venta=@detalle;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Devolucion_Confirmar
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Devolucion SET estado='CONFIRMADA' WHERE id_devolucion=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Devolucion_Anular
    @id int = NULL,
    @usuario int = NULL,
    @motivo nvarchar(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Devolucion SET estado='ANULADA',anulado_en=SYSUTCDATETIME(),anulado_por=@usuario,motivo_anulacion=@motivo WHERE id_devolucion=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Devolucion_Reembolsar
    @venta int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.id_pago_venta,p.id_metodo_pago,p.monto-ISNULL((SELECT SUM(monto) FROM dbo.Reembolso r WHERE r.id_pago_venta=p.id_pago_venta),0) AS Disponible
    FROM dbo.PagoVenta p WITH(UPDLOCK,HOLDLOCK) WHERE p.id_venta=@venta ORDER BY p.id_pago_venta
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Devolucion_Reembolsar_2
    @pago int = NULL,
    @id int = NULL,
    @monto decimal(18,2) = NULL,
    @metodo int = NULL,
    @usuario int = NULL,
    @motivo nvarchar(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Reembolso(id_pago_venta,id_devolucion,monto,id_metodo_pago,id_usuario,motivo)
    VALUES(@pago,@id,@monto,@metodo,@usuario,@motivo)
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_FlujoVenta_Preparar
    @usuario int = NULL,
    @motivo nvarchar(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF (SELECT value_in_use FROM sys.configurations WHERE name='nested triggers')<>1
        OR DATABASEPROPERTYEX(DB_NAME(),'IsRecursiveTriggersEnabled')=1
        THROW 50001,'Se requieren nested triggers habilitado y RECURSIVE_TRIGGERS OFF.',1;
    IF EXISTS(SELECT 1 FROM (VALUES('trg_DetalleApartado_reservas'),('trg_DetalleApartado_bloqueo'),
        ('trg_Apartado_cierre'),('trg_Apartado_estado'),('trg_Apartado_cabecera'),('trg_Apartado_alta_baja'),
        ('trg_AbonoApartado_proteger'),('trg_Apartado_auditoria'),('trg_Venta_contabilizar'),('trg_Venta_estado'),
        ('trg_Venta_alta_baja'),('trg_Venta_cabecera'),('trg_Venta_auditoria'),('trg_DetalleVenta_bloqueo'),('trg_PagoVenta_bloqueo'),
        ('trg_DetalleDevolucion_validar'),('trg_DetalleDevolucion_bloqueo'),('trg_Devolucion_estado'),
        ('trg_Devolucion_alta_baja'),('trg_Devolucion_cabecera'),('trg_Devolucion_contabilizar'),('trg_Devolucion_auditoria'),
        ('trg_Reembolso_validar'),('trg_Reembolso_concurrencia'),('trg_Bitacora_AbonoApartado'),('trg_Bitacora_Reembolso'),
        ('trg_MovimientoInventario_validar'),('trg_MovimientoInventario_aplicar'),('trg_MovimientoInventario_documento'),
        ('trg_MovimientoInventario_inmutable')) r(nombre)
        WHERE NOT EXISTS(SELECT 1 FROM sys.triggers WHERE object_id=OBJECT_ID('dbo.'+r.nombre) AND is_disabled=0))
        THROW 50001,'Instala Triggers2.sql y Migraciones/002_bitacora_sistema.sql antes de operar apartados y devoluciones.',1;
    EXEC sys.sp_set_session_context @key=N'id_usuario',@value=@usuario;
    EXEC sys.sp_set_session_context @key=N'motivo',@value=@motivo;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_FlujoVenta_ValidarPago
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT codigo FROM dbo.MetodoPago WITH(HOLDLOCK) WHERE id_metodo_pago=@id AND activo=1
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_FlujoVenta_Evento
    @usuario int = NULL,
    @modulo nvarchar(max) = NULL,
    @accion nvarchar(max) = NULL,
    @entidad nvarchar(max) = NULL,
    @id nvarchar(100) = NULL,
    @texto nvarchar(1000) = NULL,
    @equipo nvarchar(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Auditoria(id_usuario,modulo,accion,entidad,id_registro,descripcion,equipo)
    VALUES(@usuario,@modulo,@accion,@entidad,@id,@texto,@equipo)
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Inicio_Obtener
    @ventas bit = NULL,
    @compras bit = NULL,
    @traspasos bit = NULL,
    @inventario bit = NULL,
    @tienda int = NULL,
    @desde date = NULL,
    @hasta date = NULL,
    @inicioUtc datetime2(7) = NULL,
    @finUtc datetime2(7) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    WITH dias AS (
        SELECT DATEADD(day,n,@desde) AS Fecha FROM (VALUES(0),(1),(2),(3),(4),(5),(6)) d(n)
    ), ventas AS (
        SELECT CONVERT(date,DATEADD(hour,-6,v.fecha)) AS Fecha,SUM(t.total) AS Total,COUNT_BIG(*) AS Cantidad
        FROM dbo.Venta v JOIN dbo.vw_VentaTotal t ON t.id_venta=v.id_venta
        WHERE @ventas=1 AND v.estado='CONFIRMADA' AND (@tienda IS NULL OR v.id_tienda=@tienda)
            AND v.fecha>=@inicioUtc AND v.fecha<@finUtc
        GROUP BY CONVERT(date,DATEADD(hour,-6,v.fecha))
    ), compras AS (
        SELECT c.fecha_factura AS Fecha,SUM(t.total) AS Total,COUNT_BIG(*) AS Cantidad
        FROM dbo.Compra c JOIN dbo.vw_CompraTotal t ON t.id_compra=c.id_compra
        WHERE @compras=1 AND c.estado='CONFIRMADA' AND (@tienda IS NULL OR c.id_tienda=@tienda)
            AND c.fecha_factura>=@desde AND c.fecha_factura<@hasta
        GROUP BY c.fecha_factura
    )
    SELECT d.Fecha,ISNULL(v.Total,0) AS Ventas,ISNULL(v.Cantidad,0) AS FacturasVenta,
        ISNULL(c.Total,0) AS Compras,ISNULL(c.Cantidad,0) AS FacturasCompra
    FROM dias d LEFT JOIN ventas v ON v.Fecha=d.Fecha LEFT JOIN compras c ON c.Fecha=d.Fecha
    ORDER BY d.Fecha;

    SELECT (SELECT COUNT_BIG(*) FROM dbo.Traspaso
        WHERE @traspasos=1 AND estado='PENDIENTE' AND (@tienda IS NULL OR id_tienda_origen=@tienda OR id_tienda_destino=@tienda)) AS TraspasosPendientes,
        (SELECT COUNT_BIG(*) FROM dbo.InventarioTienda i
        JOIN dbo.Tienda t ON t.id_tienda=i.id_tienda JOIN dbo.Producto p ON p.id_producto=i.id_producto
        WHERE @inventario=1 AND t.activo=1 AND p.activo=1 AND i.existencia-i.reservado<=i.stock_minimo
            AND (@tienda IS NULL OR i.id_tienda=@tienda)) AS AlertasStock;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Inventario_AlertasStock
AS
BEGIN
    SET NOCOUNT ON;
    SELECT i.id_tienda, i.id_producto, t.nombre AS Tienda, p.codigo_barras AS Codigo,
           p.nombre AS Producto, i.existencia AS Existencia, i.reservado AS Reservado,
           i.existencia-i.reservado AS Disponible, i.stock_minimo AS Minimo
    FROM dbo.InventarioTienda i
    JOIN dbo.Tienda t ON t.id_tienda=i.id_tienda
    JOIN dbo.Producto p ON p.id_producto=i.id_producto
    WHERE t.activo=1 AND p.activo=1 AND i.existencia-i.reservado<=i.stock_minimo
    ORDER BY t.nombre, p.nombre, i.id_producto
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Inventario_Existencias
    @tienda int = NULL,
    @buscar nvarchar(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.id_producto, p.codigo_barras AS Codigo, p.nombre AS Producto,
           ISNULL(i.existencia,0) AS Existencia, ISNULL(i.reservado,0) AS Reservado,
           ISNULL(i.existencia-i.reservado,0) AS Disponible, ISNULL(i.stock_minimo,0) AS Minimo,
           p.activo AS Activo, i.version_fila
    FROM dbo.Producto p LEFT JOIN dbo.InventarioTienda i ON i.id_producto=p.id_producto AND i.id_tienda=@tienda
    WHERE (p.activo=1 OR i.id_producto IS NOT NULL)
    AND (@buscar=N'' OR CHARINDEX(@buscar,p.nombre)>0 OR CHARINDEX(@buscar,p.codigo_barras)>0)
    ORDER BY p.nombre
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Inventario_Movimientos
    @tienda int = NULL,
    @buscar nvarchar(150) = NULL,
    @desde datetime2(7) = NULL,
    @hasta datetime2(7) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT m.id_movimiento AS Id, m.fecha AS FechaUTC, p.nombre AS Producto, m.tipo AS Tipo,
           m.cantidad_delta AS Cantidad, u.nombre_usuario AS Usuario, m.motivo AS Motivo,
           dt.id_traspaso AS Traspaso, m.id_movimiento_revertido AS ReversoDe,
           CONVERT(bit,CASE WHEN r.id_movimiento IS NULL THEN 0 ELSE 1 END) AS Revertido
    FROM dbo.MovimientoInventario m JOIN dbo.Producto p ON p.id_producto=m.id_producto
    JOIN dbo.Usuario u ON u.id_usuario=m.id_usuario
    LEFT JOIN dbo.DetalleTraspaso dt ON dt.id_detalle_traspaso=m.id_detalle_traspaso
    LEFT JOIN dbo.MovimientoInventario r ON r.id_movimiento_revertido=m.id_movimiento
    WHERE m.id_tienda=@tienda AND m.fecha>=@desde AND m.fecha<@hasta
    AND (@buscar=N'' OR CHARINDEX(@buscar,p.nombre)>0 OR CHARINDEX(@buscar,p.codigo_barras)>0
         OR CHARINDEX(@buscar,m.tipo)>0 OR CHARINDEX(@buscar,ISNULL(m.motivo,N''))>0)
    ORDER BY m.id_movimiento DESC
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Inventario_GuardarMinimo
    @tienda int = NULL,
    @producto int = NULL,
    @minimo int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS(SELECT 1 FROM dbo.Tienda WITH(HOLDLOCK) WHERE id_tienda=@tienda AND activo=1)
        OR NOT EXISTS(SELECT 1 FROM dbo.Producto WITH(HOLDLOCK) WHERE id_producto=@producto AND activo=1)
        THROW 50001, 'La tienda y el producto deben estar activos.', 1;
    IF EXISTS(SELECT 1 FROM dbo.InventarioTienda WHERE id_tienda=@tienda AND id_producto=@producto)
        UPDATE dbo.InventarioTienda SET stock_minimo=@minimo WHERE id_tienda=@tienda AND id_producto=@producto;
    ELSE INSERT dbo.InventarioTienda(id_tienda,id_producto,stock_minimo) VALUES(@tienda,@producto,@minimo);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Inventario_ComprobarVersion
    @tienda int = NULL,
    @producto int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT version_fila FROM dbo.InventarioTienda WITH(UPDLOCK,HOLDLOCK) WHERE id_tienda=@tienda AND id_producto=@producto
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Inventario_Preparar
    @usuario int = NULL,
    @motivo nvarchar(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS(SELECT requerido.nombre FROM (VALUES (N'trg_MovimientoInventario_aplicar'),
        (N'trg_MovimientoInventario_validar'),(N'trg_MovimientoInventario_inmutable')) requerido(nombre)
        WHERE NOT EXISTS(SELECT 1 FROM sys.triggers t WHERE t.object_id=OBJECT_ID(N'dbo.'+requerido.nombre) AND t.is_disabled=0))
        THROW 50004, 'Instale Triggers2.sql antes de guardar el mínimo.', 1;
    EXEC sys.sp_set_session_context @key=N'id_usuario',@value=@usuario;
    EXEC sys.sp_set_session_context @key=N'motivo',@value=@motivo;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_CargarParaLogin
    @usuario nvarchar(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT u.id_usuario,u.nombre_usuario,e.nombre,u.activo,e.activo AS empleado_activo,
        u.debe_cambiar_contrasena,u.bloqueado_hasta
    FROM dbo.Usuario u JOIN dbo.Empleado e ON e.id_empleado=u.id_empleado
    WHERE u.nombre_usuario_normalizado=UPPER(LTRIM(RTRIM(@usuario)))
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_CargarParaLogin_2
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_credencial,clave_publica,user_handle,contador_firma,nombre
    FROM dbo.PasskeyUsuario WHERE id_usuario=@id AND revocada_en IS NULL ORDER BY creada_en
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_IdentidadActual
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT u.nombre_usuario,e.nombre,
        (SELECT TOP(1) p.user_handle FROM dbo.PasskeyUsuario p WHERE p.id_usuario=u.id_usuario ORDER BY p.creada_en)
    FROM dbo.Usuario u JOIN dbo.Empleado e ON e.id_empleado=u.id_empleado
    WHERE u.id_usuario=@id AND u.activo=1 AND e.activo=1 AND u.debe_cambiar_contrasena=0
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_Listar
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_credencial,nombre,creada_en,ultimo_uso_en FROM dbo.PasskeyUsuario
    WHERE id_usuario=@id AND revocada_en IS NULL ORDER BY creada_en DESC
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_ValidarClaveActual
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT u.contrasena_hash,u.activo,e.activo,u.debe_cambiar_contrasena,u.bloqueado_hasta,u.intentos_fallidos,u.nombre_usuario
    FROM dbo.Usuario u WITH(UPDLOCK,HOLDLOCK) JOIN dbo.Empleado e WITH(HOLDLOCK) ON e.id_empleado=u.id_empleado
    WHERE u.id_usuario=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_ValidarClaveActual_2
AS
BEGIN
    SET NOCOUNT ON;
    SELECT SYSUTCDATETIME()
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_ValidarClaveActual_3
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Usuario SET
        intentos_fallidos=CASE WHEN bloqueado_hasta IS NOT NULL AND bloqueado_hasta<=SYSUTCDATETIME() THEN 1 ELSE intentos_fallidos+1 END,
        bloqueado_hasta=CASE WHEN bloqueado_hasta IS NOT NULL AND bloqueado_hasta<=SYSUTCDATETIME() THEN NULL
            WHEN intentos_fallidos>=4 THEN DATEADD(minute,15,SYSUTCDATETIME()) ELSE NULL END
    WHERE id_usuario=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_Guardar
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM dbo.Usuario u WITH(UPDLOCK,HOLDLOCK) JOIN dbo.Empleado e WITH(HOLDLOCK) ON e.id_empleado=u.id_empleado
    WHERE u.id_usuario=@id AND u.activo=1 AND e.activo=1 AND u.debe_cambiar_contrasena=0
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_Guardar_2
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP(1) user_handle FROM dbo.PasskeyUsuario WITH(UPDLOCK,HOLDLOCK)
    WHERE id_usuario=@id ORDER BY creada_en
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_Guardar_3
    @credencial varbinary(1024) = NULL,
    @id int = NULL,
    @handle varbinary(64) = NULL,
    @publica varbinary(4096) = NULL,
    @contador bigint = NULL,
    @nombre nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.PasskeyUsuario(id_credencial,id_usuario,user_handle,clave_publica,contador_firma,nombre)
    VALUES(@credencial,@id,@handle,@publica,@contador,@nombre)
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_Revocar
    @id int = NULL,
    @credencial varbinary(1024) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.PasskeyUsuario SET revocada_en=SYSUTCDATETIME()
    WHERE id_usuario=@id AND id_credencial=@credencial AND revocada_en IS NULL;
    SELECT CONVERT(int,@@ROWCOUNT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_CredencialDisponible
    @id varbinary(1024) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM dbo.PasskeyUsuario WHERE id_credencial=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_UserHandlePertenece
    @credencial varbinary(1024) = NULL,
    @handle varbinary(64) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM dbo.PasskeyUsuario
    WHERE id_credencial=@credencial AND user_handle=@handle AND revocada_en IS NULL
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_FinalizarLogin
    @credencial varbinary(1024) = NULL,
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT u.nombre_usuario,e.nombre,u.activo,e.activo,u.debe_cambiar_contrasena,u.version_fila,
        u.version_seguridad,u.bloqueado_hasta,p.user_handle,p.contador_firma
    FROM dbo.PasskeyUsuario p WITH(UPDLOCK,HOLDLOCK)
    JOIN dbo.Usuario u WITH(UPDLOCK,HOLDLOCK) ON u.id_usuario=p.id_usuario
    JOIN dbo.Empleado e WITH(HOLDLOCK) ON e.id_empleado=u.id_empleado
    WHERE p.id_credencial=@credencial AND p.id_usuario=@id AND p.revocada_en IS NULL
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_FinalizarLogin_2
AS
BEGIN
    SET NOCOUNT ON;
    SELECT SYSUTCDATETIME()
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_FinalizarLogin_3
    @contador bigint = NULL,
    @actual bigint = NULL,
    @credencial varbinary(1024) = NULL,
    @id int = NULL
AS
BEGIN
    SET NOCOUNT OFF;
    UPDATE dbo.PasskeyUsuario SET contador_firma=CASE WHEN @contador>@actual THEN @contador ELSE @actual END,
        ultimo_uso_en=SYSUTCDATETIME()
    WHERE id_credencial=@credencial AND id_usuario=@id AND revocada_en IS NULL
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_FinalizarLogin_4
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Usuario SET intentos_fallidos=0,bloqueado_hasta=NULL,ultimo_acceso_en=SYSUTCDATETIME()
    WHERE id_usuario=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_FinalizarLogin_5
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT r.nombre FROM dbo.UsuarioRol ur JOIN dbo.Rol r ON r.id_rol=ur.id_rol
    WHERE ur.id_usuario=@id AND ur.activo=1 AND r.activo=1 ORDER BY r.nombre
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_FinalizarLogin_6
    @id int = NULL,
    @token binary(32) = NULL,
    @seguridad uniqueidentifier = NULL,
    @equipo nvarchar(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.SesionUsuario(id_usuario,token_hash,version_seguridad,expira_en,equipo)
    VALUES(@id,@token,@seguridad,DATEADD(hour,8,SYSUTCDATETIME()),@equipo);
    SELECT CONVERT(bigint,SCOPE_IDENTITY());
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_RegistrarFalloLogin
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Usuario SET intentos_fallidos=CASE WHEN bloqueado_hasta IS NOT NULL AND bloqueado_hasta<=SYSUTCDATETIME() THEN 1 ELSE intentos_fallidos+1 END,
        bloqueado_hasta=CASE WHEN bloqueado_hasta IS NOT NULL AND bloqueado_hasta<=SYSUTCDATETIME() THEN NULL
            WHEN intentos_fallidos>=4 THEN DATEADD(minute,15,SYSUTCDATETIME()) ELSE NULL END
    WHERE id_usuario=@id AND activo=1
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_LeerCredenciales
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_credencial,clave_publica,user_handle,contador_firma,nombre FROM dbo.PasskeyUsuario
    WHERE id_usuario=@id AND revocada_en IS NULL ORDER BY creada_en
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Passkey_RegistrarEvento
    @id int = NULL,
    @usuario nvarchar(50) = NULL,
    @resultado varchar(30) = NULL,
    @equipo nvarchar(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.EventoAcceso(id_usuario,nombre_intentado,resultado,equipo)
    VALUES(@id,@usuario,@resultado,@equipo)
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Traspaso_Usuarios
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_usuario, nombre_usuario FROM dbo.Usuario
                                     WHERE activo = 1 ORDER BY nombre_usuario
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Traspaso_Listar
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.id_traspaso, o.nombre AS Origen, d.nombre AS Destino,
                                            t.estado, u.nombre_usuario AS Solicitante, t.solicitado_en,
                                            t.observaciones, t.id_tienda_origen, t.id_tienda_destino, t.version_fila
                                     FROM dbo.Traspaso t
                                     JOIN dbo.Tienda o ON o.id_tienda = t.id_tienda_origen
                                     JOIN dbo.Tienda d ON d.id_tienda = t.id_tienda_destino
                                     JOIN dbo.Usuario u ON u.id_usuario = t.solicitado_por
                                     ORDER BY t.id_traspaso DESC
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Traspaso_Detalle
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT d.id_producto, p.nombre AS Producto, d.cantidad, d.precio_referencia,
                                            ISNULL(i.existencia, 0) AS existencia,
                                            ISNULL(i.reservado, 0) AS reservado,
                                            ISNULL(i.existencia - i.reservado, 0) AS disponible
                                     FROM dbo.DetalleTraspaso d
                                     JOIN dbo.Producto p ON p.id_producto = d.id_producto
                                     JOIN dbo.Traspaso t ON t.id_traspaso = d.id_traspaso
                                     LEFT JOIN dbo.InventarioTienda i ON i.id_producto = d.id_producto
                                         AND i.id_tienda = t.id_tienda_origen
                                     WHERE d.id_traspaso = @id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Traspaso_Productos
    @id int = NULL,
    @incluirInactivos bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.id_producto, p.nombre, p.precio_unitario,
                                            ISNULL(i.existencia, 0) AS existencia,
                                            ISNULL(i.reservado, 0) AS reservado,
                                            ISNULL(i.existencia - i.reservado, 0) AS disponible
                                     FROM dbo.Producto p
                                     LEFT JOIN dbo.InventarioTienda i ON i.id_producto = p.id_producto
                                         AND i.id_tienda = @id
                                     WHERE p.activo = 1 OR @incluirInactivos = 1
                                     ORDER BY p.nombre
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Traspaso_Historial
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT e.fecha, e.estado_anterior, e.estado_nuevo,
                                            u.nombre_usuario AS Usuario, e.motivo
                                     FROM dbo.EventoTraspaso e
                                     JOIN dbo.Usuario u ON u.id_usuario = e.id_usuario
                                     WHERE e.id_traspaso = @id ORDER BY e.id_evento_traspaso
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Traspaso_Guardar
    @origen int = NULL,
    @destino int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM dbo.Tienda WITH (HOLDLOCK) WHERE activo=1 AND id_tienda IN (@origen,@destino)
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Traspaso_Guardar_2
    @texto nvarchar(500) = NULL,
    @id int = NULL,
    @version varbinary(8) = NULL,
    @origen int = NULL,
    @destino int = NULL,
    @usuario int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Traspaso SET observaciones = @texto
                    WHERE id_traspaso=@id AND estado='PENDIENTE' AND version_fila=@version
                        AND id_tienda_origen=@origen AND id_tienda_destino=@destino;
                    IF @@ROWCOUNT=0 THROW 50001, 'La solicitud cambió o ya no está pendiente. Actualice la lista.', 1;
                    SELECT @id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Traspaso_Guardar_3
    @origen int = NULL,
    @destino int = NULL,
    @usuario int = NULL,
    @texto nvarchar(500) = NULL,
    @id int = NULL,
    @version varbinary(8) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Traspaso(id_tienda_origen,id_tienda_destino,solicitado_por,observaciones)
                    VALUES(@origen,@destino,@usuario,@texto); SELECT CAST(SCOPE_IDENTITY() AS int);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Traspaso_Guardar_4
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DELETE dbo.DetalleTraspaso WHERE id_traspaso=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Traspaso_Guardar_5
    @producto int = NULL,
    @id int = NULL,
    @cantidad int = NULL,
    @precio decimal(18,2) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS(SELECT 1 FROM dbo.Producto WITH(HOLDLOCK) WHERE id_producto=@producto AND activo=1)
        THROW 50002, 'El producto ya no está activo.', 1;
    IF @cantidad IS NULL OR @cantidad <= 0
        THROW 50003, 'La cantidad del traspaso debe ser un entero mayor que cero.', 1;
    DECLARE @disponible int;
    SELECT @disponible = ISNULL(i.existencia - i.reservado, 0)
    FROM dbo.Traspaso t WITH(UPDLOCK,HOLDLOCK)
    LEFT JOIN dbo.InventarioTienda i WITH(UPDLOCK,HOLDLOCK)
        ON i.id_tienda=t.id_tienda_origen AND i.id_producto=@producto
    WHERE t.id_traspaso=@id AND t.estado='PENDIENTE';
    IF @disponible IS NULL
        THROW 50003, 'La solicitud ya no está pendiente. Actualiza la lista.', 1;
    IF @cantidad > @disponible
        THROW 50003, 'No hay existencias disponibles suficientes en la tienda de origen. Actualiza el inventario y revisa la cantidad.', 1;
    INSERT dbo.DetalleTraspaso(id_traspaso,id_producto,cantidad,precio_referencia) VALUES(@id,@producto,@cantidad,@precio)
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Traspaso_ValidarUsuario
    @usuario int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM dbo.Usuario WITH(HOLDLOCK) WHERE id_usuario=@usuario AND activo=1
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Traspaso_PrepararOperacion
    @usuario int = NULL,
    @motivo nvarchar(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM sys.triggers
                                         WHERE object_id = OBJECT_ID(N'dbo.trg_Traspaso_operar') AND is_disabled = 0)
                                         THROW 50004, 'Instale Triggers2.sql antes de operar traspasos.', 1;
                                     IF EXISTS(SELECT requerido.nombre FROM (VALUES
                                         (N'trg_Traspaso_estado'),(N'trg_MovimientoInventario_aplicar'),
                                         (N'trg_MovimientoInventario_validar'),(N'trg_MovimientoInventario_documento')) requerido(nombre)
                                         WHERE NOT EXISTS(SELECT 1 FROM sys.triggers t WHERE t.object_id=OBJECT_ID(N'dbo.'+requerido.nombre) AND t.is_disabled=0))
                                         THROW 50004, 'Instale todos los triggers de inventario y traspasos de Triggers2.sql.', 1;
                                     EXEC sys.sp_set_session_context @key=N'id_usuario', @value=@usuario;
                                     EXEC sys.sp_set_session_context @key=N'motivo', @value=@motivo;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Venta_Historial
    @desde datetime2(7) = NULL,
    @hasta datetime2(7) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP(500) v.id_venta AS Id,v.numero AS Numero,v.fecha AS [Fecha UTC],c.nombre AS Cliente,v.rtn_cliente AS RTN,
        t.nombre AS Tienda,v.estado AS Estado,total.total AS Total
    FROM dbo.Venta v JOIN dbo.Cliente c ON c.id_cliente=v.id_cliente
    JOIN dbo.Tienda t ON t.id_tienda=v.id_tienda JOIN dbo.vw_VentaTotal total ON total.id_venta=v.id_venta
    WHERE (@desde IS NULL OR v.fecha>=@desde) AND (@hasta IS NULL OR v.fecha<@hasta)
    ORDER BY v.id_venta DESC
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Venta_Comprobante
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT v.numero,v.fecha,v.estado,t.nombre AS tienda,c.nombre AS cliente,v.rtn_cliente,v.cai,u.nombre_usuario,v.observaciones,
        p.monto,p.monto_recibido,p.referencia,m.nombre AS metodo
    FROM dbo.Venta v JOIN dbo.Tienda t ON t.id_tienda=v.id_tienda
    JOIN dbo.Cliente c ON c.id_cliente=v.id_cliente JOIN dbo.Usuario u ON u.id_usuario=v.id_usuario
    JOIN dbo.PagoVenta p ON p.id_venta=v.id_venta JOIN dbo.MetodoPago m ON m.id_metodo_pago=p.id_metodo_pago
    WHERE v.id_venta=@id;
    SELECT cantidad,nombre_producto,precio_unitario,subtotal,tasa_isv,isv,total_linea FROM dbo.DetalleVenta WHERE id_venta=@id ORDER BY id_detalle_venta;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Venta_Productos
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.id_producto,p.codigo_barras AS Codigo,p.nombre AS Producto,p.precio_unitario AS Precio,
    ISNULL(i.existencia,0) AS Existencia,ISNULL(i.reservado,0) AS Reservado,
    ISNULL(i.existencia-i.reservado,0) AS Disponible
    FROM dbo.Producto p LEFT JOIN dbo.InventarioTienda i ON i.id_producto=p.id_producto AND i.id_tienda=@tienda
    WHERE p.activo=1 ORDER BY p.nombre
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Venta_Emitir
    @usuario int = NULL,
    @tienda int = NULL,
    @cliente int = NULL,
    @metodo int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF (SELECT value_in_use FROM sys.configurations WHERE name='nested triggers')<>1
        OR DATABASEPROPERTYEX(DB_NAME(),'IsRecursiveTriggersEnabled')=1
        THROW 50001,'Ventas requiere nested triggers habilitado y RECURSIVE_TRIGGERS OFF.',1;
    IF EXISTS(SELECT 1 FROM (VALUES ('trg_Venta_estado'),('trg_Venta_cabecera'),('trg_DetalleVenta_bloqueo'),
        ('trg_Venta_contabilizar'),('trg_Venta_auditoria'),('trg_MovimientoInventario_validar'),
        ('trg_MovimientoInventario_documento'),('trg_MovimientoInventario_aplicar'),('trg_MovimientoInventario_inmutable')) r(nombre)
        WHERE NOT EXISTS(SELECT 1 FROM sys.triggers WHERE object_id=OBJECT_ID('dbo.'+r.nombre) AND is_disabled=0))
        THROW 50001,'Instale los triggers de ventas e inventario de Triggers2.sql.',1;
    EXEC sys.sp_set_session_context @key=N'id_usuario',@value=@usuario;
    EXEC sys.sp_set_session_context @key=N'motivo',@value=N'Facturación de venta';
    IF NOT EXISTS(SELECT 1 FROM dbo.Tienda WITH(HOLDLOCK) WHERE id_tienda=@tienda AND activo=1)
        OR NOT EXISTS(SELECT 1 FROM dbo.Cliente WITH(HOLDLOCK) WHERE id_cliente=@cliente AND activo=1)
        OR NOT EXISTS(SELECT 1 FROM dbo.MetodoPago WITH(HOLDLOCK) WHERE id_metodo_pago=@metodo AND activo=1)
        THROW 50001,'La tienda, cliente y método de pago deben estar activos.',1;
    SELECT codigo FROM dbo.MetodoPago WHERE id_metodo_pago=@metodo;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Venta_Emitir_2
    @numero varchar(40) = NULL,
    @tienda int = NULL,
    @cliente int = NULL,
    @rtn varchar(30) = NULL,
    @usuario int = NULL,
    @texto nvarchar(1000) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Venta(numero,id_tienda,id_cliente,rtn_cliente,cai,id_usuario,observaciones)
    VALUES(@numero,@tienda,@cliente,@rtn,(SELECT cai FROM dbo.ConfiguracionFacturacion WITH(HOLDLOCK) WHERE id_tienda=@tienda),@usuario,@texto);
    SELECT CONVERT(int,SCOPE_IDENTITY());
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Venta_Emitir_3
    @producto int = NULL,
    @tienda int = NULL,
    @cantidad int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.precio_unitario FROM dbo.Producto p WITH(HOLDLOCK)
    JOIN dbo.InventarioTienda i WITH(UPDLOCK,HOLDLOCK) ON i.id_producto=p.id_producto
    WHERE p.id_producto=@producto AND p.activo=1 AND i.id_tienda=@tienda AND i.existencia-i.reservado>=@cantidad
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Venta_Emitir_4
    @venta int = NULL,
    @producto int = NULL,
    @cantidad int = NULL,
    @tasa decimal(5,2) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.DetalleVenta(id_venta,id_producto,cantidad,precio_unitario,nombre_producto,tasa_isv)
    SELECT @venta,id_producto,@cantidad,precio_unitario,nombre,@tasa FROM dbo.Producto WHERE id_producto=@producto;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Venta_Emitir_5
    @venta int = NULL,
    @metodo int = NULL,
    @referencia nvarchar(100) = NULL,
    @total decimal(18,2) = NULL,
    @recibido decimal(18,2) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.PagoVenta(id_venta,id_metodo_pago,monto,monto_recibido,referencia) VALUES(@venta,@metodo,@total,@recibido,@referencia);
    UPDATE dbo.Venta SET estado='CONFIRMADA' WHERE id_venta=@venta;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_SesionActual_Validar
    @sesion bigint = NULL,
    @usuario int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM dbo.SesionUsuario s WITH(HOLDLOCK)
    JOIN dbo.Usuario u WITH(HOLDLOCK) ON u.id_usuario=s.id_usuario
    JOIN dbo.Empleado e WITH(HOLDLOCK) ON e.id_empleado=u.id_empleado
    WHERE s.id_sesion=@sesion AND s.id_usuario=@usuario AND s.revocada_en IS NULL
    AND s.expira_en>SYSUTCDATETIME() AND s.version_seguridad=u.version_seguridad
    AND u.activo=1 AND e.activo=1 AND u.debe_cambiar_contrasena=0
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Directorio_ListarClientes
    @incluir bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.id_cliente AS Id,p.nombre AS Nombre,p.telefono AS Telefono,p.correo AS Correo,p.documento_fiscal AS Identificador,p.direccion AS Direccion, CAST(NULL AS nvarchar(150)) AS Contacto, CAST(NULL AS int) AS IdTienda, CAST(NULL AS nvarchar(100)) AS Tienda,p.activo,p.motivo_desactivacion FROM dbo.Cliente p WHERE p.activo=1 OR @incluir=1 ORDER BY p.nombre;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Directorio_GuardarClientes
    @id int = NULL,
    @nombre nvarchar(150) = NULL,
    @telefono nvarchar(30) = NULL,
    @correo nvarchar(254) = NULL,
    @identificador varchar(30) = NULL,
    @direccion nvarchar(300) = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @id IS NOT NULL BEGIN UPDATE dbo.Cliente SET nombre=@nombre,telefono=@telefono,correo=@correo,documento_fiscal=@identificador,direccion=@direccion,actualizado_en=SYSUTCDATETIME() WHERE id_cliente=@id AND activo=1; SELECT CONVERT(int,@@ROWCOUNT); END ELSE BEGIN INSERT dbo.Cliente(nombre,telefono,correo,documento_fiscal,direccion) VALUES(@nombre,@telefono,@correo,@identificador,@direccion); SELECT CONVERT(int,@@ROWCOUNT); END;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Directorio_CambiarEstadoClientes
    @id int = NULL,
    @anterior bit = NULL,
    @motivo nvarchar(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Cliente SET desactivado_en=CASE WHEN @anterior=0 THEN NULL ELSE SYSUTCDATETIME() END,desactivado_por=CASE WHEN @anterior=0 THEN NULL ELSE desactivado_por END,motivo_desactivacion=CASE WHEN @anterior=0 THEN NULL ELSE @motivo END,actualizado_en=SYSUTCDATETIME() WHERE id_cliente=@id AND activo=@anterior; SELECT CONVERT(int,@@ROWCOUNT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Directorio_ListarProveedores
    @incluir bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.id_proveedor AS Id,p.nombre_empresa AS Nombre,p.telefono AS Telefono,p.correo AS Correo,p.rtn AS Identificador,p.direccion AS Direccion, p.contacto AS Contacto, CAST(NULL AS int) AS IdTienda, CAST(NULL AS nvarchar(100)) AS Tienda,p.activo,p.motivo_desactivacion FROM dbo.Proveedor p WHERE p.activo=1 OR @incluir=1 ORDER BY p.nombre_empresa;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Directorio_CambiarEstadoProveedores
    @id int = NULL,
    @anterior bit = NULL,
    @motivo nvarchar(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Proveedor SET desactivado_en=CASE WHEN @anterior=0 THEN NULL ELSE SYSUTCDATETIME() END,desactivado_por=CASE WHEN @anterior=0 THEN NULL ELSE desactivado_por END,motivo_desactivacion=CASE WHEN @anterior=0 THEN NULL ELSE @motivo END,actualizado_en=SYSUTCDATETIME() WHERE id_proveedor=@id AND activo=@anterior; SELECT CONVERT(int,@@ROWCOUNT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Directorio_ListarEmpleados
    @incluir bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.id_empleado AS Id,p.nombre AS Nombre,p.telefono AS Telefono,p.correo AS Correo,p.codigo AS Identificador,CAST(NULL AS nvarchar(300)) AS Direccion, CAST(NULL AS nvarchar(150)) AS Contacto, p.id_tienda AS IdTienda, t.nombre AS Tienda,p.activo,p.motivo_desactivacion FROM dbo.Empleado p JOIN dbo.Tienda t ON t.id_tienda=p.id_tienda WHERE p.activo=1 OR @incluir=1 ORDER BY p.nombre;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Directorio_GuardarEmpleados
    @id int = NULL,
    @nombre nvarchar(150) = NULL,
    @telefono nvarchar(30) = NULL,
    @correo nvarchar(254) = NULL,
    @identificador nvarchar(30) = NULL,
    @direccion nvarchar(300) = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS(SELECT 1 FROM dbo.Tienda WHERE id_tienda=@tienda AND activo=1) AND NOT EXISTS(SELECT 1 FROM dbo.Empleado WHERE id_empleado=@id AND id_tienda=@tienda) THROW 50001,'Selecciona una tienda activa para el empleado.',1;
    IF @id IS NOT NULL BEGIN UPDATE dbo.Empleado SET nombre=@nombre,telefono=@telefono,correo=@correo,codigo=@identificador,id_tienda=@tienda,actualizado_en=SYSUTCDATETIME() WHERE id_empleado=@id AND activo=1; SELECT CONVERT(int,@@ROWCOUNT); END ELSE BEGIN INSERT dbo.Empleado(nombre,telefono,correo,codigo,id_tienda) VALUES(@nombre,@telefono,@correo,@identificador,@tienda); SELECT CONVERT(int,@@ROWCOUNT); END;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Directorio_CambiarEstadoEmpleados
    @id int = NULL,
    @anterior bit = NULL,
    @motivo nvarchar(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Empleado SET desactivado_en=CASE WHEN @anterior=0 THEN NULL ELSE SYSUTCDATETIME() END,desactivado_por=CASE WHEN @anterior=0 THEN NULL ELSE desactivado_por END,motivo_desactivacion=CASE WHEN @anterior=0 THEN NULL ELSE @motivo END,actualizado_en=SYSUTCDATETIME() WHERE id_empleado=@id AND activo=@anterior; SELECT CONVERT(int,@@ROWCOUNT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Seguridad_ListarUsuarios
    @inactivos bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_usuario AS Id,nombre_usuario AS Primero, CONVERT(nvarchar(20),id_empleado) AS Segundo,id_empleado,CAST('' AS nvarchar(300)) AS Descripcion,activo,motivo_desactivacion,version_fila FROM dbo.Usuario WHERE activo=1 OR @inactivos=1 ORDER BY Primero;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Seguridad_GuardarUsuarios
    @id int = NULL,
    @version varbinary(8) = NULL,
    @primero nvarchar(50) = NULL,
    @segundo varchar(30) = NULL,
    @descripcion nvarchar(300) = NULL,
    @empleado int = NULL,
    @hash nvarchar(512) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @id IS NOT NULL BEGIN UPDATE dbo.Usuario SET nombre_usuario=@primero,id_empleado=@empleado,contrasena_hash=COALESCE(@hash,contrasena_hash),debe_cambiar_contrasena=CASE WHEN @hash IS NULL THEN debe_cambiar_contrasena ELSE 1 END,contrasena_actualizada_en=CASE WHEN @hash IS NULL THEN contrasena_actualizada_en ELSE SYSUTCDATETIME() END,actualizado_en=SYSUTCDATETIME() WHERE id_usuario=@id AND activo=1 AND version_fila=@version; SELECT CONVERT(int,@@ROWCOUNT); END ELSE BEGIN INSERT dbo.Usuario(nombre_usuario,id_empleado,contrasena_hash) VALUES(@primero,@empleado,@hash); SELECT CONVERT(int,SCOPE_IDENTITY()); END;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Seguridad_CambiarEstadoUsuarios
    @id int = NULL,
    @version varbinary(8) = NULL,
    @activar bit = NULL,
    @motivo nvarchar(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Usuario SET desactivado_en=CASE WHEN @activar=1 THEN NULL ELSE SYSUTCDATETIME() END,desactivado_por=NULL,motivo_desactivacion=CASE WHEN @activar=1 THEN NULL ELSE @motivo END,actualizado_en=SYSUTCDATETIME() WHERE id_usuario=@id AND version_fila=@version AND activo<>@activar; SELECT CONVERT(int,@@ROWCOUNT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Seguridad_ListarRoles
    @inactivos bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_rol AS Id,codigo AS Primero,nombre AS Segundo,descripcion AS Descripcion,activo,motivo_desactivacion,version_fila FROM dbo.Rol WHERE activo=1 OR @inactivos=1 ORDER BY Primero;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Seguridad_GuardarRoles
    @id int = NULL,
    @version varbinary(8) = NULL,
    @primero varchar(30) = NULL,
    @segundo nvarchar(80) = NULL,
    @descripcion nvarchar(300) = NULL,
    @empleado int = NULL,
    @hash nvarchar(512) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @id IS NOT NULL BEGIN UPDATE dbo.Rol SET codigo=@primero,nombre=@segundo,descripcion=@descripcion,actualizado_en=SYSUTCDATETIME() WHERE id_rol=@id AND activo=1 AND version_fila=@version; SELECT CONVERT(int,@@ROWCOUNT); END ELSE BEGIN INSERT dbo.Rol(codigo,nombre,descripcion) VALUES(@primero,@segundo,@descripcion); SELECT CONVERT(int,SCOPE_IDENTITY()); END;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Seguridad_CambiarEstadoRoles
    @id int = NULL,
    @version varbinary(8) = NULL,
    @activar bit = NULL,
    @motivo nvarchar(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Rol SET desactivado_en=CASE WHEN @activar=1 THEN NULL ELSE SYSUTCDATETIME() END,desactivado_por=NULL,motivo_desactivacion=CASE WHEN @activar=1 THEN NULL ELSE @motivo END,actualizado_en=SYSUTCDATETIME() WHERE id_rol=@id AND version_fila=@version AND activo<>@activar; SELECT CONVERT(int,@@ROWCOUNT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Seguridad_ListarPermisos
    @inactivos bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_permiso AS Id,modulo AS Primero,accion AS Segundo,descripcion AS Descripcion,activo,motivo_desactivacion,version_fila FROM dbo.Permiso WHERE activo=1 OR @inactivos=1 ORDER BY Primero;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Seguridad_GuardarPermisos
    @id int = NULL,
    @version varbinary(8) = NULL,
    @primero varchar(50) = NULL,
    @segundo varchar(30) = NULL,
    @descripcion nvarchar(300) = NULL,
    @empleado int = NULL,
    @hash nvarchar(512) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @id IS NOT NULL BEGIN UPDATE dbo.Permiso SET modulo=@primero,accion=@segundo,descripcion=@descripcion,actualizado_en=SYSUTCDATETIME() WHERE id_permiso=@id AND activo=1 AND version_fila=@version; SELECT CONVERT(int,@@ROWCOUNT); END ELSE BEGIN INSERT dbo.Permiso(modulo,accion,descripcion) VALUES(@primero,@segundo,@descripcion); SELECT CONVERT(int,SCOPE_IDENTITY()); END;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Seguridad_CambiarEstadoPermisos
    @id int = NULL,
    @version varbinary(8) = NULL,
    @activar bit = NULL,
    @motivo nvarchar(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Permiso SET desactivado_en=CASE WHEN @activar=1 THEN NULL ELSE SYSUTCDATETIME() END,desactivado_por=NULL,motivo_desactivacion=CASE WHEN @activar=1 THEN NULL ELSE @motivo END,actualizado_en=SYSUTCDATETIME() WHERE id_permiso=@id AND version_fila=@version AND activo<>@activar; SELECT CONVERT(int,@@ROWCOUNT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Seguridad_AsignacionesUsuarios
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT e.id_rol AS Id,e.nombre+CASE WHEN e.activo=0 THEN N' (inactivo)' ELSE N'' END AS Nombre,e.activo,CONVERT(bit,CASE WHEN r.activo=1 THEN 1 ELSE 0 END) AS Asignado FROM dbo.Rol e LEFT JOIN dbo.UsuarioRol r ON r.id_rol=e.id_rol AND r.id_usuario=@id WHERE e.activo=1 OR r.activo=1 ORDER BY Nombre;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Seguridad_LeerAsignacionesUsuarios
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_rol,activo FROM dbo.UsuarioRol WITH(UPDLOCK,HOLDLOCK) WHERE id_usuario=@id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Seguridad_GuardarAsignacionUsuarios
    @id int = NULL,
    @destino int = NULL,
    @activo bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @activo=1 AND NOT EXISTS(SELECT 1 FROM dbo.Rol WITH(UPDLOCK,HOLDLOCK) WHERE id_rol=@destino AND activo=1) THROW 50001,'No se pueden agregar asignaciones a registros inactivos.',1; IF EXISTS(SELECT 1 FROM dbo.UsuarioRol WHERE id_usuario=@id AND id_rol=@destino) UPDATE dbo.UsuarioRol SET activo=@activo,asignado_en=SYSUTCDATETIME(),asignado_por=NULL WHERE id_usuario=@id AND id_rol=@destino; ELSE INSERT dbo.UsuarioRol(id_usuario,id_rol,activo) VALUES(@id,@destino,@activo);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Seguridad_AsignacionesRoles
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT e.id_permiso AS Id,e.codigo+CASE WHEN e.activo=0 THEN N' (inactivo)' ELSE N'' END AS Nombre,e.activo,CONVERT(bit,CASE WHEN r.activo=1 THEN 1 ELSE 0 END) AS Asignado,e.modulo AS Modulo,e.accion AS Accion,e.descripcion AS Descripcion FROM dbo.Permiso e LEFT JOIN dbo.RolPermiso r ON r.id_permiso=e.id_permiso AND r.id_rol=@id WHERE e.activo=1 OR r.activo=1 ORDER BY Nombre;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Seguridad_LeerAsignacionesRoles
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_permiso,activo FROM dbo.RolPermiso WITH(UPDLOCK,HOLDLOCK) WHERE id_rol=@id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Seguridad_GuardarAsignacionRoles
    @id int = NULL,
    @destino int = NULL,
    @activo bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @activo=1 AND NOT EXISTS(SELECT 1 FROM dbo.Permiso WITH(UPDLOCK,HOLDLOCK) WHERE id_permiso=@destino AND activo=1) THROW 50001,'No se pueden agregar asignaciones a registros inactivos.',1; IF EXISTS(SELECT 1 FROM dbo.RolPermiso WHERE id_rol=@id AND id_permiso=@destino) UPDATE dbo.RolPermiso SET activo=@activo,asignado_en=SYSUTCDATETIME(),asignado_por=NULL WHERE id_rol=@id AND id_permiso=@destino; ELSE INSERT dbo.RolPermiso(id_rol,id_permiso,activo) VALUES(@id,@destino,@activo);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Seguridad_AsegurarPermiso
    @modulo varchar(50) = NULL,
    @accion varchar(30) = NULL,
    @descripcion nvarchar(300) = NULL,
    @usuario int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Permiso(modulo,accion,descripcion,creado_por) SELECT @modulo,@accion,@descripcion,@usuario WHERE NOT EXISTS(SELECT 1 FROM dbo.Permiso WITH(UPDLOCK,HOLDLOCK) WHERE modulo=@modulo AND accion=@accion);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Fuente1
    @limite int = NULL,
    @buscar nvarchar(150) = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP(@limite) p.id_producto,p.nombre,CONCAT(p.codigo_barras,N' · ',c.nombre,CASE WHEN p.activo=0 THEN N' · Inactivo' ELSE N'' END),@tienda FROM dbo.Producto p JOIN dbo.Categoria c ON c.id_categoria=p.id_categoria WHERE (1=1) AND CHARINDEX(@buscar COLLATE Latin1_General_100_CI_AI,CONVERT(nvarchar(max),CONCAT(p.codigo_barras,N' ',p.nombre,N' ',c.nombre)) COLLATE Latin1_General_100_CI_AI)>0 ORDER BY p.nombre,p.id_producto;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Detalle1
    @id int = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.codigo_barras AS Código,p.nombre AS Producto,c.nombre AS Categoría,pr.nombre_empresa AS Proveedor,
        p.precio_unitario AS Precio,p.activo AS Activo,p.motivo_desactivacion AS [Motivo de desactivación],
        CASE WHEN @tienda IS NULL THEN p.stock_actual ELSE ISNULL(i.existencia,0) END AS Existencia
    FROM dbo.vw_ProductoStock p JOIN dbo.Categoria c ON c.id_categoria=p.id_categoria
    JOIN dbo.Proveedor pr ON pr.id_proveedor=p.id_proveedor
    LEFT JOIN dbo.InventarioTienda i ON i.id_producto=p.id_producto AND i.id_tienda=@tienda WHERE p.id_producto=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Fuente2
    @limite int = NULL,
    @buscar nvarchar(150) = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP(@limite) c.id_categoria,c.nombre,CONCAT(c.descripcion,CASE WHEN c.activo=0 THEN N' · Inactiva' ELSE N'' END),@tienda FROM dbo.Categoria c WHERE (1=1) AND CHARINDEX(@buscar COLLATE Latin1_General_100_CI_AI,CONVERT(nvarchar(max),CONCAT(c.nombre,N' ',c.descripcion)) COLLATE Latin1_General_100_CI_AI)>0 ORDER BY c.nombre,c.id_categoria;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Detalle2
    @id int = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT nombre AS Categoría,descripcion AS Descripción,activo AS Activa FROM dbo.Categoria WHERE id_categoria=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Fuente3
    @limite int = NULL,
    @buscar nvarchar(150) = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP(@limite) p.id_proveedor,p.nombre_empresa,CONCAT(p.rtn,N' · ',p.contacto,CASE WHEN p.activo=0 THEN N' · Inactivo' ELSE N'' END),@tienda FROM dbo.Proveedor p WHERE (1=1) AND CHARINDEX(@buscar COLLATE Latin1_General_100_CI_AI,CONVERT(nvarchar(max),CONCAT(p.nombre_empresa,N' ',p.rtn,N' ',p.contacto,N' ',p.telefono,N' ',p.correo)) COLLATE Latin1_General_100_CI_AI)>0 ORDER BY p.nombre_empresa,p.id_proveedor;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Detalle3
    @id int = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT nombre_empresa AS Proveedor,rtn AS RTN,contacto AS Contacto,telefono AS Teléfono,correo AS Correo,direccion AS Dirección,activo AS Activo FROM dbo.Proveedor WHERE id_proveedor=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Fuente4
    @limite int = NULL,
    @buscar nvarchar(150) = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP(@limite) c.id_cliente,c.nombre,CONCAT(c.documento_fiscal,N' · ',c.telefono,CASE WHEN c.activo=0 THEN N' · Inactivo' ELSE N'' END),@tienda FROM dbo.Cliente c WHERE (1=1) AND CHARINDEX(@buscar COLLATE Latin1_General_100_CI_AI,CONVERT(nvarchar(max),CONCAT(c.nombre,N' ',c.documento_fiscal,N' ',c.telefono,N' ',c.correo)) COLLATE Latin1_General_100_CI_AI)>0 ORDER BY c.nombre,c.id_cliente;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Detalle4
    @id int = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT nombre AS Cliente,documento_fiscal AS Documento,telefono AS Teléfono,correo AS Correo,direccion AS Dirección,activo AS Activo FROM dbo.Cliente WHERE id_cliente=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Fuente5
    @limite int = NULL,
    @buscar nvarchar(150) = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP(@limite) e.id_empleado,e.nombre,CONCAT(e.codigo,N' · ',t.nombre,CASE WHEN e.activo=0 THEN N' · Inactivo' ELSE N'' END),e.id_tienda FROM dbo.Empleado e JOIN dbo.Tienda t ON t.id_tienda=e.id_tienda WHERE (@tienda IS NULL OR e.id_tienda=@tienda) AND CHARINDEX(@buscar COLLATE Latin1_General_100_CI_AI,CONVERT(nvarchar(max),CONCAT(e.nombre,N' ',e.codigo,N' ',e.telefono,N' ',e.correo,N' ',t.nombre)) COLLATE Latin1_General_100_CI_AI)>0 ORDER BY e.nombre,e.id_empleado;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Detalle5
    @id int = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT e.codigo AS Código,e.nombre AS Empleado,e.telefono AS Teléfono,e.correo AS Correo,t.nombre AS Tienda,e.activo AS Activo FROM dbo.Empleado e JOIN dbo.Tienda t ON t.id_tienda=e.id_tienda WHERE e.id_empleado=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Fuente6
    @limite int = NULL,
    @buscar nvarchar(150) = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP(@limite) t.id_tienda,t.nombre,CONCAT(t.codigo,N' · ',t.direccion,CASE WHEN t.activo=0 THEN N' · Inactiva' ELSE N'' END),t.id_tienda FROM dbo.Tienda t WHERE (@tienda IS NULL OR t.id_tienda=@tienda) AND CHARINDEX(@buscar COLLATE Latin1_General_100_CI_AI,CONVERT(nvarchar(max),CONCAT(t.codigo,N' ',t.nombre,N' ',t.direccion,N' ',t.telefono)) COLLATE Latin1_General_100_CI_AI)>0 ORDER BY t.nombre,t.id_tienda;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Detalle6
    @id int = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT codigo AS Código,nombre AS Tienda,direccion AS Dirección,telefono AS Teléfono,activo AS Activa FROM dbo.Tienda WHERE id_tienda=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Fuente7
    @limite int = NULL,
    @buscar nvarchar(150) = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP(@limite) c.id_compra,c.numero_factura,CONCAT(p.nombre_empresa,N' · ',t.nombre,N' · ',c.estado),c.id_tienda FROM dbo.Compra c JOIN dbo.Proveedor p ON p.id_proveedor=c.id_proveedor JOIN dbo.Tienda t ON t.id_tienda=c.id_tienda WHERE (@tienda IS NULL OR c.id_tienda=@tienda) AND CHARINDEX(@buscar COLLATE Latin1_General_100_CI_AI,CONVERT(nvarchar(max),CONCAT(c.id_compra,N' ',c.numero_factura,N' ',p.nombre_empresa,N' ',t.nombre,N' ',c.observaciones)) COLLATE Latin1_General_100_CI_AI)>0 ORDER BY c.numero_factura,c.id_compra;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Fuente8
    @limite int = NULL,
    @buscar nvarchar(150) = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP(@limite) v.id_venta,v.numero,CONCAT(c.nombre,N' · ',t.nombre,N' · ',v.estado),v.id_tienda FROM dbo.Venta v JOIN dbo.Cliente c ON c.id_cliente=v.id_cliente JOIN dbo.Tienda t ON t.id_tienda=v.id_tienda WHERE (@tienda IS NULL OR v.id_tienda=@tienda) AND CHARINDEX(@buscar COLLATE Latin1_General_100_CI_AI,CONVERT(nvarchar(max),CONCAT(v.id_venta,N' ',v.numero,N' ',c.nombre,N' ',v.rtn_cliente,N' ',t.nombre,N' ',v.observaciones)) COLLATE Latin1_General_100_CI_AI)>0 ORDER BY v.numero,v.id_venta;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Detalle8
    @id int = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT v.numero AS Factura,v.fecha AS [Fecha UTC],c.nombre AS Cliente,v.rtn_cliente AS RTN,t.nombre AS Tienda,
        v.estado AS Estado,v.cai AS CAI,total.total AS Total,v.observaciones AS Observaciones
    FROM dbo.Venta v JOIN dbo.Cliente c ON c.id_cliente=v.id_cliente JOIN dbo.Tienda t ON t.id_tienda=v.id_tienda
    JOIN dbo.vw_VentaTotal total ON total.id_venta=v.id_venta WHERE v.id_venta=@id;
    SELECT nombre_producto AS Producto,cantidad AS Cantidad,precio_unitario AS Precio,subtotal AS Subtotal,tasa_isv AS [ISV %],isv AS ISV,total_linea AS Total
        FROM dbo.DetalleVenta WHERE id_venta=@id ORDER BY id_detalle_venta;
    SELECT m.nombre AS Método,p.monto AS Monto,p.monto_recibido AS Recibido,p.referencia AS Referencia
        FROM dbo.PagoVenta p JOIN dbo.MetodoPago m ON m.id_metodo_pago=p.id_metodo_pago WHERE p.id_venta=@id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Fuente9
    @limite int = NULL,
    @buscar nvarchar(150) = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP(@limite) a.id_apartado,CONCAT(N'Apartado #',a.id_apartado),CONCAT(c.nombre,N' · ',t.nombre,N' · ',a.estado),a.id_tienda FROM dbo.Apartado a JOIN dbo.Cliente c ON c.id_cliente=a.id_cliente JOIN dbo.Tienda t ON t.id_tienda=a.id_tienda WHERE (@tienda IS NULL OR a.id_tienda=@tienda) AND CHARINDEX(@buscar COLLATE Latin1_General_100_CI_AI,CONVERT(nvarchar(max),CONCAT(N'Apartado #',a.id_apartado,N' ',c.nombre,N' ',t.nombre)) COLLATE Latin1_General_100_CI_AI)>0 ORDER BY CONCAT(N'Apartado #',a.id_apartado),a.id_apartado;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Fuente10
    @limite int = NULL,
    @buscar nvarchar(150) = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP(@limite) d.id_devolucion,CONCAT(N'Devolución #',d.id_devolucion),CONCAT(v.numero,N' · ',c.nombre,N' · ',t.nombre,N' · ',d.estado),d.id_tienda FROM dbo.Devolucion d JOIN dbo.Venta v ON v.id_venta=d.id_venta JOIN dbo.Cliente c ON c.id_cliente=v.id_cliente JOIN dbo.Tienda t ON t.id_tienda=d.id_tienda WHERE (@tienda IS NULL OR d.id_tienda=@tienda) AND CHARINDEX(@buscar COLLATE Latin1_General_100_CI_AI,CONVERT(nvarchar(max),CONCAT(N'Devolución #',d.id_devolucion,N' ',v.numero,N' ',c.nombre,N' ',t.nombre,N' ',d.motivo)) COLLATE Latin1_General_100_CI_AI)>0 ORDER BY CONCAT(N'Devolución #',d.id_devolucion),d.id_devolucion;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Fuente11
    @limite int = NULL,
    @buscar nvarchar(150) = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP(@limite) t.id_traspaso,CONCAT(N'Traspaso #',t.id_traspaso),CONCAT(o.nombre,N' → ',d.nombre,N' · ',t.estado),@tienda FROM dbo.Traspaso t JOIN dbo.Tienda o ON o.id_tienda=t.id_tienda_origen JOIN dbo.Tienda d ON d.id_tienda=t.id_tienda_destino WHERE (@tienda IS NULL OR t.id_tienda_origen=@tienda OR t.id_tienda_destino=@tienda) AND CHARINDEX(@buscar COLLATE Latin1_General_100_CI_AI,CONVERT(nvarchar(max),CONCAT(N'Traspaso #',t.id_traspaso,N' ',o.nombre,N' ',d.nombre,N' ',t.observaciones)) COLLATE Latin1_General_100_CI_AI)>0 ORDER BY CONCAT(N'Traspaso #',t.id_traspaso),t.id_traspaso;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Detalle11
    @id int = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.id_traspaso AS Número,o.nombre AS Origen,d.nombre AS Destino,t.estado AS Estado,t.solicitado_en AS [Fecha UTC],t.observaciones AS Observaciones FROM dbo.Traspaso t JOIN dbo.Tienda o ON o.id_tienda=t.id_tienda_origen JOIN dbo.Tienda d ON d.id_tienda=t.id_tienda_destino WHERE t.id_traspaso=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Fuente12
    @limite int = NULL,
    @buscar nvarchar(150) = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP(@limite) i.id_producto,p.nombre,CONCAT(p.codigo_barras,N' · ',t.nombre,N' · Disponible: ',i.existencia-i.reservado),i.id_tienda FROM dbo.InventarioTienda i JOIN dbo.Producto p ON p.id_producto=i.id_producto JOIN dbo.Tienda t ON t.id_tienda=i.id_tienda WHERE (@tienda IS NULL OR i.id_tienda=@tienda) AND CHARINDEX(@buscar COLLATE Latin1_General_100_CI_AI,CONVERT(nvarchar(max),CONCAT(p.codigo_barras,N' ',p.nombre,N' ',t.nombre)) COLLATE Latin1_General_100_CI_AI)>0 ORDER BY p.nombre,i.id_producto;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Detalle12
    @id int = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.codigo_barras AS Código,p.nombre AS Producto,t.nombre AS Tienda,i.existencia AS Existencia,i.reservado AS Reservado,i.existencia-i.reservado AS Disponible,i.stock_minimo AS Mínimo FROM dbo.InventarioTienda i JOIN dbo.Producto p ON p.id_producto=i.id_producto JOIN dbo.Tienda t ON t.id_tienda=i.id_tienda WHERE i.id_producto=@id AND i.id_tienda=@tienda
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Fuente13
    @limite int = NULL,
    @buscar nvarchar(150) = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP(@limite) u.id_usuario,u.nombre_usuario,CONCAT(e.nombre,CASE WHEN u.activo=0 THEN N' · Inactivo' ELSE N'' END),@tienda FROM dbo.Usuario u JOIN dbo.Empleado e ON e.id_empleado=u.id_empleado WHERE (1=1) AND CHARINDEX(@buscar COLLATE Latin1_General_100_CI_AI,CONVERT(nvarchar(max),CONCAT(u.nombre_usuario,N' ',e.nombre)) COLLATE Latin1_General_100_CI_AI)>0 ORDER BY u.nombre_usuario,u.id_usuario;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Detalle13
    @id int = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT u.nombre_usuario AS Usuario,e.nombre AS Empleado,u.activo AS Activo,u.debe_cambiar_contrasena AS [Cambio de contraseña pendiente] FROM dbo.Usuario u JOIN dbo.Empleado e ON e.id_empleado=u.id_empleado WHERE u.id_usuario=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Fuente14
    @limite int = NULL,
    @buscar nvarchar(150) = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP(@limite) r.id_rol,r.nombre,CONCAT(r.codigo,N' · ',r.descripcion),@tienda FROM dbo.Rol r WHERE (1=1) AND CHARINDEX(@buscar COLLATE Latin1_General_100_CI_AI,CONVERT(nvarchar(max),CONCAT(r.codigo,N' ',r.nombre,N' ',r.descripcion)) COLLATE Latin1_General_100_CI_AI)>0 ORDER BY r.nombre,r.id_rol;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Detalle14
    @id int = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT codigo AS Código,nombre AS Rol,descripcion AS Descripción,activo AS Activo FROM dbo.Rol WHERE id_rol=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Fuente15
    @limite int = NULL,
    @buscar nvarchar(150) = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP(@limite) p.id_permiso,p.codigo,CONCAT(p.descripcion,CASE WHEN p.activo=0 THEN N' · Inactivo' ELSE N'' END),@tienda FROM dbo.Permiso p WHERE (1=1) AND CHARINDEX(@buscar COLLATE Latin1_General_100_CI_AI,CONVERT(nvarchar(max),CONCAT(p.codigo,N' ',p.descripcion)) COLLATE Latin1_General_100_CI_AI)>0 ORDER BY p.codigo,p.id_permiso;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Busqueda_Detalle15
    @id int = NULL,
    @tienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT codigo AS Código,modulo AS Módulo,accion AS Acción,descripcion AS Descripción,activo AS Activo FROM dbo.Permiso WHERE id_permiso=@id
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Directorio_Tiendas
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_tienda, nombre FROM dbo.Tienda WHERE activo=1 ORDER BY nombre
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Seguridad_Empleados
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_empleado AS Id, nombre AS Nombre, activo FROM dbo.Empleado ORDER BY nombre
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Seguridad_PermisosPorRol
AS
BEGIN
    SET NOCOUNT ON;
    SELECT r.id_rol AS IdRol, r.codigo AS CodigoRol, p.id_permiso AS IdPermiso,
           p.modulo AS Modulo, p.accion AS Accion, p.descripcion AS Descripcion
    FROM dbo.Rol r
    LEFT JOIN dbo.RolPermiso rp ON rp.id_rol=r.id_rol AND rp.activo=1
    LEFT JOIN dbo.Permiso p ON p.id_permiso=rp.id_permiso AND p.activo=1
    WHERE r.activo=1
    ORDER BY r.id_rol, p.modulo, p.accion
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Seguridad_Guardar
    @empleado int = NULL,
    @id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM dbo.Empleado e WITH (UPDLOCK,HOLDLOCK) WHERE e.id_empleado=@empleado
    AND (e.activo=1 OR EXISTS(SELECT 1 FROM dbo.Usuario u WHERE u.id_usuario=@id AND u.id_empleado=e.id_empleado))
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Modificar_ResolverTraspaso
    @id int = NULL,
    @estado varchar(20) = NULL,
    @version varbinary(32) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Traspaso SET estado=@estado
                    WHERE id_traspaso=@id AND version_fila=@version AND
                    ((estado='PENDIENTE' AND @estado IN ('APROBADO','RECHAZADO','CANCELADO'))
                     OR (estado='APROBADO' AND @estado IN ('EN_TRANSITO','CANCELADO'))
                     OR (estado='EN_TRANSITO' AND @estado='RECIBIDO'));
                    IF @@ROWCOUNT=0 THROW 50003, 'La solicitud cambió o no permite esta transición. Actualice la lista.', 1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Sistema_VerificarProcedimientos
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS(SELECT 1 FROM (VALUES
        (N'dbo.usp_Acceso_CambiarClave'),
        (N'dbo.usp_Acceso_Cerrar'),
        (N'dbo.usp_Acceso_CrearAdministradorTemporal'),
        (N'dbo.usp_Acceso_CrearAdministradorTemporal_2'),
        (N'dbo.usp_Acceso_Ingresar'),
        (N'dbo.usp_Acceso_Ingresar_2'),
        (N'dbo.usp_Acceso_Ingresar_3'),
        (N'dbo.usp_Acceso_Ingresar_4'),
        (N'dbo.usp_Acceso_Ingresar_5'),
        (N'dbo.usp_Acceso_Ingresar_6'),
        (N'dbo.usp_Acceso_Vigente'),
        (N'dbo.usp_Apartado_Abonar'),
        (N'dbo.usp_Apartado_Bloquear'),
        (N'dbo.usp_Apartado_Cerrar'),
        (N'dbo.usp_Apartado_ClientesActivos'),
        (N'dbo.usp_Apartado_Crear'),
        (N'dbo.usp_Apartado_Crear_2'),
        (N'dbo.usp_Apartado_Crear_3'),
        (N'dbo.usp_Apartado_Entregar'),
        (N'dbo.usp_Apartado_Entregar_2'),
        (N'dbo.usp_Apartado_Entregar_3'),
        (N'dbo.usp_Apartado_Entregar_4'),
        (N'dbo.usp_Apartado_Entregar_5'),
        (N'dbo.usp_Apartado_Entregar_6'),
        (N'dbo.usp_Apartado_Entregar_7'),
        (N'dbo.usp_Apartado_Entregar_8'),
        (N'dbo.usp_Apartado_Entregar_9'),
        (N'dbo.usp_Apartado_Listar'),
        (N'dbo.usp_Apartado_Obtener'),
        (N'dbo.usp_Apartado_Obtener_2'),
        (N'dbo.usp_Apartado_Obtener_3'),
        (N'dbo.usp_Apartado_Obtener_4'),
        (N'dbo.usp_Apartado_Reembolsar'),
        (N'dbo.usp_Apartado_Reembolsar_2'),
        (N'dbo.usp_Apartado_Vigente'),
        (N'dbo.usp_Auditoria_Listar'),
        (N'dbo.usp_Auditoria_RegistrarExportacion'),
        (N'dbo.usp_Auditoria_RegistrarNavegacion'),
        (N'dbo.usp_Autorizacion_Obtener'),
        (N'dbo.usp_Busqueda_Detalle1'),
        (N'dbo.usp_Busqueda_Detalle11'),
        (N'dbo.usp_Busqueda_Detalle12'),
        (N'dbo.usp_Busqueda_Detalle13'),
        (N'dbo.usp_Busqueda_Detalle14'),
        (N'dbo.usp_Busqueda_Detalle15'),
        (N'dbo.usp_Busqueda_Detalle2'),
        (N'dbo.usp_Busqueda_Detalle3'),
        (N'dbo.usp_Busqueda_Detalle4'),
        (N'dbo.usp_Busqueda_Detalle5'),
        (N'dbo.usp_Busqueda_Detalle6'),
        (N'dbo.usp_Busqueda_Detalle8'),
        (N'dbo.usp_Busqueda_Fuente1'),
        (N'dbo.usp_Busqueda_Fuente10'),
        (N'dbo.usp_Busqueda_Fuente11'),
        (N'dbo.usp_Busqueda_Fuente12'),
        (N'dbo.usp_Busqueda_Fuente13'),
        (N'dbo.usp_Busqueda_Fuente14'),
        (N'dbo.usp_Busqueda_Fuente15'),
        (N'dbo.usp_Busqueda_Fuente2'),
        (N'dbo.usp_Busqueda_Fuente3'),
        (N'dbo.usp_Busqueda_Fuente4'),
        (N'dbo.usp_Busqueda_Fuente5'),
        (N'dbo.usp_Busqueda_Fuente6'),
        (N'dbo.usp_Busqueda_Fuente7'),
        (N'dbo.usp_Busqueda_Fuente8'),
        (N'dbo.usp_Busqueda_Fuente9'),
        (N'dbo.usp_CargaMasiva_CodigosExistentes'),
        (N'dbo.usp_CargaMasiva_ImportarProductos'),
        (N'dbo.usp_CargaMasiva_ImportarProductos_2'),
        (N'dbo.usp_CargaMasiva_ImportarProductos_3'),
        (N'dbo.usp_CargaMasiva_ImportarProductos_4'),
        (N'dbo.usp_CargaMasiva_ImportarProductos_5'),
        (N'dbo.usp_CargaMasiva_ImportarProductos_6'),
        (N'dbo.usp_CargaMasiva_MapaCategorias'),
        (N'dbo.usp_CargaMasiva_MapaProveedoresPorRtn'),
        (N'dbo.usp_Categoria_Actualizar'),
        (N'dbo.usp_Categoria_Desactivar'),
        (N'dbo.usp_Categoria_ExisteNombre'),
        (N'dbo.usp_Categoria_Insertar'),
        (N'dbo.usp_Categoria_Listar'),
        (N'dbo.usp_Categoria_Reactivar'),
        (N'dbo.usp_Cliente_Actualizar'),
        (N'dbo.usp_Cliente_Desactivar'),
        (N'dbo.usp_Cliente_Insertar'),
        (N'dbo.usp_Cliente_Listar'),
        (N'dbo.usp_Cliente_Reactivar'),
        (N'dbo.usp_Compra_Anular'),
        (N'dbo.usp_Compra_ComprobarVersion'),
        (N'dbo.usp_Compra_ComprobarVersion_2'),
        (N'dbo.usp_Compra_Confirmar'),
        (N'dbo.usp_Compra_Confirmar_2'),
        (N'dbo.usp_Compra_Guardar'),
        (N'dbo.usp_Compra_Guardar_2'),
        (N'dbo.usp_Compra_Guardar_3'),
        (N'dbo.usp_Compra_Guardar_4'),
        (N'dbo.usp_Compra_Listar'),
        (N'dbo.usp_Compra_Obtener'),
        (N'dbo.usp_Compra_Obtener_2'),
        (N'dbo.usp_Compra_Preparar'),
        (N'dbo.usp_Compra_Productos'),
        (N'dbo.usp_Compra_Proveedores'),
        (N'dbo.usp_Compra_Tiendas'),
        (N'dbo.usp_Compra_ValidarEntidades'),
        (N'dbo.usp_Compra_ValidarEntidades_2'),
        (N'dbo.usp_Conexion_AbrirConexion'),
        (N'dbo.usp_ConfiguracionFacturacion_Guardar'),
        (N'dbo.usp_ConfiguracionFacturacion_Guardar_2'),
        (N'dbo.usp_ConfiguracionFacturacion_Obtener'),
        (N'dbo.usp_Devolucion_Anular'),
        (N'dbo.usp_Devolucion_Bloquear'),
        (N'dbo.usp_Devolucion_Bloquear_2'),
        (N'dbo.usp_Devolucion_Confirmar'),
        (N'dbo.usp_Devolucion_Guardar'),
        (N'dbo.usp_Devolucion_Guardar_2'),
        (N'dbo.usp_Devolucion_Guardar_3'),
        (N'dbo.usp_Devolucion_Guardar_4'),
        (N'dbo.usp_Devolucion_LineasVenta'),
        (N'dbo.usp_Devolucion_Listar'),
        (N'dbo.usp_Devolucion_Obtener'),
        (N'dbo.usp_Devolucion_Obtener_2'),
        (N'dbo.usp_Devolucion_Obtener_3'),
        (N'dbo.usp_Devolucion_Reembolsar'),
        (N'dbo.usp_Devolucion_Reembolsar_2'),
        (N'dbo.usp_Devolucion_Ventas'),
        (N'dbo.usp_Directorio_CambiarEstadoClientes'),
        (N'dbo.usp_Directorio_CambiarEstadoEmpleados'),
        (N'dbo.usp_Directorio_CambiarEstadoProveedores'),
        (N'dbo.usp_Directorio_GuardarClientes'),
        (N'dbo.usp_Directorio_GuardarEmpleados'),
        (N'dbo.usp_Directorio_ListarClientes'),
        (N'dbo.usp_Directorio_ListarEmpleados'),
        (N'dbo.usp_Directorio_ListarProveedores'),
        (N'dbo.usp_Directorio_Tiendas'),
        (N'dbo.usp_FlujoVenta_Evento'),
        (N'dbo.usp_FlujoVenta_Preparar'),
        (N'dbo.usp_FlujoVenta_ValidarPago'),
        (N'dbo.usp_Inicio_Obtener'),
        (N'dbo.usp_Inventario_AlertasStock'),
        (N'dbo.usp_Inventario_ComprobarVersion'),
        (N'dbo.usp_Inventario_Existencias'),
        (N'dbo.usp_Inventario_GuardarMinimo'),
        (N'dbo.usp_Inventario_Movimientos'),
        (N'dbo.usp_Inventario_Preparar'),
        (N'dbo.usp_Modificar_ResolverTraspaso'),
        (N'dbo.usp_Passkey_CargarParaLogin'),
        (N'dbo.usp_Passkey_CargarParaLogin_2'),
        (N'dbo.usp_Passkey_CredencialDisponible'),
        (N'dbo.usp_Passkey_FinalizarLogin'),
        (N'dbo.usp_Passkey_FinalizarLogin_2'),
        (N'dbo.usp_Passkey_FinalizarLogin_3'),
        (N'dbo.usp_Passkey_FinalizarLogin_4'),
        (N'dbo.usp_Passkey_FinalizarLogin_5'),
        (N'dbo.usp_Passkey_FinalizarLogin_6'),
        (N'dbo.usp_Passkey_Guardar'),
        (N'dbo.usp_Passkey_Guardar_2'),
        (N'dbo.usp_Passkey_Guardar_3'),
        (N'dbo.usp_Passkey_IdentidadActual'),
        (N'dbo.usp_Passkey_LeerCredenciales'),
        (N'dbo.usp_Passkey_Listar'),
        (N'dbo.usp_Passkey_RegistrarEvento'),
        (N'dbo.usp_Passkey_RegistrarFalloLogin'),
        (N'dbo.usp_Passkey_Revocar'),
        (N'dbo.usp_Passkey_UserHandlePertenece'),
        (N'dbo.usp_Passkey_ValidarClaveActual'),
        (N'dbo.usp_Passkey_ValidarClaveActual_2'),
        (N'dbo.usp_Passkey_ValidarClaveActual_3'),
        (N'dbo.usp_Producto_Actualizar'),
        (N'dbo.usp_Producto_Desactivar'),
        (N'dbo.usp_Producto_ExisteCodigo'),
        (N'dbo.usp_Producto_Insertar'),
        (N'dbo.usp_Producto_Listar'),
        (N'dbo.usp_Producto_Reactivar'),
        (N'dbo.usp_Proveedor_Actualizar'),
        (N'dbo.usp_Proveedor_Desactivar'),
        (N'dbo.usp_Proveedor_ExisteRtn'),
        (N'dbo.usp_Proveedor_Insertar'),
        (N'dbo.usp_Proveedor_Listar'),
        (N'dbo.usp_Proveedor_ListarParaCombo'),
        (N'dbo.usp_Proveedor_Reactivar'),
        (N'dbo.usp_Seguridad_AsegurarPermiso'),
        (N'dbo.usp_Seguridad_AsignacionesRoles'),
        (N'dbo.usp_Seguridad_AsignacionesUsuarios'),
        (N'dbo.usp_Seguridad_CambiarEstadoPermisos'),
        (N'dbo.usp_Seguridad_CambiarEstadoRoles'),
        (N'dbo.usp_Seguridad_CambiarEstadoUsuarios'),
        (N'dbo.usp_Seguridad_Empleados'),
        (N'dbo.usp_Seguridad_Guardar'),
        (N'dbo.usp_Seguridad_GuardarAsignacionRoles'),
        (N'dbo.usp_Seguridad_GuardarAsignacionUsuarios'),
        (N'dbo.usp_Seguridad_GuardarPermisos'),
        (N'dbo.usp_Seguridad_GuardarRoles'),
        (N'dbo.usp_Seguridad_GuardarUsuarios'),
        (N'dbo.usp_Seguridad_LeerAsignacionesRoles'),
        (N'dbo.usp_Seguridad_LeerAsignacionesUsuarios'),
        (N'dbo.usp_Seguridad_ListarPermisos'),
        (N'dbo.usp_Seguridad_ListarRoles'),
        (N'dbo.usp_Seguridad_ListarUsuarios'),
        (N'dbo.usp_Seguridad_PermisosPorRol'),
        (N'dbo.usp_SesionActual_Validar'),
        (N'dbo.usp_Venta_ClientesActivos'),
        (N'dbo.usp_Venta_MetodosPago'),
        (N'dbo.usp_Venta_TiendasActivas'),
        (N'dbo.usp_Sistema_VerificarProcedimientos'),
        (N'dbo.usp_Sistema_VersionProcedimientos'),
        (N'dbo.usp_Tienda_Actualizar'),
        (N'dbo.usp_Tienda_Desactivar'),
        (N'dbo.usp_Tienda_Insertar'),
        (N'dbo.usp_Tienda_Listar'),
        (N'dbo.usp_Tienda_ListarParaSeleccion'),
        (N'dbo.usp_Tienda_Reactivar'),
        (N'dbo.usp_Traspaso_Detalle'),
        (N'dbo.usp_Traspaso_Guardar'),
        (N'dbo.usp_Traspaso_Guardar_2'),
        (N'dbo.usp_Traspaso_Guardar_3'),
        (N'dbo.usp_Traspaso_Guardar_4'),
        (N'dbo.usp_Traspaso_Guardar_5'),
        (N'dbo.usp_Traspaso_Historial'),
        (N'dbo.usp_Traspaso_Listar'),
        (N'dbo.usp_Traspaso_PrepararOperacion'),
        (N'dbo.usp_Traspaso_Productos'),
        (N'dbo.usp_Traspaso_Usuarios'),
        (N'dbo.usp_Traspaso_ValidarUsuario'),
        (N'dbo.usp_Venta_Comprobante'),
        (N'dbo.usp_Venta_Emitir'),
        (N'dbo.usp_Venta_Emitir_2'),
        (N'dbo.usp_Venta_Emitir_3'),
        (N'dbo.usp_Venta_Emitir_4'),
        (N'dbo.usp_Venta_Emitir_5'),
        (N'dbo.usp_Venta_Historial'),
        (N'dbo.usp_Venta_Productos')
    ) r(nombre) WHERE OBJECT_ID(r.nombre,N'P') IS NULL)
        THROW 51001,'Faltan procedimientos almacenados del ERP. Reinstale las migraciones 007 y 008.',1;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Sistema_VersionProcedimientos
AS
BEGIN
    SET NOCOUNT ON;
    SELECT N'20261203.1';
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Venta_ClientesActivos AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_cliente,nombre,documento_fiscal FROM dbo.Cliente WHERE activo=1 ORDER BY nombre;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Venta_MetodosPago AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_metodo_pago,nombre,codigo FROM dbo.MetodoPago WHERE activo=1 ORDER BY nombre;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Venta_TiendasActivas AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_tienda,nombre FROM dbo.Tienda WHERE activo=1 ORDER BY nombre;
END;
GO
