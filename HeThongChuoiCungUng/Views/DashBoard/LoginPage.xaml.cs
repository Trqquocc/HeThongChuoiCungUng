using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using HeThongChuoiCungUng.Data;
using HeThongChuoiCungUng.Views.DashBoard;
using UserSessionClass = HeThongChuoiCungUng.Data.UserSession;

namespace HeThongChuoiCungUng.Views
{
    public partial class LoginPage : Page
    {
        public LoginPage()
        {
            InitializeComponent();
        }


        private void ForgotPassword_Click(object sender, RoutedEventArgs e)
        {
            // k có gì ở đây
        }


        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            // Lấy username và password từ các control
            string username = "";
            string password = "";

            // Tìm các control theo tên (thay đổi tên control cho phù hợp với XAML của bạn)
            var usernameTextBox = FindName("UsernameTextBox") as TextBox ??
                                 FindName("txtUsername") as TextBox ??
                                 FindName("UserNameTextBox") as TextBox;

            var passwordBox = FindName("PasswordBox") as PasswordBox ??
                             FindName("txtPassword") as PasswordBox ??
                             FindName("PasswordTextBox") as PasswordBox;

            if (usernameTextBox != null)
                username = usernameTextBox.Text.Trim();

            if (passwordBox != null)
                password = passwordBox.Password;

            // Validation
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu!", "Thông báo",
                              MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                if (AuthenticateUser(username, password))
                {
                    // Điều hướng dựa trên role của user
                    NavigateToDashboard();
                }
                else
                {
                    MessageBox.Show("Tên đăng nhập hoặc mật khẩu không đúng!", "Lỗi đăng nhập",
                                  MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi đăng nhập: {ex.Message}", "Lỗi",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool AuthenticateUser(string username, string password)
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    // Tìm user trong database
                    var user = db.NguoiDungs.FirstOrDefault(u => u.UserName == username && u.Password == password);
                    if (user == null)
                        return false;

                    // Kiểm tra trạng thái tài khoản
                    if (user.Trangthai == "bi_khoa")
                    {
                        MessageBox.Show("Tài khoản của bạn đã bị khóa!", "Thông báo",
                                      MessageBoxButton.OK, MessageBoxImage.Warning);
                        return false;
                    }

                    if (user.Trangthai == "cho_kich_hoat")
                    {
                        MessageBox.Show("Tài khoản của bạn chưa được kích hoạt!", "Thông báo",
                                      MessageBoxButton.OK, MessageBoxImage.Warning);
                        return false;
                    }

                    // Khởi tạo các đối tượng liên quan
                    NongDan farmer = null;
                    NhaPhanPhoi distributor = null;
                    NhaHang restaurant = null;

                    // Lấy thông tin dựa trên role của user
                    string userRole = user.Role?.ToLower();

                    switch (userRole)
                    {
                        case "nongdan":
                            farmer = db.NongDans.FirstOrDefault(nd => nd.ID_User == user.ID_User);
                            if (farmer == null)
                            {
                                MessageBox.Show("Không tìm thấy thông tin nông dân liên kết với tài khoản!", "Lỗi",
                                              MessageBoxButton.OK, MessageBoxImage.Error);
                                return false;
                            }
                            UserSessionClass.SetUserSession(user, farmer);
                            break;

                        case "nhaphanphoi":
                            distributor = db.NhaPhanPhois.FirstOrDefault(npp => npp.ID_User == user.ID_User);
                            if (distributor == null)
                            {
                                MessageBox.Show("Không tìm thấy thông tin nhà phân phối liên kết với tài khoản!", "Lỗi",
                                              MessageBoxButton.OK, MessageBoxImage.Error);
                                return false;
                            }
                            UserSessionClass.SetUserSession(user, distributor);
                            break;

                        case "nhahang":
                            restaurant = db.NhaHangs.FirstOrDefault(nh => nh.ID_User == user.ID_User);
                            if (restaurant == null)
                            {
                                MessageBox.Show("Không tìm thấy thông tin nhà hàng liên kết với tài khoản!", "Lỗi",
                                              MessageBoxButton.OK, MessageBoxImage.Error);
                                return false;
                            }
                            UserSessionClass.SetUserSession(user, restaurant);
                            break;

                        case "admin":
                        case "quanly":
                            // Admin hoặc quản lý không cần thông tin bổ sung
                            UserSessionClass.SetUserSession(user);
                            break;

                        default:
                            MessageBox.Show($"Vai trò '{user.Role}' không được hỗ trợ!", "Lỗi",
                                          MessageBoxButton.OK, MessageBoxImage.Error);
                            return false;
                    }

                    return true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi xác thực tài khoản: {ex.Message}", "Lỗi",
                              MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        private void NavigateToDashboard()
        {
            try
            {
                switch (UserSessionClass.CurrentUserRole)
                {
                    case UserRole.NongDan:
                        var farmerDashboard = new FarmerDashboard();
                        this.NavigationService?.Navigate(farmerDashboard);
                        break;

                    case UserRole.Admin:
                        // var adminDashboard = new AdminDashboard();
                        // this.NavigationService?.Navigate(adminDashboard);
                        MessageBox.Show($"Chuyển đến dashboard {UserRoleHelper.GetDisplayName(UserRole.Admin)}", "Thông báo");
                        break;

                    case UserRole.NhaPhanPhoi:
                        var supplierDashboard = new DistributorDashboard();
                        this.NavigationService?.Navigate(supplierDashboard);

                        break;

                    case UserRole.NhaHang:
                        var restaurantDashboard = new RestaurantDashboard();
                        this.NavigationService?.Navigate(restaurantDashboard);

                        break;

                    case null:
                    default:
                        MessageBox.Show("Vai trò người dùng không hợp lệ!", "Lỗi");
                        UserSessionClass.ClearSession();
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi chuyển trang: {ex.Message}", "Lỗi");
            }
        }

        // Event handler cho nút đăng ký (nếu có)
        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Lấy role từ SessionData và chuyển đến trang đăng ký tương ứng
                switch (SessionData.SelectedRole)
                {
                    case UserRole.NongDan:
                        var farmerRegisterPage = new FarmerRegisterPage();
                        this.NavigationService?.Navigate(farmerRegisterPage);
                        break;

                    case UserRole.NhaPhanPhoi:
                        // Giả sử bạn có DistributorRegisterPage
                        var distributorRegisterPage = new DistributorRegisterPage();
                        this.NavigationService?.Navigate(distributorRegisterPage);
                        break;

                    case UserRole.NhaHang:

                        var restaurantRegisterPage = new RestaurantRegisterPage();
                        this.NavigationService?.Navigate(restaurantRegisterPage);
               
                        break;

                    default:
                        // Mặc định chuyển đến trang đăng ký nông dân
                        var defaultRegisterPage = new FarmerRegisterPage();
                        this.NavigationService?.Navigate(defaultRegisterPage);
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi chuyển trang: {ex.Message}", "Lỗi");
            }
        }

        // Event handler cho link đăng ký (nếu có)
        private void RegisterLink_Click(object sender, RoutedEventArgs e)
        {
            RegisterButton_Click(sender, e);
        }

        // Event handler cho quên mật khẩu (nếu có)
        private void ForgotPasswordLink_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Tính năng quên mật khẩu sẽ được cập nhật sau!", "Thông báo",
                          MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}

