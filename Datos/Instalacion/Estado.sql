SELECT
    (SELECT COUNT(*) FROM sys.objects WHERE is_ms_shipped=0),
    OBJECT_ID(N'dbo.Usuario',N'U'),
    OBJECT_ID(N'dbo.InventarioTienda',N'U'),
    OBJECT_ID(N'dbo.Auditoria',N'U'),
    (SELECT COUNT(*) FROM sys.triggers WHERE name IN
        (N'trg_MovimientoInventario_aplicar',N'trg_Venta_contabilizar',N'trg_Usuario_seguridad',
         N'trg_Auditoria_inmutable',N'trg_DetalleApartado_reservas')),
    CASE WHEN EXISTS(SELECT 1 FROM sys.triggers
        WHERE parent_id=OBJECT_ID(N'dbo.Usuario') AND name=N'trg_Bitacora_Usuario') THEN 1 ELSE 0 END,
    CASE WHEN OBJECT_ID(N'dbo.PasskeyUsuario',N'U') IS NOT NULL
        AND EXISTS(SELECT 1 FROM sys.triggers
            WHERE parent_id=OBJECT_ID(N'dbo.PasskeyUsuario') AND name=N'trg_Bitacora_PasskeyUsuario')
        AND OBJECT_DEFINITION(OBJECT_ID(N'dbo.trg_Bitacora_PasskeyUsuario',N'TR')) LIKE N'%Se registró un passkey%'
        AND EXISTS(SELECT 1 FROM sys.key_constraints
            WHERE parent_object_id=OBJECT_ID(N'dbo.PasskeyUsuario') AND name=N'PK_PasskeyUsuario' AND type=N'PK')
        AND NOT EXISTS(SELECT 1 FROM sys.indexes
            WHERE object_id=OBJECT_ID(N'dbo.PasskeyUsuario') AND name=N'PK_PasskeyUsuario' AND type=1)
        AND NOT EXISTS(SELECT 1 FROM sys.indexes
            WHERE object_id=OBJECT_ID(N'dbo.PasskeyUsuario') AND name=N'UX_PasskeyUsuario_user_handle')
        THEN 1 ELSE 0 END;
