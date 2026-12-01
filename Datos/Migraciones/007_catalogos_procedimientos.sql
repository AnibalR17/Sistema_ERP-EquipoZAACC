-- Procedimientos de consultas2.sql: instalar en la base ERP seleccionada.
SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

/* PRODUCTO: leer, comprobar clave y CRUD */
CREATE OR ALTER PROCEDURE dbo.usp_Producto_Listar
    @incluirInactivos bit = 0,
    @idTienda int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.id_producto, p.codigo_barras, p.nombre,
           c.nombre AS categoria,
           CASE WHEN @idTienda IS NULL THEN p.stock_actual
                ELSE ISNULL(i.existencia, 0) END AS stock_actual,
           p.precio_unitario, p.id_categoria, p.id_proveedor,
           p.activo, p.motivo_desactivacion
    FROM dbo.vw_ProductoStock AS p
    INNER JOIN dbo.Categoria AS c ON c.id_categoria = p.id_categoria
    LEFT JOIN dbo.InventarioTienda AS i
      ON i.id_producto = p.id_producto AND i.id_tienda = @idTienda
    WHERE p.activo = 1 OR @incluirInactivos = 1
    ORDER BY p.nombre;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Producto_ExisteCodigo
    @codigo nvarchar(50),
    @excluirId int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CONVERT(bit, CASE WHEN EXISTS
    (
        SELECT 1 FROM dbo.Producto
        WHERE codigo_barras = @codigo
          AND (@excluirId IS NULL OR id_producto <> @excluirId)
    ) THEN 1 ELSE 0 END) AS existe;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Producto_Insertar
    @codigo nvarchar(50), @nombre nvarchar(150), @precio decimal(10,2),
    @idCategoria int, @idProveedor int
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @insertados TABLE (id_producto int);
    INSERT dbo.Producto(codigo_barras,nombre,precio_unitario,id_categoria,id_proveedor)
    OUTPUT INSERTED.id_producto INTO @insertados
    VALUES(@codigo,@nombre,@precio,@idCategoria,@idProveedor);
    SELECT id_producto FROM @insertados;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Producto_Actualizar
    @id int, @codigo nvarchar(50), @nombre nvarchar(150), @precio decimal(10,2),
    @idCategoria int, @idProveedor int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Producto
       SET codigo_barras=@codigo, nombre=@nombre, precio_unitario=@precio,
           id_categoria=@idCategoria, id_proveedor=@idProveedor,
           actualizado_en=SYSUTCDATETIME()
     WHERE id_producto=@id AND activo=1;
    SELECT CONVERT(int,@@ROWCOUNT) AS filasAfectadas;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Producto_Desactivar
    @id int, @motivo nvarchar(300)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Producto
       SET desactivado_en=SYSUTCDATETIME(), motivo_desactivacion=@motivo,
           actualizado_en=SYSUTCDATETIME()
     WHERE id_producto=@id AND activo=1;
    SELECT CONVERT(int,@@ROWCOUNT) AS filasAfectadas;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Producto_Reactivar @id int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Producto
       SET desactivado_en=NULL, desactivado_por=NULL, motivo_desactivacion=NULL,
           actualizado_en=SYSUTCDATETIME()
     WHERE id_producto=@id AND activo=0;
    SELECT CONVERT(int,@@ROWCOUNT) AS filasAfectadas;
END;
GO

