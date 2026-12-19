USE master;
GO
IF DB_ID(N'UP01Shoes') IS NULL CREATE DATABASE [UP01Shoes];
GO
USE [UP01Shoes];
GO
SET XACT_ABORT ON;
IF OBJECT_ID('dbo.Products') IS NOT NULL THROW 51000, N'База уже заполнена', 1;
BEGIN TRANSACTION;
CREATE TABLE Roles (Id int IDENTITY(1,1) PRIMARY KEY, Name nvarchar(300) NOT NULL UNIQUE);
INSERT INTO Roles VALUES
(N'Администратор'),
(N'Менеджер'),
(N'Авторизированный клиент');
CREATE TABLE Users (Id int IDENTITY(1,1) PRIMARY KEY, RoleId int NOT NULL REFERENCES Roles(Id), FullName nvarchar(150) NOT NULL, Login nvarchar(150) NOT NULL UNIQUE, Salt char(32) NOT NULL, Digest char(64) NOT NULL);
INSERT INTO Users VALUES
(1, N'Никифорова Весения Николаевна', N'94d5ous@gmail.com', N'0a06c09f5510f25bdc7896846ebeea65', N'b9f761beca2162a4dc921aab02e90e5f1eaee426861d8da7203f0c0d32531218'),
(1, N'Сазонов Руслан Германович', N'uth4iz@mail.com', N'b44cc846bf80eb93295425ac514c5077', N'814fe5eda8ece4407385719ee6f1a43e166a39c33434ee860f78142f7f18d8ce'),
(1, N'Одинцов Серафим Артёмович', N'yzls62@outlook.com', N'bb8b26c16fbbefab0fc5dc9cbe5b9cff', N'eff1e4f849c4d128a8622d2858e113a00dcaa8d2ae82484a7c95f7398b59b33b'),
(2, N'Степанов Михаил Артёмович', N'1diph5e@tutanota.com', N'8771419ece1bcf71879a4c6b0eddea03', N'73c7df533f2cafe67d4ebcea6f67e966c5a92b6bcaf0824bc2d625c7b31783ca'),
(2, N'Ворсин Петр Евгеньевич', N'tjde7c@yahoo.com', N'91824f1eee2447dbe2158344cb0343a7', N'7f36bd98646085efb37da7b88a410922b09755254c20ed65464fc4047d8f64ce'),
(2, N'Старикова Елена Павловна', N'wpmrc3do@tutanota.com', N'006977f54717b07b69829cfed4849057', N'209bc022601255ae05d4ae6cec41a31ecfdc1cace6ac4532d270ff85c7dd3f0d'),
(3, N'Михайлюк Анна Вячеславовна', N'5d4zbu@tutanota.com', N'27c98681f57b53298dafeb405a1b65ad', N'647957970a360bed3fd8d79e49510eb71fb7313690c50916f0dff1ede244487d'),
(3, N'Ситдикова Елена Анатольевна', N'ptec8ym@yahoo.com', N'fffaba1700808b63825dac1967c4dd78', N'f97d8762393be7057f940a8f39101bfdeace46f3630601c6417745ac968c9bb5'),
(3, N'Ворсин Петр Евгеньевич', N'1qz4kw@mail.com', N'1de98ec7acc5590f5b8e9f54adebaffe', N'a831083a45441ac318a5306a4726064dc25ba2abbf870f1f6d66a3d537def6db'),
(3, N'Старикова Елена Павловна', N'4np6se@mail.com', N'a6d56776836963bbb2c9d09c5c1dc05a', N'c180c77ef90758b9df63c0dccd6371b3ac1d0e7587ef375d0240260e05ca3cee');
CREATE TABLE Points (Id int IDENTITY(1,1) PRIMARY KEY, Name nvarchar(300) NOT NULL UNIQUE);
INSERT INTO Points VALUES
(N'420151, г. Лесной, ул. Вишневая, 32'),
(N'125061, г. Лесной, ул. Подгорная, 8'),
(N'630370, г. Лесной, ул. Шоссейная, 24'),
(N'400562, г. Лесной, ул. Зеленая, 32'),
(N'614510, г. Лесной, ул. Маяковского, 47'),
(N'410542, г. Лесной, ул. Светлая, 46'),
(N'620839, г. Лесной, ул. Цветочная, 8'),
(N'443890, г. Лесной, ул. Коммунистическая, 1'),
(N'603379, г. Лесной, ул. Спортивная, 46'),
(N'603721, г. Лесной, ул. Гоголя, 41'),
(N'410172, г. Лесной, ул. Северная, 13'),
(N'614611, г. Лесной, ул. Молодежная, 50'),
(N'454311, г.Лесной, ул. Новая, 19'),
(N'660007, г.Лесной, ул. Октябрьская, 19'),
(N'603036, г. Лесной, ул. Садовая, 4'),
(N'394060, г.Лесной, ул. Фрунзе, 43'),
(N'410661, г. Лесной, ул. Школьная, 50'),
(N'625590, г. Лесной, ул. Коммунистическая, 20'),
(N'625683, г. Лесной, ул. 8 Марта'),
(N'450983, г.Лесной, ул. Комсомольская, 26'),
(N'394782, г. Лесной, ул. Чехова, 3'),
(N'603002, г. Лесной, ул. Дзержинского, 28'),
(N'450558, г. Лесной, ул. Набережная, 30'),
(N'344288, г. Лесной, ул. Чехова, 1'),
(N'614164, г.Лесной,  ул. Степная, 30'),
(N'394242, г. Лесной, ул. Коммунистическая, 43'),
(N'660540, г. Лесной, ул. Солнечная, 25'),
(N'125837, г. Лесной, ул. Шоссейная, 40'),
(N'125703, г. Лесной, ул. Партизанская, 49'),
(N'625283, г. Лесной, ул. Победы, 46'),
(N'614753, г. Лесной, ул. Полевая, 35'),
(N'426030, г. Лесной, ул. Маяковского, 44'),
(N'450375, г. Лесной ул. Клубная, 44'),
(N'625560, г. Лесной, ул. Некрасова, 12'),
(N'630201, г. Лесной, ул. Комсомольская, 17'),
(N'190949, г. Лесной, ул. Мичурина, 26');
CREATE TABLE Makers (Id int IDENTITY(1,1) PRIMARY KEY, Name nvarchar(300) NOT NULL UNIQUE);
INSERT INTO Makers VALUES
(N'Kari'),
(N'Marco Tozzi'),
(N'Рос'),
(N'Rieker'),
(N'Alessio Nesca'),
(N'CROSBY');
CREATE TABLE Suppliers (Id int IDENTITY(1,1) PRIMARY KEY, Name nvarchar(300) NOT NULL UNIQUE);
INSERT INTO Suppliers VALUES
(N'Kari'),
(N'Обувь для вас');
CREATE TABLE Categories (Id int IDENTITY(1,1) PRIMARY KEY, Name nvarchar(300) NOT NULL UNIQUE);
INSERT INTO Categories VALUES
(N'Женская обувь'),
(N'Мужская обувь');
CREATE TABLE Products (Id int IDENTITY(1,1) PRIMARY KEY, Sku nvarchar(40) NOT NULL UNIQUE, Name nvarchar(500) NOT NULL,
 Unit nvarchar(30) NOT NULL, Price decimal(12,2) NOT NULL CHECK(Price>=0),
 SupplierId int NOT NULL REFERENCES Suppliers(Id), MakerId int NOT NULL REFERENCES Makers(Id),
 CategoryId int NOT NULL REFERENCES Categories(Id), Discount int NOT NULL CHECK(Discount BETWEEN 0 AND 100),
 SizeRange nvarchar(32) NOT NULL, Description nvarchar(max) NOT NULL, Photo nvarchar(255));
