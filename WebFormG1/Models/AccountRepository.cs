using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace WebFormG1.Models
{
    public class AccountRepository
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["AccountDemo"].ConnectionString;

        public int? FindLoginId(string username, string password)
        {
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand("SELECT LoginId FROM dbo.Login WHERE Username = @Username AND Password = @Password", connection))
            {
                command.Parameters.AddWithValue("@Username", username);
                command.Parameters.AddWithValue("@Password", password);
                connection.Open();

                var result = command.ExecuteScalar();
                return result == null ? (int?)null : Convert.ToInt32(result);
            }
        }

        public int CreateLogin(SignUpModel model)
        {
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(@"
                INSERT INTO dbo.Login (Username, Password)
                VALUES (@Username, @Password);
                SELECT CAST(SCOPE_IDENTITY() AS INT);", connection))
            {
                command.Parameters.AddWithValue("@Username", model.Username);
                command.Parameters.AddWithValue("@Password", model.Password);
                connection.Open();
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        public RegisterModel GetRegistration(int loginId, string username)
        {
            var model = new RegisterModel { Username = username };

            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(@"
                SELECT FirstName, MiddleName, LastName, Birthday, Address, Barangay, Municipality
                FROM dbo.Registration
                WHERE LoginId = @LoginId", connection))
            {
                command.Parameters.AddWithValue("@LoginId", loginId);
                connection.Open();

                using (var reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        model.FirstName = reader["FirstName"].ToString();
                        model.MiddleName = reader["MiddleName"] == DBNull.Value ? null : reader["MiddleName"].ToString();
                        model.LastName = reader["LastName"].ToString();
                        model.Birthday = Convert.ToDateTime(reader["Birthday"]);
                        model.Address = reader["Address"].ToString();
                        model.Barangay = reader["Barangay"].ToString();
                        model.Municipality = reader["Municipality"].ToString();
                    }
                }
            }

            return model;
        }

        public bool UsernameExists(string username)
        {
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand("SELECT COUNT(1) FROM dbo.Login WHERE Username = @Username", connection))
            {
                command.Parameters.AddWithValue("@Username", username);
                connection.Open();
                return Convert.ToInt32(command.ExecuteScalar()) > 0;
            }
        }

        public void DeleteIncompleteAccount(int loginId)
        {
            using (var connection = new SqlConnection(connectionString))
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        using (var recoveryCommand = new SqlCommand("DELETE FROM dbo.PasswordRecovery WHERE LoginId = @LoginId", connection, transaction))
                        {
                            recoveryCommand.Parameters.AddWithValue("@LoginId", loginId);
                            recoveryCommand.ExecuteNonQuery();
                        }

                        using (var registrationCommand = new SqlCommand("DELETE FROM dbo.Registration WHERE LoginId = @LoginId", connection, transaction))
                        {
                            registrationCommand.Parameters.AddWithValue("@LoginId", loginId);
                            registrationCommand.ExecuteNonQuery();
                        }

                        using (var loginCommand = new SqlCommand("DELETE FROM dbo.Login WHERE LoginId = @LoginId", connection, transaction))
                        {
                            loginCommand.Parameters.AddWithValue("@LoginId", loginId);
                            loginCommand.ExecuteNonQuery();
                        }

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public int CreateAccount(RegisterModel model)
        {
            using (var connection = new SqlConnection(connectionString))
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        var loginId = InsertLogin(connection, transaction, model);
                        InsertRegistration(connection, transaction, loginId, model);
                        transaction.Commit();
                        return loginId;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public void UpdateAccount(RegisterModel model, int loginId)
        {
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(@"
                IF EXISTS (SELECT 1 FROM dbo.Registration WHERE LoginId = @LoginId)
                BEGIN
                    UPDATE dbo.Registration
                    SET FirstName = @FirstName, MiddleName = @MiddleName, LastName = @LastName,
                        Birthday = @Birthday, Address = @Address, Barangay = @Barangay, Municipality = @Municipality
                    WHERE LoginId = @LoginId
                END
                ELSE
                BEGIN
                    INSERT INTO dbo.Registration
                        (LoginId, FirstName, MiddleName, LastName, Birthday, Address, Barangay, Municipality)
                    VALUES
                        (@LoginId, @FirstName, @MiddleName, @LastName, @Birthday, @Address, @Barangay, @Municipality)
                END", connection))
            {
                AddRegistrationParameters(command, model);
                command.Parameters.AddWithValue("@LoginId", loginId);
                connection.Open();
                command.ExecuteNonQuery();
            }
        }

        private static int InsertLogin(SqlConnection connection, SqlTransaction transaction, RegisterModel model)
        {
            using (var command = new SqlCommand(@"
                INSERT INTO dbo.Login (Username, Password)
                VALUES (@Username, @Password);
                SELECT CAST(SCOPE_IDENTITY() AS INT);", connection, transaction))
            {
                command.Parameters.AddWithValue("@Username", model.Username);
                command.Parameters.AddWithValue("@Password", model.Password);
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        private static void InsertRegistration(SqlConnection connection, SqlTransaction transaction, int loginId, RegisterModel model)
        {
            using (var command = new SqlCommand(@"
                INSERT INTO dbo.Registration
                    (LoginId, FirstName, MiddleName, LastName, Birthday, Address, Barangay, Municipality)
                VALUES
                    (@LoginId, @FirstName, @MiddleName, @LastName, @Birthday, @Address, @Barangay, @Municipality)", connection, transaction))
            {
                command.Parameters.AddWithValue("@LoginId", loginId);
                AddRegistrationParameters(command, model);
                command.ExecuteNonQuery();
            }
        }

        private static void AddRegistrationParameters(SqlCommand command, RegisterModel model)
        {
            command.Parameters.AddWithValue("@FirstName", model.FirstName);
            command.Parameters.AddWithValue("@MiddleName", (object)model.MiddleName ?? DBNull.Value);
            command.Parameters.AddWithValue("@LastName", model.LastName);
            command.Parameters.AddWithValue("@Birthday", model.Birthday.Value);
            command.Parameters.AddWithValue("@Address", model.Address);
            command.Parameters.AddWithValue("@Barangay", model.Barangay);
            command.Parameters.AddWithValue("@Municipality", model.Municipality);
        }
    }
}