/* CATEGORIA */
CREATE OR ALTER PROCEDURE dbo.usp_Categoria_Listar @incluirInactivas bit = 0
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_categoria,nombre,descripcion,activo
    FROM dbo.Categoria
    WHERE activo=1 OR @incluirInactivas=1
    ORDER BY nombre;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Categoria_ExisteNombre
    @nombre nvarchar(100), @excluirId int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CONVERT(bit,CASE WHEN EXISTS
    (SELECT 1 FROM dbo.Categoria WHERE nombre=@nombre
       AND (@excluirId IS NULL OR id_categoria<>@excluirId))
    THEN 1 ELSE 0 END) AS existe;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Categoria_Insertar
    @nombre nvarchar(100), @descripcion nvarchar(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @insertadas TABLE (id_categoria int);
    INSERT dbo.Categoria(nombre,descripcion)
    OUTPUT INSERTED.id_categoria INTO @insertadas VALUES(@nombre,@descripcion);
    SELECT id_categoria FROM @insertadas;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Categoria_Actualizar
    @id int, @nombre nvarchar(100), @descripcion nvarchar(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Categoria SET nombre=@nombre,descripcion=@descripcion,
           actualizado_en=SYSUTCDATETIME()
     WHERE id_categoria=@id AND activo=1;
    SELECT CONVERT(int,@@ROWCOUNT) AS filasAfectadas;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Categoria_Desactivar
    @id int, @motivo nvarchar(300)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Categoria SET desactivado_en=SYSUTCDATETIME(),
           motivo_desactivacion=@motivo, actualizado_en=SYSUTCDATETIME()
     WHERE id_categoria=@id AND activo=1;
    SELECT CONVERT(int,@@ROWCOUNT) AS filasAfectadas;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Categoria_Reactivar @id int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Categoria SET desactivado_en=NULL,desactivado_por=NULL,
           motivo_desactivacion=NULL,actualizado_en=SYSUTCDATETIME()
     WHERE id_categoria=@id AND activo=0;
    SELECT CONVERT(int,@@ROWCOUNT) AS filasAfectadas;
END;
GO

/* CLIENTE */
CREATE OR ALTER PROCEDURE dbo.usp_Cliente_Listar @incluirInactivos bit = 0
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_cliente,nombre,telefono,correo,
           CONVERT(bit,CASE WHEN desactivado_en IS NULL THEN 1 ELSE 0 END) AS activo,
           desactivado_en,motivo_desactivacion,actualizado_en
    FROM dbo.Cliente
    WHERE @incluirInactivos=1 OR desactivado_en IS NULL
    ORDER BY nombre;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Cliente_Insertar
    @nombre nvarchar(150), @telefono nvarchar(30)=NULL, @correo nvarchar(150)=NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @insertados TABLE (id_cliente int);
    INSERT dbo.Cliente(nombre,telefono,correo)
    OUTPUT INSERTED.id_cliente INTO @insertados VALUES(@nombre,@telefono,@correo);
    SELECT id_cliente FROM @insertados;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Cliente_Actualizar
    @id int, @nombre nvarchar(150), @telefono nvarchar(30)=NULL, @correo nvarchar(150)=NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Cliente SET nombre=@nombre,telefono=@telefono,correo=@correo,
           actualizado_en=SYSUTCDATETIME()
     WHERE id_cliente=@id;
    SELECT CONVERT(int,@@ROWCOUNT) AS filasAfectadas;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Cliente_Desactivar
    @id int, @motivo nvarchar(250), @desactivadoPor int=NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Cliente SET desactivado_en=SYSUTCDATETIME(),
           desactivado_por=@desactivadoPor,motivo_desactivacion=@motivo,
           actualizado_en=SYSUTCDATETIME()
     WHERE id_cliente=@id AND desactivado_en IS NULL;
    SELECT CONVERT(int,@@ROWCOUNT) AS filasAfectadas;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Cliente_Reactivar @id int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Cliente SET desactivado_en=NULL,desactivado_por=NULL,
           motivo_desactivacion=NULL,actualizado_en=SYSUTCDATETIME()
     WHERE id_cliente=@id AND desactivado_en IS NOT NULL;
    SELECT CONVERT(int,@@ROWCOUNT) AS filasAfectadas;
END;
GO

/* PROVEEDOR */
CREATE OR ALTER PROCEDURE dbo.usp_Proveedor_Listar @incluirInactivos bit=0
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_proveedor,nombre_empresa,rtn,contacto,telefono,correo,direccion,
           activo,motivo_desactivacion
    FROM dbo.Proveedor WHERE activo=1 OR @incluirInactivos=1
    ORDER BY nombre_empresa;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Proveedor_ListarParaCombo
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_proveedor,nombre_empresa FROM dbo.Proveedor
    WHERE activo=1 ORDER BY nombre_empresa;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Proveedor_ExisteRtn
    @rtn varchar(30), @excluirId int=NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CONVERT(bit,CASE WHEN EXISTS
    (SELECT 1 FROM dbo.Proveedor WHERE rtn=@rtn
      AND (@excluirId IS NULL OR id_proveedor<>@excluirId))
    THEN 1 ELSE 0 END) AS existe;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Proveedor_Insertar
    @nombre nvarchar(150),@rtn varchar(30)=NULL,@contacto nvarchar(150)=NULL,
    @telefono nvarchar(30)=NULL,@correo nvarchar(254)=NULL,@direccion nvarchar(300)=NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @insertados TABLE (id_proveedor int);
    INSERT dbo.Proveedor(nombre_empresa,rtn,contacto,telefono,correo,direccion)
    OUTPUT INSERTED.id_proveedor INTO @insertados
    VALUES(@nombre,@rtn,@contacto,@telefono,@correo,@direccion);
    SELECT id_proveedor FROM @insertados;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Proveedor_Actualizar
    @id int,@nombre nvarchar(150),@rtn varchar(30)=NULL,@contacto nvarchar(150)=NULL,
    @telefono nvarchar(30)=NULL,@correo nvarchar(254)=NULL,@direccion nvarchar(300)=NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Proveedor SET nombre_empresa=@nombre,rtn=@rtn,contacto=@contacto,
           telefono=@telefono,correo=@correo,direccion=@direccion,
           actualizado_en=SYSUTCDATETIME()
     WHERE id_proveedor=@id AND activo=1;
    SELECT CONVERT(int,@@ROWCOUNT) AS filasAfectadas;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Proveedor_Desactivar @id int,@motivo nvarchar(300)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Proveedor SET desactivado_en=SYSUTCDATETIME(),
           motivo_desactivacion=@motivo,actualizado_en=SYSUTCDATETIME()
     WHERE id_proveedor=@id AND activo=1;
    SELECT CONVERT(int,@@ROWCOUNT) AS filasAfectadas;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Proveedor_Reactivar @id int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Proveedor SET desactivado_en=NULL,desactivado_por=NULL,
           motivo_desactivacion=NULL,actualizado_en=SYSUTCDATETIME()
     WHERE id_proveedor=@id AND activo=0;
    SELECT CONVERT(int,@@ROWCOUNT) AS filasAfectadas;
END;
GO

/* TIENDA */
CREATE OR ALTER PROCEDURE dbo.usp_Tienda_Listar @incluirInactivas bit=0
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_tienda,codigo,nombre,direccion,telefono,activo,motivo_desactivacion
    FROM dbo.Tienda WHERE activo=1 OR @incluirInactivas=1 ORDER BY nombre;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Tienda_ListarParaSeleccion @incluirInactivas bit=0
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_tienda,nombre AS Nombre,activo FROM dbo.Tienda
    WHERE activo=1 OR @incluirInactivas=1 ORDER BY nombre;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Tienda_Insertar
    @codigo varchar(20),@nombre nvarchar(100),@direccion nvarchar(300)=NULL,@telefono nvarchar(30)=NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @insertadas TABLE (id_tienda int);
    INSERT dbo.Tienda(codigo,nombre,direccion,telefono)
    OUTPUT INSERTED.id_tienda INTO @insertadas VALUES(@codigo,@nombre,@direccion,@telefono);
    SELECT id_tienda FROM @insertadas;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Tienda_Actualizar
    @id int,@codigo varchar(20),@nombre nvarchar(100),@direccion nvarchar(300)=NULL,@telefono nvarchar(30)=NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Tienda SET codigo=@codigo,nombre=@nombre,direccion=@direccion,
           telefono=@telefono,actualizado_en=SYSUTCDATETIME()
     WHERE id_tienda=@id AND activo=1;
    SELECT CONVERT(int,@@ROWCOUNT) AS filasAfectadas;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Tienda_Desactivar @id int,@motivo nvarchar(300)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Tienda SET desactivado_en=SYSUTCDATETIME(),
           motivo_desactivacion=@motivo,actualizado_en=SYSUTCDATETIME()
     WHERE id_tienda=@id AND activo=1;
    SELECT CONVERT(int,@@ROWCOUNT) AS filasAfectadas;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Tienda_Reactivar @id int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Tienda SET desactivado_en=NULL,desactivado_por=NULL,
           motivo_desactivacion=NULL,actualizado_en=SYSUTCDATETIME()
     WHERE id_tienda=@id AND activo=0;
    SELECT CONVERT(int,@@ROWCOUNT) AS filasAfectadas;
END;
GO
