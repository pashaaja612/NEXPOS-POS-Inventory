
using Microsoft.VisualStudio.TestTools.UnitTesting;
using POSInventory.BLL;
using POSInventory.DAL;
using System;

namespace POSInventory.Tests
{
    public class FakeAuthRepository : AuthRepository
    {
        public UserRecord User;
        public string LastUsername;

        public override UserRecord FindByUsername(string username)
        {
            LastUsername = username;
            return User;
        }

        public override void RecordFailedAttempt(int id, int attempts, bool lockNow)
        {
        }

        public override void ResetFailedAttempts(int id)
        {
        }

        public override void AddAudit(int? id, string action, string detail)
        {
        }
    }

    [TestClass]
    public class AuthServiceTests
    {
        // 1. Username kosong
        [TestMethod]
        public void Login_UsernameKosong_Gagal()
        {
            var repo = new FakeAuthRepository();
            var service = new AuthService(repo);

            var result = service.Login("", "123");

            Assert.IsFalse(result.Success);
            Assert.AreEqual("Username dan password wajib diisi.", result.Message);
        }

        // 2. Username hanya spasi
        [TestMethod]
        public void Login_UsernameSpasi_Gagal()
        {
            var service = new AuthService(new FakeAuthRepository());

            var result = service.Login("   ", "123");

            Assert.IsFalse(result.Success);
        }

        // 3. Password kosong
        [TestMethod]
        public void Login_PasswordKosong_Gagal()
        {
            var service = new AuthService(new FakeAuthRepository());

            var result = service.Login("admin", "");

            Assert.IsFalse(result.Success);
        }

        // 4. Password hanya spasi
        [TestMethod]
        public void Login_PasswordSpasi_Gagal()
        {
            var service = new AuthService(new FakeAuthRepository());

            var result = service.Login("admin", "   ");

            Assert.IsFalse(result.Success);
        }

        // 5. Username tidak ditemukan
        [TestMethod]
        public void Login_UserTidakDitemukan_Gagal()
        {
            var repo = new FakeAuthRepository();
            repo.User = null;

            var service = new AuthService(repo);
            var result = service.Login("tidakada", "123");

            Assert.IsFalse(result.Success);
            Assert.AreEqual("Username atau password salah.", result.Message);
        }

        // 6. Akun tidak aktif
        [TestMethod]
        public void Login_AkunTidakAktif_Gagal()
        {
            var repo = new FakeAuthRepository();

            repo.User = new AuthRepository.UserRecord
            {
                UserId = 1,
                IsActive = false
            };

            var service = new AuthService(repo);
            var result = service.Login("admin", "123");

            Assert.IsFalse(result.Success);
            Assert.IsTrue(result.Message.Contains("tidak aktif"));
        }

        // 7. Akun terkunci
        [TestMethod]
        public void Login_AkunTerkunci_Gagal()
        {
            var repo = new FakeAuthRepository();

            repo.User = new AuthRepository.UserRecord
            {
                UserId = 1,
                IsActive = true,
                LockedUntil = DateTime.Now.AddMinutes(5)
            };

            var service = new AuthService(repo);
            var result = service.Login("admin", "123");

            Assert.IsFalse(result.Success);
            Assert.IsTrue(result.Message.Contains("terkunci"));
        }

        // 8. Username dibersihkan dari spasi
        [TestMethod]
        public void Login_UsernameMemilikiSpasi_DilakukanTrim()
        {
            var repo = new FakeAuthRepository();
            repo.User = null;

            var service = new AuthService(repo);
            service.Login(" admin ", "123");

            Assert.AreEqual("admin", repo.LastUsername);
        }

        // 9. Repository menerima username yang benar
        [TestMethod]
        public void Login_UsernameDiteruskanKeRepository()
        {
            var repo = new FakeAuthRepository();
            repo.User = null;

            var service = new AuthService(repo);
            service.Login("kasir", "password");

            Assert.AreEqual("kasir", repo.LastUsername);
        }
    }
}
