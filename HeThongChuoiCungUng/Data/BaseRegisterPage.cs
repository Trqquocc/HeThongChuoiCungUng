using System.Windows;
using System.Windows.Controls;
using System.Text.RegularExpressions;
using System.Data;
using HeThongChuoiCungUng.Data;
using System.Linq;
using System;

namespace HeThongChuoiCungUng.Views
{
    public abstract class BaseRegisterPage : Page
    {
        public string FullName { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }

        protected abstract bool ValidateSpecificInputs();
        protected abstract bool RegisterSpecificUser(string userID);

        protected bool ValidateCommonInputs()
        {
            if (string.IsNullOrEmpty(FullName) || FullName.Length < 2)
            {
                ShowErrorMessage("Họ và tên phải có ít nhất 2 ký tự!");
                return false;
            }

            if (string.IsNullOrEmpty(Username) || Username.Length < 4)
            {
                ShowErrorMessage("Tên đăng nhập phải có ít nhất 4 ký tự!");
                return false;
            }

            if (!Regex.IsMatch(Username, @"^[a-zA-Z0-9_]+$"))
            {
                ShowErrorMessage("Tên đăng nhập chỉ được chứa chữ cái, số và dấu gạch dưới!");
                return false;
            }

            if (string.IsNullOrEmpty(Email) || !IsValidEmail(Email))
            {
                ShowErrorMessage("Email không hợp lệ!");
                return false;
            }

            if (string.IsNullOrEmpty(Password) || Password.Length < 6)
            {
                ShowErrorMessage("Mật khẩu phải có ít nhất 6 ký tự!");
                return false;
            }

            if (Password != ConfirmPassword)
            {
                ShowErrorMessage("Mật khẩu xác nhận không khớp!");
                return false;
            }

            return true;
        }

        protected void ShowErrorMessage(string message)
        {
            MessageBox.Show(message, "Lỗi Đăng Ký",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        protected bool IsValidEmail(string email)
        {
            return Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        }

        protected bool IsValidPhone(string phone)
        {
            return Regex.IsMatch(phone, @"^[0-9]{10,11}$");
        }

        protected string GenerateUserID(string prefix)
        {
            using (var db = new DBHeThongEntities())
            {
                var lastUser = db.NguoiDungs
                    .Where(u => u.ID_User.StartsWith(prefix))
                    .OrderByDescending(u => u.ID_User)
                    .FirstOrDefault();

                int newNumber = 1;
                if (lastUser != null)
                {
                    string lastNumber = lastUser.ID_User.Substring(prefix.Length);
                    if (int.TryParse(lastNumber, out int lastNum))
                    {
                        newNumber = lastNum + 1;
                    }
                }
                return $"{prefix}{newNumber:D3}";
            }
        }

        protected void NavigateToLogin()
        {
            var loginPage = new LoginPage();
            this.NavigationService?.Navigate(loginPage);
        }

        protected bool PerformRegistration(string rolePrefix)
        {
            if (!ValidateCommonInputs() || !ValidateSpecificInputs())
                return false;

            string userID = GenerateUserID(rolePrefix);

            if (!RegisterCommonUser(userID, rolePrefix))
                return false;

            return RegisterSpecificUser(userID);
        }

        private bool RegisterCommonUser(string userID, string role)
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    if (db.NguoiDungs.Any(u => u.UserName == Username))
                    {
                        ShowErrorMessage("Tên đăng nhập đã tồn tại!");
                        return false;
                    }

                    if (db.NguoiDungs.Any(u => u.Email == Email))
                    {
                        ShowErrorMessage("Email đã được sử dụng!");
                        return false;
                    }

                    var newUser = new NguoiDung
                    {
                        ID_User = userID,
                        UserName = Username,
                        Password = Password,
                        Email = Email,
                        Role = role,
                        Trangthai = "cho_kich_hoat",
                        NgayTao = DateTime.Now,
                        NgayCapNhat = DateTime.Now
                    };

                    db.NguoiDungs.Add(newUser);
                    return db.SaveChanges() > 0;
                }
            }
            catch (Exception ex)
            {
                ShowErrorMessage($"Lỗi đăng ký: {ex.Message}");
                return false;
            }
        }
    }
}