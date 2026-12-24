ALTER TABLE cad_usuarios
    ADD COLUMN idEmpresa SMALLINT UNSIGNED NULL AFTER idCorrentista,
    ADD INDEX IX_cad_usuarios_idEmpresa (idEmpresa);

-- Assign each existing user to a valid cad_empresas.idEmpresa before deploying the new login.
-- Do not copy idCorrentista into idEmpresa: the columns reference different tables.
