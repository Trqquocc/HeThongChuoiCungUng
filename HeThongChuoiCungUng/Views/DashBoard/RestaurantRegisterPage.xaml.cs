using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using HeThongChuoiCungUng.Data;

namespace HeThongChuoiCungUng.Views
{
    public partial class RestaurantRegisterPage : Page
    {
        // Properties từ BaseRegisterPage (khai báo lại để chắc chắn)
        public string FullName { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }

        // Properties riêng của Restaurant
        public string RestaurantName { get; set; }
        public string Address { get; set; }
        public string BusinessType { get; set; }
        public string Phone { get; set; }
        public string Scale { get; set; }
        public string WeeklyDemand { get; set; }

        public RestaurantRegisterPage()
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

        #region Event Handlers - Thông tin nhà hàng

        private void RestaurantNameTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            RestaurantName = RestaurantNameTextBox.Text;
            ValidateForm();
        }

        private void AddressTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            Address = AddressTextBox.Text;
            ValidateForm();
        }

        private void BusinessTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (BusinessTypeComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                BusinessType = selectedItem.Content.ToString();
            }
            ValidateForm();
        }

        private void PhoneTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            Phone = PhoneTextBox.Text;
            ValidateForm();
        }

        private void ScaleComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ScaleComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                Scale = selectedItem.Content.ToString();
            }
            ValidateForm();
        }

        private void WeeklyDemandTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            WeeklyDemand = WeeklyDemandTextBox.Text;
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
            if (ValidateAllInputs() && RegisterRestaurant())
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

            // Validate specific inputs (restaurant info)
            return ValidateSpecificInputs();
        }

        private bool ValidateSpecificInputs()
        {
            if (string.IsNullOrWhiteSpace(RestaurantName))
            {
                ShowErrorMessage("Tên nhà hàng không được để trống!");
                RestaurantNameTextBox.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(Address))
            {
                ShowErrorMessage("Địa chỉ không được để trống!");
                AddressTextBox.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(BusinessType))
            {
                ShowErrorMessage("Vui lòng chọn loại hình kinh doanh!");
                BusinessTypeComboBox.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(Phone) || !IsValidPhone(Phone))
            {
                ShowErrorMessage("Số điện thoại không hợp lệ! (10-11 chữ số)");
                PhoneTextBox.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(Scale))
            {
                ShowErrorMessage("Vui lòng chọn quy mô nhà hàng!");
                ScaleComboBox.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(WeeklyDemand))
            {
                ShowErrorMessage("Vui lòng mô tả nhu cầu nguyên liệu hàng tuần!");
                WeeklyDemandTextBox.Focus();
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
                          !string.IsNullOrWhiteSpace(RestaurantName) &&
                          !string.IsNullOrWhiteSpace(Address) &&
                          !string.IsNullOrWhiteSpace(BusinessType) &&
                          !string.IsNullOrWhiteSpace(Phone) &&
                          !string.IsNullOrWhiteSpace(Scale) &&
                          !string.IsNullOrWhiteSpace(WeeklyDemand) &&
                          TermsCheckBox?.IsChecked == true;

            if (RegisterButton != null)
                RegisterButton.IsEnabled = isValid;
        }

        #endregion

        #region Database Operations

        private bool RegisterRestaurant()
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
                        Role = "NhaHang",
                        Trangthai = "cho_kich_hoat",
                        NgayTao = DateTime.Now,
                        NgayCapNhat = DateTime.Now
                    };

                    // Create restaurant
                    var restaurant = new NhaHang
                    {
                        ID_NhaHang = GenerateRestaurantID(),
                        ID_User = userID,
                        TenNhaHang = RestaurantName.Trim(),
                        DiaChi = Address.Trim(),
                        LoaiHinh = BusinessType.Trim(),
                        DienThoai = Phone.Trim(),
                        QuyMo = Scale.Trim(),
                        NhuCauHangTuan = WeeklyDemand.Trim()
                    };

                    db.NguoiDungs.Add(newUser);
                    db.NhaHangs.Add(restaurant);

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

        private string GenerateRestaurantID()
        {
            string prefix = "NH";
            using (var db = new DBHeThongEntities())
            {
                var lastRestaurant = db.NhaHangs
                    .OrderByDescending(r => r.ID_NhaHang)
                    .FirstOrDefault();

                int newNumber = 1;
                if (lastRestaurant != null)
                {
                    string lastNumber = lastRestaurant.ID_NhaHang.Substring(prefix.Length);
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
            MessageBox.Show($"Đăng ký tài khoản Nhà Hàng thành công!\n\n" +
                          $"Thông tin nhà hàng:\n" +
                          $"• Tên: {RestaurantName}\n" +
                          $"• Loại hình: {BusinessType}\n" +
                          $"• Quy mô: {Scale}\n" +
                          $"• Điện thoại: {Phone}\n\n" +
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