BEGIN TRANSACTION;
ALTER TABLE [Orders] DROP CONSTRAINT [FK_Order_Restaurants_RestaurantId];

ALTER TABLE [OrderItems] DROP CONSTRAINT [FK_OrderItem_MenuItems_MenuItemId];

ALTER TABLE [OrderItems] DROP CONSTRAINT [FK_OrderItem_Order_OrderId];

ALTER TABLE [Orders] DROP CONSTRAINT [PK_Order];

ALTER TABLE [OrderItems] DROP CONSTRAINT [PK_OrderItem];

DROP INDEX [IX_Order_RestaurantId] ON [Orders];

EXEC sp_rename N'[OrderItems].[IX_OrderItem_OrderId]', N'IX_OrderItems_OrderId', 'INDEX';

EXEC sp_rename N'[OrderItems].[IX_OrderItem_MenuItemId]', N'IX_OrderItems_MenuItemId', 'INDEX';

DECLARE @var nvarchar(max);
SELECT @var = QUOTENAME(OBJECT_NAME([c].[default_object_id]))
FROM [sys].[columns] [c]
WHERE [c].[object_id] = OBJECT_ID(N'[Orders]') AND [c].[name] = N'CustomerId';
IF @var IS NOT NULL EXEC(N'ALTER TABLE [Orders] DROP CONSTRAINT ' + @var + ';');
ALTER TABLE [Orders] ALTER COLUMN [CustomerId] nvarchar(450) NOT NULL;

ALTER TABLE [Orders] ADD CONSTRAINT [PK_Orders] PRIMARY KEY ([Id]);

ALTER TABLE [OrderItems] ADD CONSTRAINT [PK_OrderItems] PRIMARY KEY ([Id]);

CREATE INDEX [IX_Orders_CustomerId_CreatedAtUtc] ON [Orders] ([CustomerId], [CreatedAtUtc]);

CREATE INDEX [IX_Orders_RestaurantId_Status] ON [Orders] ([RestaurantId], [Status]);

ALTER TABLE [OrderItems] ADD CONSTRAINT [FK_OrderItems_MenuItems_MenuItemId] FOREIGN KEY ([MenuItemId]) REFERENCES [MenuItems] ([Id]) ON DELETE SET NULL;

ALTER TABLE [OrderItems] ADD CONSTRAINT [FK_OrderItems_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id]) ON DELETE CASCADE;

ALTER TABLE [Orders] ADD CONSTRAINT [FK_Orders_AspNetUsers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;

ALTER TABLE [Orders] ADD CONSTRAINT [FK_Orders_Restaurants_RestaurantId] FOREIGN KEY ([RestaurantId]) REFERENCES [Restaurants] ([Id]) ON DELETE NO ACTION;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261224043520_ReconcileOrderSchema', N'11.0.1');

COMMIT;
GO

