using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using HeThongChuoiCungUng.Data;
using UserSessionClass = HeThongChuoiCungUng.Data.UserSession;

namespace HeThongChuoiCungUng.Views.DashBoard
{
    public partial class FarmerDashboard : Page
    {
        public ObservableCollection<Order> RecentOrders { get; set; }
        public ObservableCollection<TopProduct> TopProducts { get; set; }

        private NongDan _currentFarmer;
        private NguoiDung _currentUser;

        public FarmerDashboard()
        {
            InitializeComponent();
            RecentOrders = new ObservableCollection<Order>();
            TopProducts = new ObservableCollection<TopProduct>();
            Loaded += FarmerDashboard_Loaded;
        }

        private void FarmerDashboard_Loaded(object sender, RoutedEventArgs e)
        {
            LoadFarmerData();
            UpdateDashboardStats();
        }

        private void LoadFarmerData()
        {
            try
            {
                _currentUser = UserSessionClass.CurrentUser;
                _currentFarmer = UserSessionClass.CurrentFarmer;

                if (_currentUser == null || _currentFarmer == null || UserSessionClass.CurrentUserRole != UserRole.NongDan)
                {
                    MessageBox.Show("Vui lòng đăng nhập với vai trò Nông Dân!", "Thông báo");
                    NavigateToLogin();
                    return;
                }

                RefreshFarmerDataFromDB();

                if (_currentFarmer != null)
                {
                    txtWelcome.Text = $"{UserSessionClass.CurrentUserName} - {_currentFarmer.TenNongTrai}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải dữ liệu nông dân: {ex.Message}", "Lỗi",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshFarmerDataFromDB()
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    var refreshedUser = db.NguoiDungs.FirstOrDefault(u => u.ID_User == _currentUser.ID_User);
                    if (refreshedUser != null)
                        _currentUser = refreshedUser;

                    var refreshedFarmer = db.NongDans.FirstOrDefault(nd => nd.ID_User == _currentUser.ID_User);
                    if (refreshedFarmer != null)
                        _currentFarmer = refreshedFarmer;

                    UserSessionClass.SetUserSession(_currentUser, _currentFarmer);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi refresh dữ liệu: {ex.Message}", "Lỗi");
            }
        }

        private void UpdateDashboardStats()
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    if (_currentFarmer == null) return;

                    // ⏰ Hiển thị thời gian & thời tiết giả lập
                    txtDateTime.Text = $"🕒 {DateTime.Now:dd/MM/yyyy HH:mm}";
                    txtWeather.Text = "🌤️ Đà Nẵng, 28°C";
                    txtWeatherTemp.Text = "Ấm áp, 28°C";
                    txtWeatherDesc.Text = "Có thể có mưa nhẹ, phù hợp cho thu hoạch";

                    // 📦 Đếm số đơn hàng chờ xác nhận
                    int newOrdersCount = db.ChiTietDonHangs
                        .Where(ct => ct.ID_NongDan == _currentFarmer.ID_NongDan &&
                                     ct.DonHang != null && ct.DonHang.TrangThai == "cho_xac_nhan")
                        .Select(ct => ct.ID_DonHang)
                        .Distinct()
                        .Count();
                    txtNewOrdersCount.Text = newOrdersCount.ToString();
                    txtPendingOrders.Text = $"({newOrdersCount} đơn chờ xử lý)";

                    // 🥦 Đếm số sản phẩm đang kinh doanh
                    int productsCount = db.SanPhams
                        .Count(sp => sp.ID_NongDan == _currentFarmer.ID_NongDan &&
                                     (sp.TrangThai == "dang_kinh_doanh" || sp.TrangThai == null));
                    txtProductsCount.Text = productsCount.ToString();

                    // ⭐ Đánh giá trung bình + tổng số đánh giá
                    double averageRating = _currentFarmer.DanhGiaTrungBinh ?? 0.0;
                    int totalReviews = _currentFarmer.TongSoDanhGia ?? 0;
                    txtRating.Text = averageRating.ToString("0.0");
                    txtTotalReviews.Text = $"{totalReviews} đánh giá";

                    // 💰 Doanh thu tháng hiện tại
                    var currentMonth = DateTime.Now.Month;
                    var currentYear = DateTime.Now.Year;

                    DateTime startOfMonth = new DateTime(currentYear, currentMonth, 1);
                    DateTime startOfNextMonth = startOfMonth.AddMonths(1);

                    decimal totalRevenue = db.ThongKeNgays
                        .Where(tk => tk.ID_NongDan == _currentFarmer.ID_NongDan &&
                                     tk.NgayThongKe.HasValue &&
                                     tk.NgayThongKe.Value >= startOfMonth &&         // ✅ Sử dụng date range
                                     tk.NgayThongKe.Value < startOfNextMonth)        // ✅ Thay vì .Month và .Year
                        .Select(tk => (decimal?)tk.TongDoanhThu)
                        .Sum() ?? 0;

                    txtRevenue.Text = $"{(totalRevenue / 1_000_000):N1}M";
                    txtRevenueMonth.Text = $"Tháng {currentMonth}/{currentYear}";

                    // 🎯 Mục tiêu doanh thu
                    double targetRevenue = 30_000_000;
                    double progress = (double)totalRevenue / targetRevenue * 100;
                   // pbRevenue.Value = Math.Min(progress, 100);

                    // 📑 Đơn hàng gần đây + Sản phẩm bán chạy
                    LoadRecentOrders(db);
                    LoadTopProducts(db);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi cập nhật thống kê: {ex.Message}", "Lỗi");
            }
        }




