-- =====================================================================
-- Desarrollo de Interfaces - Catálogo de videojuegos
-- Práctica 3: acceso a BBDD MySQL (tabla Usuarios)
-- Práctica 4: interfaz natural y componentes (tabla Juegos para el catálogo y el carrito)
-- Script de creación de la base de datos, las tablas y los datos de prueba
-- Ejecutar conectado como root
-- =====================================================================

DROP DATABASE IF EXISTS catalogo_videojuegos;
CREATE DATABASE catalogo_videojuegos
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_spanish_ci;

USE catalogo_videojuegos;

-- ---------------------------------------------------------------------
-- Tabla Usuarios (Práctica 3): el nombre de usuario no admite duplicados
-- ---------------------------------------------------------------------
CREATE TABLE Usuarios (
    id             INT          NOT NULL AUTO_INCREMENT,
    nombre_usuario VARCHAR(50)  NOT NULL,
    password       VARCHAR(100) COLLATE utf8mb4_0900_bin NOT NULL,  -- comparación exacta: distingue mayúsculas y espacios finales
    PRIMARY KEY (id),
    CONSTRAINT uq_usuarios_nombre UNIQUE (nombre_usuario)
);

INSERT INTO Usuarios (nombre_usuario, password) VALUES
    ('admin', '1234'),
    ('dam',   '2026');

-- ---------------------------------------------------------------------
-- Tabla Juegos (Práctica 4): la Home crea una TarjetaJuego por cada fila
-- caratula = nombre del archivo de imagen en la carpeta Assets del proyecto
--            (si es NULL, la TarjetaJuego dibuja una carátula por defecto)
-- ---------------------------------------------------------------------
CREATE TABLE Juegos (
    id         INT           NOT NULL AUTO_INCREMENT,
    titulo     VARCHAR(100)  NOT NULL,
    plataforma VARCHAR(40)   NOT NULL,
    precio     DECIMAL(6,2)  NOT NULL,
    caratula   VARCHAR(100)  NULL,
    PRIMARY KEY (id),
    CONSTRAINT uq_juegos_titulo UNIQUE (titulo),
    CONSTRAINT ck_juegos_precio CHECK (precio >= 0)
);

-- Juegos de prueba (al menos 6)
INSERT INTO Juegos (titulo, plataforma, precio, caratula) VALUES
    ('Hollow Knight: Silksong', 'Nintendo Switch', 19.99, 'silksong.png'),
    ('Valorant',                'PC',               9.99, 'valorant.png'),
    ('Rocket League',           'Nintendo Switch', 14.99, 'rocket_league.png'),
    ('Elden Ring',              'PS5',             59.99, 'elden_ring.png'),
    ('Minecraft',               'PC',              29.99, 'minecraft.png'),
    ('Mario Kart 8 Deluxe',     'Nintendo Switch', 49.99, 'mario_kart.png');

-- ---------------------------------------------------------------------
-- Usuarios de MySQL (no se usa root desde C#)
-- ---------------------------------------------------------------------
-- La aplicación: login/alta de usuarios y lectura del catálogo
DROP USER IF EXISTS 'catalogo_app'@'localhost';
CREATE USER 'catalogo_app'@'localhost' IDENTIFIED BY 'CatalogoApp2026!';
GRANT SELECT, INSERT ON catalogo_videojuegos.Usuarios TO 'catalogo_app'@'localhost';
GRANT SELECT         ON catalogo_videojuegos.Juegos   TO 'catalogo_app'@'localhost';

-- Administración del catálogo: alta/edición/baja de juegos
-- (se usa en el TC 05 y en la futura ventana de administración)
DROP USER IF EXISTS 'catalogo_admin'@'localhost';
CREATE USER 'catalogo_admin'@'localhost' IDENTIFIED BY 'CatalogoAdmin2026!';
GRANT SELECT, INSERT, UPDATE, DELETE ON catalogo_videojuegos.Juegos TO 'catalogo_admin'@'localhost';

FLUSH PRIVILEGES;

-- Comprobación
SELECT * FROM Usuarios;
SELECT * FROM Juegos;