INSERT INTO Products VALUES
(N'А112Т4', N'Ботинки', N'шт.', 4990, 1, 1, 1, 3, N'36-41', N'Женские Ботинки демисезонные kari', N'1.png'),
(N'F635R4', N'Ботинки', N'шт.', 3244, 2, 2, 1, 2, N'36-41', N'Ботинки Marco Tozzi женские демисезонные, размер 39, цвет бежевый', N'2.png'),
(N'H782T5', N'Туфли', N'шт.', 4499, 1, 1, 2, 4, N'40-45', N'Туфли kari мужские классика MYZ21AW-450A, размер 43, цвет: черный', N'3.png'),
(N'G783F5', N'Ботинки', N'шт.', 5900, 1, 3, 2, 2, N'40-45', N'Мужские ботинки Рос-Обувь кожаные с натуральным мехом', N'4.png'),
(N'J384T6', N'Ботинки', N'шт.', 3800, 2, 4, 2, 2, N'40-45', N'B3430/14 Полуботинки мужские Rieker', N'5.png'),
(N'D572U8', N'Кроссовки', N'шт.', 4100, 2, 3, 2, 3, N'40-45', N'129615-4 Кроссовки мужские', N'6.png'),
(N'F572H7', N'Туфли', N'шт.', 2700, 1, 2, 1, 2, N'36-41', N'Туфли Marco Tozzi женские летние, размер 39, цвет черный', N'7.png'),
(N'D329H3', N'Полуботинки', N'шт.', 1890, 2, 5, 1, 4, N'36-41', N'Полуботинки Alessio Nesca женские 3-30797-47, размер 37, цвет: бордовый', N'8.png'),
(N'B320R5', N'Туфли', N'шт.', 4300, 1, 4, 1, 2, N'36-41', N'Туфли Rieker женские демисезонные, размер 41, цвет коричневый', N'9.jpg'),
(N'G432E4', N'Туфли', N'шт.', 2800, 1, 1, 1, 3, N'36-41', N'Туфли kari женские TR-YR-413017, размер 37, цвет: черный', N'10.jpg'),
(N'S213E3', N'Полуботинки', N'шт.', 2156, 2, 6, 2, 3, N'40-45', N'407700/01-01 Полуботинки мужские CROSBY', NULL),
(N'E482R4', N'Полуботинки', N'шт.', 1800, 1, 1, 1, 2, N'36-41', N'Полуботинки kari женские MYZ20S-149, размер 41, цвет: черный', NULL),
(N'S634B5', N'Кеды', N'шт.', 5500, 2, 6, 2, 3, N'40-45', N'Кеды Caprice мужские демисезонные, размер 42, цвет черный', NULL),
(N'K345R4', N'Полуботинки', N'шт.', 2100, 2, 6, 2, 2, N'40-45', N'407700/01-02 Полуботинки мужские CROSBY', NULL),
(N'O754F4', N'Туфли', N'шт.', 5400, 2, 4, 1, 4, N'36-41', N'Туфли женские демисезонные Rieker артикул 55073-68/37', NULL),
(N'G531F4', N'Ботинки', N'шт.', 6600, 1, 1, 1, 12, N'36-41', N'Ботинки женские зимние ROMER арт. 893167-01 Черный', NULL),
(N'J542F5', N'Тапочки', N'шт.', 500, 1, 1, 2, 13, N'40-45', N'Тапочки мужские Арт.70701-55-67син р.41', NULL),
(N'B431R5', N'Ботинки', N'шт.', 2700, 2, 4, 2, 2, N'40-45', N'Мужские кожаные ботинки/мужские ботинки', NULL),
(N'P764G4', N'Туфли', N'шт.', 6800, 1, 6, 1, 15, N'36-41', N'Туфли женские, ARGO, размер 38', N'11.png'),
(N'C436G5', N'Ботинки', N'шт.', 10200, 1, 5, 1, 15, N'36-41', N'Ботинки женские, ARGO, размер 40', NULL),
(N'F427R5', N'Ботинки', N'шт.', 11800, 2, 4, 1, 15, N'36-41', N'Ботинки на молнии с декоративной пряжкой FRAU', NULL),
(N'N457T5', N'Полуботинки', N'шт.', 4600, 1, 6, 1, 3, N'36-41', N'Полуботинки Ботинки черные зимние, мех', NULL),
(N'D364R4', N'Туфли', N'шт.', 12400, 1, 1, 1, 16, N'36-41', N'Туфли Luiza Belly женские Kate-lazo черные из натуральной замши', NULL),
(N'S326R5', N'Тапочки', N'шт.', 9900, 2, 6, 2, 17, N'40-45', N'Мужские кожаные тапочки "Профиль С.Дали"', NULL),
(N'L754R4', N'Полуботинки', N'шт.', 1700, 1, 1, 1, 2, N'36-41', N'Полуботинки kari женские WB2020SS-26, размер 38, цвет: черный', NULL),
(N'M542T5', N'Кроссовки', N'шт.', 2800, 2, 4, 2, 18, N'40-45', N'Кроссовки мужские TOFA', NULL),
(N'D268G5', N'Туфли', N'шт.', 4399, 2, 4, 1, 3, N'36-41', N'Туфли Rieker женские демисезонные, размер 36, цвет коричневый', NULL),
(N'T324F5', N'Сапоги', N'шт.', 4699, 1, 6, 1, 2, N'36-41', N'Сапоги замша Цвет: синий', N'12.png'),
(N'K358H6', N'Тапочки', N'шт.', 599, 1, 4, 2, 20, N'40-45', N'Тапочки мужские син р.41', NULL),
(N'H535R5', N'Ботинки', N'шт.', 2300, 2, 4, 1, 2, N'36-41', N'Женские Ботинки демисезонные', NULL);
CREATE TABLE Sizes (ProductId int REFERENCES Products(Id) ON DELETE CASCADE, ShoeSize int CHECK(ShoeSize BETWEEN 1 AND 99), Stock int NOT NULL CHECK(Stock>=0), PRIMARY KEY(ProductId,ShoeSize));
INSERT INTO Sizes VALUES
(1, 37, 2),
(1, 38, 4),
(2, 38, 5),
(2, 39, 8),
(3, 42, 2),
(3, 43, 3),
(4, 41, 3),
(4, 42, 5),
(5, 42, 6),
(5, 43, 10),
(6, 41, 2),
(6, 44, 4),
(7, 38, 6),
(7, 39, 8),
(8, 37, 4),
(9, 40, 2),
(9, 41, 4),
(10, 37, 10),
(10, 38, 5),
(11, 41, 3),
(11, 42, 3),
(12, 40, 6),
(12, 41, 8),
(13, 42, 0),
(14, 43, 3),
(15, 37, 9),
(15, 38, 9),
(16, 38, 4),
(16, 39, 5),
(17, 41, 0),
(18, 42, 5),
(19, 38, 10),
(19, 39, 5),
(20, 39, 4),
(20, 40, 5),
(21, 37, 5),
(21, 38, 6),
(22, 38, 6),
(22, 39, 7),
(23, 37, 5),
(24, 42, 7),
(24, 43, 8),
(25, 38, 7),
(26, 42, 3),
(27, 36, 6),
(27, 37, 6),
(28, 38, 5),
(29, 41, 2),
(30, 37, 3),
(30, 38, 4);
CREATE TABLE Statuses (Id int IDENTITY(1,1) PRIMARY KEY, Name nvarchar(300) NOT NULL UNIQUE);
INSERT INTO Statuses VALUES
(N'Новый'),
(N'В обработке'),
(N'Готов к выдаче'),
(N'Завершен');
CREATE TABLE Orders (Id int IDENTITY(1,1) PRIMARY KEY, UserId int NOT NULL REFERENCES Users(Id), PointId int NOT NULL REFERENCES Points(Id),
 Placed date NOT NULL, Delivery date NOT NULL, Code int NOT NULL, StatusId int NOT NULL REFERENCES Statuses(Id), CHECK(Delivery>=Placed));
