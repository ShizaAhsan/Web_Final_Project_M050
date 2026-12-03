using Dapper;
using Microsoft.Data.SqlClient;

namespace Web_Final_Project_sem_5.Data
{
    public static class DbInitializer
    {
        public static async Task InitializeDatabaseAsync(IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")!;
            using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            var sql = @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Farms')
                BEGIN
                    CREATE TABLE Farms (
                        FarmId INT IDENTITY(1,1) PRIMARY KEY,
                        FarmerId NVARCHAR(450) NOT NULL,
                        FarmName NVARCHAR(150) NOT NULL,
                        Location NVARCHAR(200) NOT NULL,
                        LandArea DECIMAL(18,2) NOT NULL,
                        AreaUnit NVARCHAR(50) NOT NULL DEFAULT 'Acres',
                        Description NVARCHAR(MAX) NULL,
                        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
                        IsActive BIT NOT NULL DEFAULT 1
                    );
                    CREATE INDEX IX_Farms_FarmerId ON Farms(FarmerId);
                END;

                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'CropTypes')
                BEGIN
                    CREATE TABLE CropTypes (
                        CropTypeId INT IDENTITY(1,1) PRIMARY KEY,
                        CropName NVARCHAR(100) NOT NULL,
                        Description NVARCHAR(MAX) NULL
                    );
                    INSERT INTO CropTypes (CropName, Description) VALUES
                        ('Wheat', 'Rabi staple cereal grain'),
                        ('Rice', 'Kharif high water requirement grain'),
                        ('Cotton', 'Cash crop fiber producing'),
                        ('Sugarcane', 'High yield sugar crop'),
                        ('Maize', 'Versatile cereal and fodder crop'),
                        ('Potato', 'Tubers winter vegetable crop'),
                        ('Tomato', 'High value vegetable crop'),
                        ('Mango', 'Seasonal orchard fruit crop');
                END;

                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Crops')
                BEGIN
                    CREATE TABLE Crops (
                        CropId INT IDENTITY(1,1) PRIMARY KEY,
                        FarmId INT NOT NULL,
                        CropTypeId INT NOT NULL,
                        SowingDate DATETIME2 NOT NULL,
                        ExpectedHarvestDate DATETIME2 NOT NULL,
                        ActualHarvestDate DATETIME2 NULL,
                        Status NVARCHAR(50) NOT NULL DEFAULT 'Planned',
                        Notes NVARCHAR(MAX) NULL,
                        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
                        CONSTRAINT FK_Crops_Farms FOREIGN KEY (FarmId) REFERENCES Farms(FarmId) ON DELETE CASCADE,
                        CONSTRAINT FK_Crops_CropTypes FOREIGN KEY (CropTypeId) REFERENCES CropTypes(CropTypeId)
                    );
                    CREATE INDEX IX_Crops_FarmId ON Crops(FarmId);
                END;

                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Harvests')
                BEGIN
                    CREATE TABLE Harvests (
                        HarvestId INT IDENTITY(1,1) PRIMARY KEY,
                        CropId INT NOT NULL,
                        FarmerId NVARCHAR(450) NOT NULL,
                        HarvestDate DATETIME2 NOT NULL,
                        Quantity DECIMAL(18,2) NOT NULL,
                        Unit NVARCHAR(50) NOT NULL DEFAULT 'Kg',
                        QualityGrade NVARCHAR(50) NOT NULL DEFAULT 'Standard',
                        Notes NVARCHAR(MAX) NULL,
                        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
                        CONSTRAINT FK_Harvests_Crops FOREIGN KEY (CropId) REFERENCES Crops(CropId) ON DELETE CASCADE
                    );
                    CREATE INDEX IX_Harvests_FarmerId ON Harvests(FarmerId);
                END;

                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Transactions')
                BEGIN
                    CREATE TABLE Transactions (
                        TransactionId INT IDENTITY(1,1) PRIMARY KEY,
                        FarmerId NVARCHAR(450) NOT NULL,
                        FarmId INT NULL,
                        CropId INT NULL,
                        Type NVARCHAR(20) NOT NULL DEFAULT 'Expense',
                        Category NVARCHAR(100) NOT NULL,
                        Amount DECIMAL(18,2) NOT NULL,
                        TransactionDate DATETIME2 NOT NULL DEFAULT GETDATE(),
                        Description NVARCHAR(MAX) NULL,
                        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
                    );
                    CREATE INDEX IX_Transactions_FarmerId ON Transactions(FarmerId);
                END;

                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Notifications')
                BEGIN
                    CREATE TABLE Notifications (
                        NotificationId INT IDENTITY(1,1) PRIMARY KEY,
                        UserId NVARCHAR(450) NULL,
                        Role NVARCHAR(50) NULL,
                        Title NVARCHAR(200) NOT NULL,
                        Message NVARCHAR(MAX) NOT NULL,
                        IsRead BIT NOT NULL DEFAULT 0,
                        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
                    );
                    CREATE INDEX IX_Notifications_UserId ON Notifications(UserId);
                END;
            ";

            await connection.ExecuteAsync(sql);
        }
    }
}
