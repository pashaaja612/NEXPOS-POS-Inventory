using System;
using POSInventory.DAL;

namespace POSInventory.BLL
{
    public class AuthResult
    {
        public bool Success;
        public string Message;
        public int UserId;
        public string FullName;
        public string RoleName;
    }

    public class AuthService
    {
        private readonly AuthRepository repo;

        public AuthService()
        {
            repo = new AuthRepository();
        }

        public AuthService(AuthRepository repository)
        {
            repo = repository ?? throw new ArgumentNullException(nameof(repository));
        }

        public AuthResult Login(string username, string password)
        {
            if (String.IsNullOrWhiteSpace(username) || String.IsNullOrWhiteSpace(password))
                return new AuthResult { Message = "Username dan password wajib diisi." };

            var user = repo.FindByUsername(username.Trim());

            if (user == null)
                return new AuthResult { Message = "Username atau password salah." };

            if (!user.IsActive)
                return new AuthResult { Message = "Akun tidak aktif. Hubungi administrator." };

            if (user.LockedUntil.HasValue && user.LockedUntil.Value > DateTime.Now)
                return new AuthResult { Message = "Akun terkunci sementara sampai " + user.LockedUntil.Value.ToString("HH:mm") + "." };

            if (!PasswordHasher.Verify(password, user.PasswordHash))
            {
                int attempts = user.FailedAttempts + 1;
                bool lockNow = attempts >= 3;

                repo.RecordFailedAttempt(user.UserId, attempts, lockNow);
                repo.AddAudit(user.UserId, "LOGIN_FAILED", "Percobaan login gagal ke-" + attempts);

                return new AuthResult
                {
                    Message = lockNow
                        ? "Terlalu banyak percobaan. Akun dikunci 5 menit."
                        : "Username atau password salah."
                };
            }

            repo.ResetFailedAttempts(user.UserId);
            repo.AddAudit(user.UserId, "LOGIN_SUCCESS", "Pengguna berhasil login");

            return new AuthResult
            {
                Success = true,
                UserId = user.UserId,
                FullName = user.FullName,
                RoleName = user.RoleName
            };
        }
    }
}