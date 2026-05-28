-- ER schema SQL script for ShoeStoreApp (MS SQL / T-SQL)
-- Создает таблицы и связи на основе моделей в Models.cs

-- Удалить предыдущие таблицы (по порядку зависимостей)
IF OBJECT_ID('dbo.OrderItems', 'U') IS NOT NULL DROP TABLE dbo.OrderItems;
IF OBJECT_ID('dbo.Orders', 'U') IS NOT NULL DROP_TABLE dbo.Orders;
IF OBJECT_ID('dbo.Products', 'U') IS NOT NULL DROP TABLE dbo.Products;
IF OBJECT_ID('dbo.PickupPoints', 'U') IS NOT NULL DROP TABLE dbo.PickupPoints;
IF OBJECT_ID('dbo.AppUsers', 'U') IS NOT NULL DROP TABLE dbo.AppUsers;

-- Таблица товаров
CREATE TABLE dbo.Products (
	Article       NVARCHAR(64)  NOT NULL PRIMARY KEY,
	Name          NVARCHAR(250) NOT NULL,
	Unit          NVARCHAR(50)  NULL,
	Price         DECIMAL(10,2) NULL,
	Supplier      NVARCHAR(200) NULL,
	Manufacturer  NVARCHAR(200) NULL,
	Category      NVARCHAR(150) NULL,
	Discount      DECIMAL(5,2)  NULL,
	Stock         INT           NULL,
	Description   NVARCHAR(MAX) NULL,
	Photo         NVARCHAR(260) NULL
);

-- Таблица пользователей (по модели AppUser)
CREATE TABLE dbo.AppUsers (
	Login     NVARCHAR(128) NOT NULL PRIMARY KEY,
	Password  NVARCHAR(128) NULL,
	FullName  NVARCHAR(200) NULL,
	Role      NVARCHAR(100) NULL
);

-- Таблица пунктов выдачи
CREATE TABLE dbo.PickupPoints (
	Id      INT          NOT NULL PRIMARY KEY,
	Address NVARCHAR(500) NULL
);

-- Таблица заказов
CREATE TABLE dbo.Orders (
	Number         INT          NOT NULL PRIMARY KEY,
	OrderDate      DATETIME     NULL,
	DeliveryDate   DATETIME     NULL,
	PickupPointId  INT          NULL,
	ClientName     NVARCHAR(200) NULL, -- в модели хранится только строка
	ReceiptCode    NVARCHAR(100) NULL,
	Status         NVARCHAR(100) NULL,
	CONSTRAINT FK_Orders_PickupPoints FOREIGN KEY (PickupPointId) REFERENCES dbo.PickupPoints(Id)
);

CREATE INDEX IX_Orders_ReceiptCode ON dbo.Orders(ReceiptCode);

-- Таблица позиций заказа
CREATE TABLE dbo.OrderItems (
	OrderNumber     INT           NOT NULL,
	ProductArticle  NVARCHAR(64)  NOT NULL,
	Quantity        INT           NOT NULL,
	CONSTRAINT PK_OrderItems PRIMARY KEY (OrderNumber, ProductArticle),
	CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (OrderNumber) REFERENCES dbo.Orders(Number) ON DELETE CASCADE,
	CONSTRAINT FK_OrderItems_Products FOREIGN KEY (ProductArticle) REFERENCES dbo.Products(Article)
);

CREATE INDEX IX_OrderItems_ProductArticle ON dbo.OrderItems(ProductArticle);

-- Примечание: для SQLite или других СУБД могут потребоваться небольшие изменения в синтаксисе и типах данных.
