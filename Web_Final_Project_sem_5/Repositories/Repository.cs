using Dapper;
using Microsoft.Data.SqlClient;
using Web_Final_Project_sem_5.Interfaces;

namespace Web_Final_Project_sem_5.Repositories
{
    public class Repository<T> : IRepository<T> where T : class
    {
        protected readonly string _connectionString;
        protected readonly string _tableName;

        public Repository(IConfiguration configuration, string tableName)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")!;
            _tableName = tableName;
        }

        protected SqlConnection CreateConnection() => new SqlConnection(_connectionString);

        public virtual async Task<IEnumerable<T>> GetAllAsync()
        {
            using var connection = CreateConnection();
            return await connection.QueryAsync<T>($"SELECT * FROM {_tableName}");
        }

        public virtual async Task<T?> GetByIdAsync(int id)
        {
            using var connection = CreateConnection();
            // Assumes primary key follows format {Singular/Table}Id or id
            var idColumn = typeof(T).GetProperties().FirstOrDefault(p => p.Name.EndsWith("Id"))?.Name ?? "Id";
            return await connection.QueryFirstOrDefaultAsync<T>($"SELECT * FROM {_tableName} WHERE {idColumn} = @Id", new { Id = id });
        }

        public virtual async Task<int> AddAsync(T entity)
        {
            using var connection = CreateConnection();
            var properties = typeof(T).GetProperties()
                .Where(p => !p.Name.EndsWith("Id") && !p.Name.Contains("Name")) // Skip Id and virtual joined names
                .ToList();

            var columns = string.Join(", ", properties.Select(p => p.Name));
            var parameters = string.Join(", ", properties.Select(p => "@" + p.Name));

            var sql = $"INSERT INTO {_tableName} ({columns}) VALUES ({parameters})";
            return await connection.ExecuteAsync(sql, entity);
        }

        public virtual async Task<int> UpdateAsync(T entity)
        {
            using var connection = CreateConnection();
            var idProperty = typeof(T).GetProperties().FirstOrDefault(p => p.Name.EndsWith("Id"));
            if (idProperty == null) return 0;

            var properties = typeof(T).GetProperties()
                .Where(p => p.Name != idProperty.Name && !p.Name.Contains("Name"))
                .ToList();

            var setClause = string.Join(", ", properties.Select(p => $"{p.Name} = @{p.Name}"));
            var sql = $"UPDATE {_tableName} SET {setClause} WHERE {idProperty.Name} = @{idProperty.Name}";

            return await connection.ExecuteAsync(sql, entity);
        }

        public virtual async Task<int> DeleteAsync(int id)
        {
            using var connection = CreateConnection();
            var idColumn = typeof(T).GetProperties().FirstOrDefault(p => p.Name.EndsWith("Id"))?.Name ?? "Id";
            return await connection.ExecuteAsync($"DELETE FROM {_tableName} WHERE {idColumn} = @Id", new { Id = id });
        }
    }
}
