using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
// using Microsoft.Data.SqlClient;
using MySqlConnector; // Đổi từ Microsoft.Data.SqlClient sang MySqlConnector
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SLib23T1080001.DataLayer.SQLServer
{
    public class DbHelper
    {
        private readonly string _connectionString;

        public DbHelper(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")!;
        }

        // public SqlConnection GetConnection() => new SqlConnection(_connectionString);
        public MySqlConnection GetConnection() => new MySqlConnection(_connectionString); // Đổi trả về MySqlConnection
    }
}   