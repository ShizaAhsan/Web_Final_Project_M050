using Web_Final_Project_sem_5.Interfaces;

namespace Web_Final_Project_sem_5.Repositories
{
    public class Repository<T> : IRepository<T> where T : class
    {
        protected readonly IDbExecutor _db;
        protected readonly string _tableName;

        public Repository(IConfiguration configuration, string tableName)
            : this(new DapperDbExecutor(configuration), tableName)
        {
        }

        public Repository(IDbExecutor dbExecutor, string tableName)
        {
            _db = dbExecutor;
            _tableName = tableName;
        }

        public virtual async Task<IEnumerable<T>> GetAllAsync()
        {
            return await _db.QueryAsync<T>($"SELECT * FROM {_tableName}");
        }

        public virtual async Task<T?> GetByIdAsync(int id)
        {
            // Assumes primary key follows format {Singular/Table}Id or id
            var idColumn = typeof(T).GetProperties().FirstOrDefault(p => p.Name.EndsWith("Id"))?.Name ?? "Id";
            return await _db.QueryFirstOrDefaultAsync<T>($"SELECT * FROM {_tableName} WHERE {idColumn} = @Id", new { Id = id });
        }

        public virtual async Task<int> AddAsync(T entity)
        {
            var properties = typeof(T).GetProperties()
                .Where(p => !p.Name.EndsWith("Id") && !p.Name.Contains("Name")) // Skip Id and virtual joined names
                .ToList();

            var columns = string.Join(", ", properties.Select(p => p.Name));
            var parameters = string.Join(", ", properties.Select(p => "@" + p.Name));

            var sql = $"INSERT INTO {_tableName} ({columns}) VALUES ({parameters})";
            return await _db.ExecuteAsync(sql, entity);
        }

        public virtual async Task<int> UpdateAsync(T entity)
        {
            var idProperty = typeof(T).GetProperties().FirstOrDefault(p => p.Name.EndsWith("Id"));
            if (idProperty == null) return 0;

            var properties = typeof(T).GetProperties()
                .Where(p => p.Name != idProperty.Name && !p.Name.Contains("Name"))
                .ToList();

            var setClause = string.Join(", ", properties.Select(p => $"{p.Name} = @{p.Name}"));
            var sql = $"UPDATE {_tableName} SET {setClause} WHERE {idProperty.Name} = @{idProperty.Name}";

            return await _db.ExecuteAsync(sql, entity);
        }

        public virtual async Task<int> DeleteAsync(int id)
        {
            var idColumn = typeof(T).GetProperties().FirstOrDefault(p => p.Name.EndsWith("Id"))?.Name ?? "Id";
            return await _db.ExecuteAsync($"DELETE FROM {_tableName} WHERE {idColumn} = @Id", new { Id = id });
        }
    }
}
