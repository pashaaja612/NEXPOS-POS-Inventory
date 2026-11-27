using System;
using MySql.Data.MySqlClient;

namespace POSInventory.DAL
{
    public class AuthRepository
    {
        public class UserRecord
        {
            public int UserId;
            public string FullName;
            public string Username;
            public string PasswordHash;
            public string RoleName;
            public int FailedAttempts;
            public DateTime? LockedUntil;
            public bool IsActive;
        }

        public virtual UserRecord FindByUsername(string username)
        {
            using (var con = DbConnectionFactory.Create())
            using (var cmd = new MySqlCommand(
                @"SELECT u.user_id,u.full_name,u.username,u.password_hash,u.failed_attempts,
                         u.locked_until,u.is_active,r.role_name
                  FROM users u JOIN roles r ON r.role_id=u.role_id
                  WHERE u.username=@username LIMIT 1", con))
            {
                cmd.Parameters.AddWithValue("@username", username);
                con.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    if (!rd.Read()) return null;
                    return new UserRecord {
                        UserId = rd.GetInt32("user_id"),
                        FullName = rd.GetString("full_name"),
                        Username = rd.GetString("username"),
                        PasswordHash = rd.GetString("password_hash"),
                        FailedAttempts = rd.GetInt32("failed_attempts"),
                        LockedUntil = rd.IsDBNull(rd.GetOrdinal("locked_until")) ? (DateTime?)null : rd.GetDateTime("locked_until"),
                        IsActive = rd.GetBoolean("is_active"),
                        RoleName = rd.GetString("role_name")
                    };
                }
            }
        }

        public virtual void RecordFailedAttempt(int userId, int attempts, bool lockNow)
        {
            using (var con = DbConnectionFactory.Create())
            using (var cmd = new MySqlCommand(
                "UPDATE users SET failed_attempts=@a, locked_until=IF(@lockNow=1,DATE_ADD(NOW(),INTERVAL 5 MINUTE),locked_until) WHERE user_id=@id", con))
            {
                cmd.Parameters.AddWithValue("@a", attempts);
                cmd.Parameters.AddWithValue("@lockNow", lockNow ? 1 : 0);
                cmd.Parameters.AddWithValue("@id", userId);
                con.Open(); cmd.ExecuteNonQuery();
            }
        }

        public virtual void ResetFailedAttempts(int userId)
        {
            using (var con = DbConnectionFactory.Create())
            using (var cmd = new MySqlCommand("UPDATE users SET failed_attempts=0,locked_until=NULL WHERE user_id=@id", con))
            {
                cmd.Parameters.AddWithValue("@id", userId);
                con.Open(); cmd.ExecuteNonQuery();
            }
        }

        public virtual void AddAudit(int? userId, string action, string detail)
        {
            using (var con = DbConnectionFactory.Create())
            using (var cmd = new MySqlCommand(
                "INSERT INTO audit_logs(user_id,action_name,table_name,action_detail) VALUES(@uid,@act,'users',@detail)", con))
            {
                cmd.Parameters.AddWithValue("@uid", (object)userId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@act", action);
                cmd.Parameters.AddWithValue("@detail", detail);
                con.Open(); cmd.ExecuteNonQuery();
            }
        }
    }
}
