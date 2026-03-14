using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using HeThongChuoiCungUng.Data;

namespace HeThongChuoiCungUng.Views
{
    public partial class DistributorRegisterPage : Page
    {
        // Properties chung
        public string FullName { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }

        // Properties riêng của Distributor
        public string CompanyName { get; set; }
        public string Address { get; set; }
        public string OperatingArea { get; set; }
        public string Phone { get; set; }
        public int VehicleCount { get; set; }

        public DistributorRegisterPage()
        {
            InitializeComponent();
        }

        #region Event Handlers - Thông tin cá nhân

        private void FullNameTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            FullName = FullNameTextBox.Text;
            ValidateForm();
        }

        private void UsernameTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            Username = UsernameTextBox.Text;
            ValidateForm();
        }

        private void EmailTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            Email = EmailTextBox.Text;
            ValidateForm();
        }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            Password = PasswordBox.Password;
            ValidateForm();
        }

        private void ConfirmPasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            ConfirmPassword = ConfirmPasswordBox.Password;
            ValidateForm();
        }

        #endregion

        #region Event Handlers - Thông tin công ty

        private void CompanyNameTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            CompanyName = CompanyNameTextBox.Text;
            ValidateForm();
        }

        private void AddressTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            Address = AddressTextBox.Text;
            ValidateForm();
        }

        private void OperatingAreaTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            OperatingArea = OperatingAreaTextBox.Text;
            ValidateForm();
        }

        private void PhoneTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            Phone = PhoneTextBox.Text;
            ValidateForm();
        }

        private void VehicleCountTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (int.TryParse(VehicleCountTextBox.Text, out int count))
            {
                VehicleCount = count;
            }
            else
            {
                VehicleCount = 0;
            }
            ValidateForm();
        }

        private void TermsCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            ValidateForm();
        }

        #endregion

        #region Button Events

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            if (ValidateAllInputs() && RegisterDistributor())
            {
                ShowSuccessMessage();
            }
        }

        private void LoginLink_Click(object sender, RoutedEventArgs e)
        {
            NavigateToLogin();
        }

        #endregion

        #region Validation Methods

        private bool ValidateAllInputs()
        {
            // Validate common inputs
            if (string.IsNullOrWhiteSpace(FullName) || FullName.Length < 2)
            {
                ShowErrorMessage("Họ và tên phải có ít nhất 2 ký tự!");
                FullNameTextBox.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(Username) || Username.Length < 4)
            {
                ShowErrorMessage("Tên đăng nhập phải có ít nhất 4 ký tự!");
                UsernameTextBox.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(Email) || !IsValidEmail(Email))
            {
                ShowErrorMessage("Email không hợp lệ!");
                EmailTextBox.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(Password) || Password.Length < 6)
            {
                ShowErrorMessage("Mật khẩu phải có ít nhất 6 ký tự!");
                PasswordBox.Focus();
                return false;
            }

            if (Password != ConfirmPassword)
            {
                ShowErrorMessage("Mật khẩu xác nhận không khớp!");
                ConfirmPasswordBox.Focus();
                return false;
            }

            // Validate specific inputs (company info)
            return ValidateSpecificInputs();
        }

        private bool ValidateSpecificInputs()
        {
            if (string.IsNullOrWhiteSpace(CompanyName))
            {
                ShowErrorMessage("Tên công ty không được để trống!");
                CompanyNameTextBox.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(Address))
            {
                ShowErrorMessage("Địa chỉ không được để trống!");
                AddressTextBox.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(OperatingArea))
            {
                ShowErrorMessage("Khu vực hoạt động không được để trống!");
                OperatingAreaTextBox.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(Phone) || !IsValidPhone(Phone))
            {
                ShowErrorMessage("Số điện thoại không hợp lệ! (10-11 chữ số)");
                PhoneTextBox.Focus();
                return false;
            }

            if (VehicleCount <= 0)
            {
                ShowErrorMessage("Số phương tiện phải lớn hơn 0!");
                VehicleCountTextBox.Focus();
                return false;
            }

            if (TermsCheckBox?.IsChecked != true)
            {
                ShowErrorMessage("Bạn phải đồng ý với điều khoản sử dụng!");
                TermsCheckBox.Focus();
                return false;
            }

            return true;
        }

        private bool IsValidEmail(string email)
        {
            return System.Text.RegularExpressions.Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        }

        private bool IsValidPhone(string phone)
        {
            return System.Text.RegularExpressions.Regex.IsMatch(phone, @"^[0-9]{10,11}$");
        }

        private void ValidateForm()
        {
            bool isValid = !string.IsNullOrWhiteSpace(FullName) &&
                          !string.IsNullOrWhiteSpace(Username) &&
                          !string.IsNullOrWhiteSpace(Email) &&
                          !string.IsNullOrWhiteSpace(Password) &&
                          !string.IsNullOrWhiteSpace(ConfirmPassword) &&
                          !string.IsNullOrWhiteSpace(CompanyName) &&
                          !string.IsNullOrWhiteSpace(Address) &&
                          !string.IsNullOrWhiteSpace(OperatingArea) &&
                          !string.IsNullOrWhiteSpace(Phone) &&
                          VehicleCount > 0 &&
                          TermsCheckBox?.IsChecked == true;

            if (RegisterButton != null)
                RegisterButton.IsEnabled = isValid;
        }

        #endregion

        #region Database Operations

        private bool RegisterDistributor()
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    // Check if username or email already exists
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

                    // Generate user ID
                    string userID = GenerateUserID("ND");

                    // Create user
                    var newUser = new NguoiDung
                    {
                        ID_User = userID,
                        UserName = Username,
                        Password = Password,
                        Email = Email,
                        Role = "NhaPhanPhoi",
                        Trangthai = "cho_kich_hoat",
                        NgayTao = DateTime.Now,
                        NgayCapNhat = DateTime.Now
                    };

                    // Create distributor
                    var distributor = new NhaPhanPhoi
                    {
                        ID_NhaPhanPhoi = GenerateDistributorID(),
                        ID_User = userID,
                        TenCongTy = CompanyName.Trim(),
                        DiaChi = Address.Trim(),
                        KhuVucHoatDong = OperatingArea.Trim(),
                        DienThoai = Phone.Trim(),
                        SoPhuongTien = VehicleCount,
                        DanhGiaTrungBinh = 0,
                        TongSoDanhGia = 0
                    };

                    db.NguoiDungs.Add(newUser);
                    db.NhaPhanPhois.Add(distributor);

                    return db.SaveChanges() > 0;
                }
            }
            catch (Exception ex)
            {
                ShowErrorMessage($"Lỗi đăng ký: {ex.Message}");
                return false;
            }
        }

        private string GenerateUserID(string prefix)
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

        private string GenerateDistributorID()
        {
            string prefix = "NPP";
            using (var db = new DBHeThongEntities())
            {
                var lastDistributor = db.NhaPhanPhois
                    .OrderByDescending(d => d.ID_NhaPhanPhoi)
                    .FirstOrDefault();

                int newNumber = 1;
                if (lastDistributor != null)
                {
                    string lastNumber = lastDistributor.ID_NhaPhanPhoi.Substring(prefix.Length);
                    if (int.TryParse(lastNumber, out int lastNum))
                    {
                        newNumber = lastNum + 1;
                    }
                }
                return $"{prefix}{newNumber:D3}";
            }
        }

        #endregion

        #region UI Methods

        private void ShowErrorMessage(string message)
        {
            MessageBox.Show(message, "Lỗi Đăng Ký", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private void ShowSuccessMessage()
        {
            MessageBox.Show($"Đăng ký tài khoản Nhà Phân Phối thành công!\n\n" +
                          $"Thông tin công ty:\n" +
                          $"• Tên: {CompanyName}\n" +
                          $"• Khu vực: {OperatingArea}\n" +
                          $"• Điện thoại: {Phone}\n" +
                          $"• Số phương tiện: {VehicleCount}\n\n" +
                          $"Tài khoản đang chờ kích hoạt.",
                          "Đăng Ký Thành Công",
                          MessageBoxButton.OK,
                          MessageBoxImage.Information);
            NavigateToLogin();
        }

        private void NavigateToLogin()
        {
            try
            {
                var loginPage = new LoginPage();
                this.NavigationService?.Navigate(loginPage);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi chuyển trang: {ex.Message}", "Lỗi");
            }
        }

        #endregion
    }
}