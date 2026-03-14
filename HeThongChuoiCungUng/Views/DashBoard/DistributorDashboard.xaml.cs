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
    public partial class DistributorDashboard : Page
    {
        public ObservableCollection<Delivery> TodayDeliveries { get; set; }

        private NhaPhanPhoi _currentDistributor;
        private NguoiDung _currentUser;

        public DistributorDashboard()
        {
            InitializeComponent();
            TodayDeliveries = new ObservableCollection<Delivery>();
            Loaded += DistributorDashboard_Loaded;
        }

        private void DistributorDashboard_Loaded(object sender, RoutedEventArgs e)
        {
            LoadDistributorData();
            UpdateDashboardStats();
        }

        private void LoadDistributorData()
        {
            try
            {
                _currentUser = UserSessionClass.CurrentUser;
                _currentDistributor = UserSessionClass.CurrentDistributor;

                if (_currentUser == null || _currentDistributor == null || UserSessionClass.CurrentUserRole != UserRole.NhaPhanPhoi)
                {
                    MessageBox.Show("Vui lòng đăng nhập với vai trò Nhà Phân Phối!", "Thông báo");
                    NavigateToLogin();
                    return;
                }

                RefreshDistributorDataFromDB();

                if (_currentDistributor != null)
                {
                    txtWelcome.Text = $"{UserSessionClass.CurrentUserName} - {_currentDistributor.TenCongTy}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải dữ liệu nhà phân phối: {ex.Message}", "Lỗi",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshDistributorDataFromDB()
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    var refreshedUser = db.NguoiDungs.FirstOrDefault(u => u.ID_User == _currentUser.ID_User);
                    if (refreshedUser != null)
                        _currentUser = refreshedUser;

                    var refreshedDistributor = db.NhaPhanPhois.FirstOrDefault(pp => pp.ID_User == _currentUser.ID_User);
                    if (refreshedDistributor != null)
                        _currentDistributor = refreshedDistributor;

                    UserSessionClass.SetUserSession(_currentUser, _currentDistributor);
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
                    if (_currentDistributor == null) return;

                    // ⏰ Hiển thị thời gian & thông tin xe
                    txtDateTime.Text = $"🕒 {DateTime.Now:dd/MM/yyyy HH:mm}";
                    txtVehicle.Text = "🚛 Xe 51B-123.45";
                    txtLicensePlate.Text = "51B-123.45";

                    // 📦 Đếm số đơn hàng cần giao hôm nay
                    var today = DateTime.Today;
                    var tomorrow = today.AddDays(1);

                    int todayDeliveriesCount = db.DonHangs
                        .Where(dh => dh.ID_NhaPhanPhoi == _currentDistributor.ID_NhaPhanPhoi &&
                                     dh.NgayGiaoDuKien.HasValue &&
                                     dh.NgayGiaoDuKien.Value >= today &&
                                     dh.NgayGiaoDuKien.Value < tomorrow &&
                                     (dh.TrangThai == "da_duyet" || dh.TrangThai == "dang_giao"))
                        .Count();
                    txtTodayDeliveries.Text = todayDeliveriesCount.ToString();

                    // 🚛 Đếm số đơn đang vận chuyển
                    int inTransitCount = db.DonHangs
                        .Where(dh => dh.ID_NhaPhanPhoi == _currentDistributor.ID_NhaPhanPhoi &&
                                     dh.TrangThai == "dang_giao")
                        .Count();
                    txtInTransit.Text = inTransitCount.ToString();

                    // ✅ Đếm số đơn đã giao tháng này
                    var currentMonth = DateTime.Now.Month;
                    var currentYear = DateTime.Now.Year;
                    DateTime startOfMonth = new DateTime(currentYear, currentMonth, 1);
                    DateTime startOfNextMonth = startOfMonth.AddMonths(1);

                    int completedThisMonth = db.DonHangs
                        .Where(dh => dh.ID_NhaPhanPhoi == _currentDistributor.ID_NhaPhanPhoi &&
                                     dh.TrangThai == "hoan_thanh" &&
                                     dh.NgayGiaoThucTe.HasValue &&
                                     dh.NgayGiaoThucTe.Value >= startOfMonth &&
                                     dh.NgayGiaoThucTe.Value < startOfNextMonth)
                        .Count();
                    txtCompletedThisMonth.Text = completedThisMonth.ToString();

                    // 🎯 Mục tiêu giao hàng tháng
                    double monthlyTarget = 60;
                    double progress = (double)completedThisMonth / monthlyTarget * 100;
                    pbMonthlyTarget.Value = Math.Min(progress, 100);

                    // 💰 Tính thu nhập tháng (giả lập: mỗi đơn 180,000đ)
                    decimal monthlyIncome = completedThisMonth * 180000;
                    txtMonthlyIncome.Text = $"{(monthlyIncome / 1_000_000):N1}M";
                    txtIncomeMonth.Text = $"Tháng {currentMonth}/{currentYear}";

                    // 🗺️ Thông tin tuyến đường
                    txtRouteInfo.Text = "Quận Hải Châu → Quận Sơn Trà";
                    txtRouteDistance.Text = $"Tổng: ~{todayDeliveriesCount * 5}km, {todayDeliveriesCount} điểm dừng";

                    // ⚠️ Đơn gấp
                    int urgentDeliveries = Math.Max(1, todayDeliveriesCount / 4);
                    txtUrgentDeliveries.Text = $"({urgentDeliveries} đơn gấp)";

                    // 📋 Tải danh sách giao hàng hôm nay
                    LoadTodayDeliveries(db, today, tomorrow);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi cập nhật thống kê: {ex.Message}", "Lỗi");
                LoadSampleData();
            }
        }

        private void LoadTodayDeliveries(DBHeThongEntities db, DateTime today, DateTime tomorrow)
        {
            try
            {
                var todayDeliveriesQuery = db.DonHangs
                    .Where(dh => dh.ID_NhaPhanPhoi == _currentDistributor.ID_NhaPhanPhoi &&
                                 dh.NgayGiaoDuKien.HasValue &&
                                 dh.NgayGiaoDuKien.Value >= today &&
                                 dh.NgayGiaoDuKien.Value < tomorrow)
                    .OrderBy(dh => dh.NgayGiaoDuKien)
                    .Take(5)
                    .ToList()
                    .Select(dh => new Delivery
                    {
                        CustomerName = dh.NhaHang?.TenNhaHang ?? "Khách hàng không rõ",
                        Address = dh.NhaHang?.DiaChi ?? "Địa chỉ không rõ",
                        TimeSlot = dh.NgayGiaoDuKien?.ToString("HH:mm") ?? "N/A",
                        Products = GetProductsSummary(db, dh.ID_DonHang),
                        Status = GetStatusDisplay(dh.TrangThai)
                    })
                    .ToList();

                TodayDeliveries = new ObservableCollection<Delivery>(todayDeliveriesQuery);
                lvTodayDeliveries.ItemsSource = TodayDeliveries;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải danh sách giao hàng: {ex.Message}", "Lỗi");
                LoadSampleDeliveries();
            }
        }

        private string GetProductsSummary(DBHeThongEntities db, string orderId)
        {
            try
            {
                var products = db.ChiTietDonHangs
                    .Where(ct => ct.ID_DonHang == orderId)
                    .Take(2)
                    .Select(ct => ct.SanPham != null ? ct.SanPham.TenSanPham : "SP không rõ")
                    .ToList();

                var totalCount = db.ChiTietDonHangs.Count(ct => ct.ID_DonHang == orderId);

                return string.Join(", ", products) + (totalCount > 2 ? "..." : "");
            }
            catch
            {
                return "SP không xác định";
            }
        }

        private void LoadSampleData()
        {
            txtTodayDeliveries.Text = "5";
            txtInTransit.Text = "2";
            txtCompletedThisMonth.Text = "38";
            txtMonthlyIncome.Text = "6.8M";
            LoadSampleDeliveries();
        }

        private void LoadSampleDeliveries()
        {
            TodayDeliveries = new ObservableCollection<Delivery>
            {
                new Delivery {
                    CustomerName = "Nhà hàng ABC",
                    Address = "123 Nguyễn Văn Linh",
                    TimeSlot = "08:00",
                    Products = "Rau muống, Cà chua",
                    Status = "Chờ xác nhận"
                },
                new Delivery {
                    CustomerName = "Quán ăn XYZ",
                    Address = "456 Trần Phú",
                    TimeSlot = "09:30",
                    Products = "Thịt heo, Rau cải",
                    Status = "Đang vận chuyển"
                },
                new Delivery {
                    CustomerName = "Nhà hàng Sea Food",
                    Address = "789 Hải Phòng",
                    TimeSlot = "11:00",
                    Products = "Cá, Tôm, Mực",
                    Status = "Chờ xác nhận"
                }
            };
            lvTodayDeliveries.ItemsSource = TodayDeliveries;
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

        private string GetStatusDisplay(string status)
        {
            if (string.IsNullOrEmpty(status))
                return "Không xác định";

            switch (status)
            {
                case "cho_xac_nhan":
                    return "Chờ xác nhận";
                case "da_duyet":
                    return "Đã duyệt";
                case "dang_giao":
                    return "Đang vận chuyển";
                case "hoan_thanh":
                    return "Đã giao";
                case "da_huy":
                    return "Đã hủy";
                default:
                    return status;
            }
        }

        // ==================== EVENT HANDLERS ====================

        private void ScheduleDeliveries_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_currentDistributor == null)
                {
                    MessageBox.Show("Không tìm thấy thông tin nhà phân phối!", "Lỗi");
                    return;
                }
                NavigationService.Navigate(new Views.OrderManagement.DistributorOrderManagement());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi mở lịch giao hàng: {ex.Message}", "Lỗi");
            }
        }

        private void TrackDeliveries_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_currentDistributor == null)
                {
                    MessageBox.Show("Không tìm thấy thông tin nhà phân phối!", "Lỗi");
                    return;
                }
                var trackingPage = new Views.Tracking.DeliveryTrackingPage(_currentDistributor.ID_NhaPhanPhoi);
                NavigationService.Navigate(trackingPage);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi mở theo dõi giao hàng: {ex.Message}", "Lỗi");
            }
        }

        private void SearchProducts_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_currentDistributor == null)
                {
                    MessageBox.Show("Không tìm thấy thông tin nhà phân phối!", "Lỗi");
                    return;
                }

                // 👉 Chuyển đến trang tìm sản phẩm (tùy bạn đã có trang SearchProductsPage hay chưa)
                var searchPage = new Views.Products.ProductSearchPage(_currentDistributor.ID_NhaPhanPhoi);
                NavigationService.Navigate(searchPage);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tìm sản phẩm: {ex.Message}", "Lỗi");
            }
        }


        private void ViewIncomeDetails_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_currentDistributor == null)
                {
                    MessageBox.Show("Không tìm thấy thông tin nhà phân phối!", "Lỗi");
                    return;
                }

                // Tính toán thu nhập từ database
                using (var db = new DBHeThongEntities())
                {
                    var currentMonth = DateTime.Now.Month;
                    var currentYear = DateTime.Now.Year;
                    DateTime startOfMonth = new DateTime(currentYear, currentMonth, 1);
                    DateTime startOfNextMonth = startOfMonth.AddMonths(1);

                    var completedOrders = db.DonHangs
                        .Where(dh => dh.ID_NhaPhanPhoi == _currentDistributor.ID_NhaPhanPhoi &&
                                     dh.TrangThai == "hoan_thanh" &&
                                     dh.NgayGiaoThucTe.HasValue &&
                                     dh.NgayGiaoThucTe.Value >= startOfMonth &&
                                     dh.NgayGiaoThucTe.Value < startOfNextMonth)
                        .ToList();

                    decimal totalIncome = completedOrders.Count * 180000; // 180k/đơn
                    int orderCount = completedOrders.Count;

                    string report = $"BÁO CÁO THU NHẬP THÁNG {currentMonth}/{currentYear}\n\n" +
                                  $"Tổng đơn hàng hoàn thành: {orderCount} đơn\n" +
                                  $"Thu nhập mỗi đơn: 180,000đ\n" +
                                  $"Tổng thu nhập: {totalIncome:N0}đ\n\n" +
                                  $"Chi tiết:\n";

                    foreach (var order in completedOrders.Take(5))
                    {
                        report += $"- {order.ID_DonHang}: {order.NgayGiaoThucTe?.ToString("dd/MM/yyyy")} - 180,000đ\n";
                    }

                    if (completedOrders.Count > 5)
                        report += $"... và {completedOrders.Count - 5} đơn khác";

                    MessageBox.Show(report, "Chi tiết thu nhập",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi xem thu nhập: {ex.Message}", "Lỗi");
            }
        }

        private void PlaceNewOrder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_currentDistributor == null)
                {
                    MessageBox.Show("Không tìm thấy thông tin nhà phân phối!", "Lỗi");
                    return;
                }
                var orderPage = new Views.OrderManagement.CreateOrderPage(_currentDistributor.ID_NhaPhanPhoi);
                NavigationService.Navigate(orderPage);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi mở đặt hàng mới: {ex.Message}", "Lỗi");
            }
        }

        private void ScanQR_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var scanPage = new Views.QRCode.ScanQRPage();
                NavigationService.Navigate(scanPage);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi mở scan QR: {ex.Message}", "Lỗi");
            }
        }

        private void ManageVehicles_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_currentDistributor == null)
                {
                    MessageBox.Show("Không tìm thấy thông tin nhà phân phối!", "Lỗi");
                    return;
                }
                var vehiclePage = new Views.Vehicles.VehicleManagementPage(_currentDistributor.ID_NhaPhanPhoi);
                NavigationService.Navigate(vehiclePage);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi mở quản lý xe: {ex.Message}", "Lỗi");
            }
        }

        private void ScanDelivery_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var button = sender as Button;
                var delivery = button?.DataContext as Delivery;

                if (delivery != null)
                {
                    var scanPage = new Views.QRCode.ScanQRPage();
                    NavigationService.Navigate(scanPage);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi scan giao hàng: {ex.Message}", "Lỗi");
            }
        }

        private void ViewFullSchedule_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_currentDistributor == null)
                {
                    MessageBox.Show("Không tìm thấy thông tin nhà phân phối!", "Lỗi");
                    return;
                }
                var schedulePage = new Views.Schedule.DeliverySchedulePage(_currentDistributor.ID_NhaPhanPhoi);
                NavigationService.Navigate(schedulePage);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi mở lịch trình đầy đủ: {ex.Message}", "Lỗi");
            }
        }

        private void ViewVehicleDetails_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_currentDistributor == null)
                {
                    MessageBox.Show("Không tìm thấy thông tin nhà phân phối!", "Lỗi");
                    return;
                }
                var vehicleDetailPage = new Views.Vehicles.VehicleDetailPage("51B-123.45");
                NavigationService.Navigate(vehicleDetailPage);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi mở chi tiết xe: {ex.Message}", "Lỗi");
            }
        }

        private void RefreshData_Click(object sender, RoutedEventArgs e)
        {
            LoadDistributorData();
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

    public class Delivery
    {
        public string CustomerName { get; set; }
        public string Address { get; set; }
        public string TimeSlot { get; set; }
        public string Products { get; set; }
        public string Status { get; set; }
    }
}