INSERT INTO Orders VALUES
(4, 1, N'20250227', N'20250420', 901, 4),
(1, 11, N'20220928', N'20250421', 902, 4),
(2, 2, N'20250321', N'20250422', 903, 4),
(3, 11, N'20250220', N'20250423', 904, 4),
(4, 2, N'20250317', N'20250424', 905, 4),
(1, 15, N'20250301', N'20250425', 906, 4),
(2, 3, N'20250228', N'20250426', 907, 4),
(3, 19, N'20250331', N'20250427', 908, 1),
(4, 5, N'20250402', N'20250428', 909, 1),
(4, 19, N'20250403', N'20250429', 910, 1);
CREATE TABLE Items (OrderId int NOT NULL REFERENCES Orders(Id) ON DELETE CASCADE,
 ProductId int NOT NULL REFERENCES Products(Id), Quantity int NOT NULL CHECK(Quantity>0),
 PRIMARY KEY(OrderId,ProductId));
INSERT INTO Items VALUES
(1, 1, 2),
(1, 2, 2),
(2, 3, 1),
(2, 4, 1),
(3, 5, 10),
(3, 6, 10),
(4, 7, 5),
(4, 8, 4),
(5, 1, 2),
(5, 2, 2),
(6, 3, 1),
(6, 4, 1),
(7, 5, 10),
(7, 6, 10),
(8, 7, 5),
(8, 8, 4),
(9, 9, 5),
(9, 10, 1),
(10, 11, 5),
(10, 12, 5);
COMMIT;