        private void LoadRecentOrders(DBHeThongEntities db)
        {
            try
            {
                var recentOrdersQuery = db.ChiTietDonHangs
                    .Where(ct => ct.ID_NongDan == _currentFarmer.ID_NongDan && ct.DonHang != null)
                    .GroupBy(ct => ct.ID_DonHang)
                    .OrderByDescending(g => g.FirstOrDefault().DonHang.NgayDatHang)
                    .Take(5)
                    .ToList()  // ⚡ Chuyển về memory trước
                    .Select(g => new Order
                    {
                        ProductName = string.Join(", ", g.Select(ct => ct.SanPham?.TenSanPham ?? "Sản phẩm không rõ")),
                        CustomerInfo = g.FirstOrDefault()?.DonHang?.NhaHang?.TenNhaHang ?? "Khách hàng không rõ",
                        Quantity = g.Sum(ct => ct.SoLuong) + " " + (g.FirstOrDefault()?.SanPham?.DonViTinh ?? "kg"),
                        OrderDate = g.FirstOrDefault()?.DonHang?.NgayDatHang?.ToString("dd/MM/yyyy HH:mm") ?? "N/A",
                        Status = g.FirstOrDefault()?.DonHang?.TrangThai ?? "N/A"
                    })
                    .ToList();

                RecentOrders = new ObservableCollection<Order>(recentOrdersQuery);
                lvRecentOrders.ItemsSource = RecentOrders;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải đơn hàng: {ex.Message}", "Lỗi",
                              MessageBoxButton.OK, MessageBoxImage.Error);
                LoadSampleOrders();
            }
        }

        private void LoadSampleOrders()
        {
            RecentOrders = new ObservableCollection<Order>
            {
                new Order { ProductName = "Rau muống hữu cơ", CustomerInfo = "Nhà hàng ABC",
                          Quantity = "20kg", OrderDate = "27/09/2025 10:00", Status = "cho_xac_nhan" },
                new Order { ProductName = "Cà chua bi", CustomerInfo = "Nhà hàng XYZ",
                          Quantity = "15kg", OrderDate = "27/09/2025 09:30", Status = "cho_xac_nhan" }
            };
            lvRecentOrders.ItemsSource = RecentOrders;
        }

        private void LoadTopProducts(DBHeThongEntities db)
        {
            try
            {
                var topProductsQuery = db.ChiTietDonHangs
                    .Where(ct => ct.ID_NongDan == _currentFarmer.ID_NongDan)
                    .GroupBy(ct => ct.ID_SanPham)
                    .ToList() // ⚡ chuyển sang memory trước
                    .Select(g => new TopProduct
                    {
                        DisplayText = $"{(g.FirstOrDefault()?.SanPham?.TenSanPham ?? "Sản phẩm không rõ")} - " +
                                      $"{g.Sum(ct => ct.SoLuong ?? 0)} " +
                                      $"{(g.FirstOrDefault()?.SanPham?.DonViTinh ?? "")}",
                        TotalQuantity = g.Sum(ct => ct.SoLuong ?? 0)
                    })
                    .OrderByDescending(p => p.TotalQuantity)
                    .Take(3)
                    .ToList();

                TopProducts = new ObservableCollection<TopProduct>(topProductsQuery);
                lvTopProducts.ItemsSource = TopProducts;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải sản phẩm bán chạy: {ex.Message}", "Lỗi");
            }
        }

        private void NavigateToLogin()
        {
            try
            {
                UserSessionClass.ClearSession();
                var loginPage = new LoginPage();
                this.NavigationService?.Navigate(loginPage);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi chuyển trang: {ex.Message}", "Lỗi");
            }
        }

        private void AddProduct_Click(object sender, RoutedEventArgs e)
        {
            if (_currentFarmer == null)
            {
                MessageBox.Show("Không tìm thấy thông tin nông dân!", "Lỗi");
                return;
            }
            NavigationService.Navigate(new AddProductPage(_currentFarmer.ID_NongDan));
        }

        private void GenerateReport_Click(object sender, RoutedEventArgs e)
        {
            if (_currentFarmer == null)
            {
                MessageBox.Show("Không tìm thấy thông tin nông dân!", "Lỗi");
                return;
            }
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    GenerateFarmReport(db);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tạo báo cáo: {ex.Message}", "Lỗi");
            }
        }

        private void GenerateFarmReport(DBHeThongEntities db)
        {
            var reportInfo = $"Báo cáo nông trại: {_currentFarmer.TenNongTrai}\n" +
                             $"Khu vực: {_currentFarmer.KhuVuc}\n" +
                             $"Điện thoại: {_currentFarmer.DienThoai}\n" +
                             $"Đánh giá TB: {_currentFarmer.DanhGiaTrungBinh:F1}/5\n" +
                             $"Tổng đánh giá: {_currentFarmer.TongSoDanhGia}\n\n" +
                             $"Sản phẩm đang bán: {db.SanPhams.Count(sp => sp.ID_NongDan == _currentFarmer.ID_NongDan && sp.TrangThai == "dang_kinh_doanh")}\n" +
                             $"Đơn hàng mới: {db.ChiTietDonHangs.Count(ct => ct.ID_NongDan == _currentFarmer.ID_NongDan && ct.DonHang.TrangThai == "cho_xac_nhan")}";

            MessageBox.Show(reportInfo, "Báo cáo nông trại", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ManageQR_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show($"Mở quản lý QR Code cho {_currentFarmer?.TenNongTrai}");
            // NavigationService.Navigate(new QRManagementPage(_currentFarmer.ID_NongDan));
        }

        private void Settings_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show($"Mở cài đặt cho nông trại: {_currentFarmer?.TenNongTrai}");
            // NavigationService.Navigate(new SettingsPage(_currentFarmer));
        }

        private void ProcessOrder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var button = sender as Button;
                var order = button?.DataContext as Order;

                if (order != null && _currentFarmer != null)
                {
                    // Navigate to Order Management page with filter for pending orders
                    var orderManagementPage = new Views.OrderManagement.FarmerOrderManagement();

                    // Set initial filter to pending orders
                    orderManagementPage.Loaded += (s, args) =>
                    {
                        // This will be handled in the OrderManagement page constructor
                        orderManagementPage.SetInitialFilter("cho_xac_nhan");
                    };

                    NavigationService.Navigate(orderManagementPage);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi xử lý đơn hàng: {ex.Message}", "Lỗi");
            }
        }

        private void ViewAllOrders_Click(object sender, RoutedEventArgs e)
        { 
            try
            {
                if (_currentFarmer == null)
                {
                    MessageBox.Show("Không tìm thấy thông tin nông dân!", "Lỗi");
                    return;
                }
                var orderManagementPage = new Views.OrderManagement.FarmerOrderManagement();
                NavigationService.Navigate(orderManagementPage);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi mở trang quản lý đơn hàng: {ex.Message}", "Lỗi");
            }
        }

        private void RefreshData_Click(object sender, RoutedEventArgs e)
        {
            LoadFarmerData();
            UpdateDashboardStats();
            MessageBox.Show("Đã cập nhật dữ liệu!", "Thông báo");
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Bạn có chắc chắn muốn đăng xuất?", "Xác nhận đăng xuất",
                                       MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                NavigateToLogin();
            }
        }
    }

    public class Order
    {
        public string ProductName { get; set; }
        public string CustomerInfo { get; set; }
        public string Quantity { get; set; }
        public string OrderDate { get; set; }
        public string Status { get; set; }
    }

    public class TopProduct
    {
        public string DisplayText { get; set; }
        public decimal TotalQuantity { get; set; }
    }
}