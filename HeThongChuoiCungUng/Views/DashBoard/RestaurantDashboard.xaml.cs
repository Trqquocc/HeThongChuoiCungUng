using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HeThongChuoiCungUng.Data; // Sửa tên namespace nếu cần
using UserSessionClass = HeThongChuoiCungUng.Data.UserSession;
using System.Data.Entity;

namespace HeThongChuoiCungUng.Views.DashBoard
{
    public partial class RestaurantDashboard : Page
    {
        public ObservableCollection<InventoryAlert> InventoryAlerts { get; set; }

        private NhaHang _currentRestaurant;
        private NguoiDung _currentUser;

        public RestaurantDashboard()
        {
            InitializeComponent();
            InventoryAlerts = new ObservableCollection<InventoryAlert>();
            this.DataContext = this;
            Loaded += RestaurantDashboard_Loaded;
        }

        private async void RestaurantDashboard_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadRestaurantDataAsync();
            await UpdateDashboardStatsAsync();
        }

        private async Task LoadRestaurantDataAsync()
        {
            try
            {
                _currentUser = UserSessionClass.CurrentUser;
                _currentRestaurant = UserSessionClass.CurrentRestaurant;

                if (_currentUser == null || _currentRestaurant == null || UserSessionClass.CurrentUserRole != UserRole.NhaHang)
                {
                    MessageBox.Show("Vui lòng đăng nhập với vai trò Nhà Hàng!", "Thông báo");
                    NavigateToLogin();
                    return;
                }

                await RefreshRestaurantDataFromDBAsync();

                if (_currentRestaurant != null)
                {
                    txtWelcome.Text = $"{UserSessionClass.CurrentUserName} - {_currentRestaurant.TenNhaHang}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải dữ liệu nhà hàng: {ex.Message}", "Lỗi",
                                MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task RefreshRestaurantDataFromDBAsync()
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    var refreshedUser = await db.NguoiDungs.FirstOrDefaultAsync(u => u.ID_User == _currentUser.ID_User);
                    if (refreshedUser != null)
                        _currentUser = refreshedUser;

                    var refreshedRestaurant = await db.NhaHangs.FirstOrDefaultAsync(nh => nh.ID_User == _currentUser.ID_User);
                    if (refreshedRestaurant != null)
                        _currentRestaurant = refreshedRestaurant;

                    UserSessionClass.SetUserSession(_currentUser, _currentRestaurant);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi refresh dữ liệu: {ex.Message}", "Lỗi");
            }
        }

        private async Task UpdateDashboardStatsAsync()
        {
            try
            {
                if (_currentRestaurant == null) return;

                using (var db = new DBHeThongEntities())
                {
                    // ⏰ Hiển thị thời gian & thông tin menu
                    txtDateTime.Text = $"🕒 {DateTime.Now:dd/MM/yyyy HH:mm}";
                    // Giả định không có bảng Menu, sử dụng số lượng sản phẩm từ ChiTietDonHang làm đại diện
                    int menuCount = await db.ChiTietDonHangs
                        .Where(ctdh => ctdh.DonHang.ID_NhaHang == _currentRestaurant.ID_NhaHang)
                        .Select(ctdh => ctdh.ID_SanPham).Distinct().CountAsync();
                    txtTodayMenu.Text = $"🍽️ {menuCount} món đang phục vụ";

                    // 📦 Đếm số đơn hàng đang xử lý
                    int processingOrders = await db.DonHangs
                        .Where(dh => dh.ID_NhaHang == _currentRestaurant.ID_NhaHang &&
                                    (dh.TrangThai == "cho_xac_nhan" || dh.TrangThai == "dang_van_chuyen"))
                        .CountAsync();
                    txtProcessingOrders.Text = processingOrders.ToString();

                    // ⚠️ Đếm số nguyên liệu sắp hết (giả định dựa trên số lượng trong ChiTietDonHang)
                    int lowStockItems = await GetLowStockItemsCountAsync(db);
                    txtLowStockItems.Text = lowStockItems.ToString();
                    txtCriticalItems.Text = $"({lowStockItems} món sắp hết)";

                    // 💰 Tính chi tiêu tháng này
                    var currentMonth = DateTime.Now.Month;
                    var currentYear = DateTime.Now.Year;
                    decimal monthlySpending = await db.DonHangs
                        .Where(dh => dh.ID_NhaHang == _currentRestaurant.ID_NhaHang &&
                                    dh.TrangThai == "da_giao" &&
                                    dh.NgayGiaoThucTe.HasValue &&
                                    dh.NgayGiaoThucTe.Value.Month == currentMonth &&
                                    dh.NgayGiaoThucTe.Value.Year == currentYear)
                        .SumAsync(dh => (decimal?)dh.TongTien) ?? 0;
                    txtMonthlySpending.Text = $"{(monthlySpending / 1_000_000):N1}M";

                    // 🎯 Ngân sách (giả lập)
                    double budget = 25_000_000;
                    double progress = (double)monthlySpending / budget * 100;
                   // pbBudget.Value = Math.Min(progress, 100);

                    // ⭐ Nhà cung cấp tốt nhất (dựa trên trung bình đánh giá từ DanhGia, nếu có)
                    var topSupplier = await GetTopSupplierAsync(db);
                    txtTopSupplier.Text = topSupplier?.TenNongTrai ?? "Chưa có đánh giá";

                    // 🍽️ Món đặc biệt hôm nay (dựa trên sản phẩm phổ biến)
                    await SetTodaysSpecialAsync(db);

                    // 📊 Tải cảnh báo tồn kho
                    await LoadInventoryAlertsAsync(db);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi cập nhật thống kê: {ex.Message}", "Lỗi");
                LoadSampleData();
            }
        }

        private async Task<int> GetLowStockItemsCountAsync(DBHeThongEntities db)
        {
            // Giả định: Số lượng thấp dựa trên tổng SoLuong trong ChiTietDonHang nhỏ hơn ngưỡng (giả lập 5 đơn vị)
            const decimal threshold = 5m;
            return await db.ChiTietDonHangs
                .Where(ctdh => ctdh.DonHang.ID_NhaHang == _currentRestaurant.ID_NhaHang &&
                              ctdh.SoLuong.HasValue && ctdh.SoLuong < threshold)
                .Select(ctdh => ctdh.ID_SanPham).Distinct().CountAsync();
        }

        private async Task<NongDan> GetTopSupplierAsync(DBHeThongEntities db)
        {
            // Giả định: DanhGiaTrungBinh được tính từ bảng DanhGia (chưa có trong tài liệu, dùng giả lập)
            var topSupplier = await db.NongDans
                .OrderByDescending(nd => nd.DanhGiaTrungBinh ?? 0) // Giả định trường DanhGiaTrungBinh
                .FirstOrDefaultAsync();
            return topSupplier;
        }

        private async Task SetTodaysSpecialAsync(DBHeThongEntities db)
        {
            // Lấy sản phẩm phổ biến nhất dựa trên số lượng trong ChiTietDonHang
            var topProduct = await db.ChiTietDonHangs
                .Where(ctdh => ctdh.DonHang.ID_NhaHang == _currentRestaurant.ID_NhaHang)
                .GroupBy(ctdh => ctdh.ID_SanPham)
                .Select(g => new { ID_SanPham = g.Key, TotalQuantity = g.Sum(x => x.SoLuong ?? 0) })
                .OrderByDescending(x => x.TotalQuantity)
                .FirstOrDefaultAsync();

            if (topProduct != null)
            {
                var product = await db.SanPhams.FindAsync(topProduct.ID_SanPham);
                if (product != null)
                {
                    txtTodaySpecial.Text = product.TenSanPham ?? "Món đặc biệt";
                    txtSpecialIngredients.Text = "Nguyên liệu: " + (product.MoTa ?? "Chưa có thông tin");
                }
            }
            else
            {
                // Giả lập nếu không có dữ liệu
                string[] specials = { "Cá Thu Sốt Cam", "Tôm Hùm Nướng", "Mực Xào Sa Tế" };
                Random rnd = new Random();
                txtTodaySpecial.Text = specials[rnd.Next(specials.Length)];
                txtSpecialIngredients.Text = "Nguyên liệu: Chưa xác định";
            }
        }

        private async Task LoadInventoryAlertsAsync(DBHeThongEntities db)
        {
            try
            {
                // Bước 1: Lấy dữ liệu thô từ database trước
                var rawData = await db.ChiTietDonHangs
                    .Where(ctdh => ctdh.DonHang.ID_NhaHang == _currentRestaurant.ID_NhaHang)
                    .Include(ctdh => ctdh.SanPham)
                    .Include(ctdh => ctdh.NongDan)
                    .Include(ctdh => ctdh.DonHang)
                    .Select(ctdh => new
                    {
                        ID_SanPham = ctdh.ID_SanPham,
                        ID_NongDan = ctdh.ID_NongDan,
                        SoLuong = ctdh.SoLuong ?? 0,
                        TenSanPham = ctdh.SanPham.TenSanPham,
                        TenNongTrai = ctdh.NongDan.TenNongTrai,
                        NgayDatHang = ctdh.DonHang.NgayDatHang
                    })
                    .ToListAsync();

                // Bước 2: Xử lý logic trong memory
                var groupedData = rawData
                    .GroupBy(x => new { x.ID_SanPham, x.ID_NongDan })
                    .Select(g => new
                    {
                        ID_SanPham = g.Key.ID_SanPham,
                        ID_NongDan = g.Key.ID_NongDan,
                        TotalQuantity = g.Sum(x => x.SoLuong),
                        LastOrderDate = g.Max(x => x.NgayDatHang),
                        TenSanPham = g.First().TenSanPham,
                        TenNongTrai = g.First().TenNongTrai
                    })
                    .ToList();

                // Bước 3: Tạo InventoryAlert objects
                var alerts = groupedData.Select(item => new InventoryAlert
                {
                    IngredientName = item.TenSanPham ?? "Không rõ",
                    Supplier = item.TenNongTrai ?? "Không rõ",
                    StockLevel = $"{item.TotalQuantity}kg",
                    Status = GetStockStatusText(item.TotalQuantity),
                    LastOrderDate = item.LastOrderDate?.ToString("dd/MM/yyyy") ?? "Chưa rõ",
                    StockStatus = GetStockStatusEnum(item.TotalQuantity)
                }).ToList();

                // Bước 4: Cập nhật UI
                InventoryAlerts = new ObservableCollection<InventoryAlert>(alerts);

                // Đảm bảo cập nhật UI trên UI thread
                Application.Current.Dispatcher.Invoke(() =>
                {
                    lvInventoryAlerts.ItemsSource = InventoryAlerts;
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải cảnh báo tồn kho: {ex.Message}", "Lỗi");
                LoadSampleAlerts();
            }
        }

        // Helper methods để tách logic
        private string GetStockStatusText(decimal totalQuantity)
        {
            if (totalQuantity < 5) return "Sắp hết";
            if (totalQuantity < 10) return "Còn ít";
            return "Đủ dùng";
        }

        private StockStatus GetStockStatusEnum(decimal totalQuantity)
        {
            if (totalQuantity < 5) return StockStatus.Low;
            if (totalQuantity < 10) return StockStatus.Normal;
            return StockStatus.Good;
        }

        private T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null) return null;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T result)
                    return result;
                var descendant = FindVisualChild<T>(child);
                if (descendant != null)
                    return descendant;
            }
            return null;
        }

        private void LoadSampleData()
        {
            // Dữ liệu mẫu khi không kết nối được database
            txtProcessingOrders.Text = "2";
            txtLowStockItems.Text = "3";
            txtMonthlySpending.Text = "12.5M";
            txtTopSupplier.Text = "Nông trại Xanh";
            LoadSampleAlerts();
        }

        private void LoadSampleAlerts()
        {
            InventoryAlerts = new ObservableCollection<InventoryAlert>
            {
                new InventoryAlert {
                    IngredientName = "Cá Ngừ",
                    Supplier = "Nhà cung cấp A",
                    StockLevel = "3kg",
                    Status = "Sắp hết",
                    LastOrderDate = "15/12/2024",
                    StockStatus = StockStatus.Low
                },
                new InventoryAlert {
                    IngredientName = "Tôm Thẻ",
                    Supplier = "Nhà cung cấp B",
                    StockLevel = "6kg",
                    Status = "Còn ít",
                    LastOrderDate = "14/12/2024",
                    StockStatus = StockStatus.Normal
                }
            };
            lvInventoryAlerts.ItemsSource = InventoryAlerts;
        }

        // === CÁC SỰ KIỆN XỬ LÝ ===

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

        private void TrackOrders_Click(object sender, RoutedEventArgs e)
        {
            if (_currentRestaurant == null)
            {
                MessageBox.Show("Không tìm thấy thông tin nhà hàng.", "Lỗi");
                return;
            }
            // NavigationService.Navigate(new OrderTrackingPage(_currentRestaurant.ID_NhaHang));
            MessageBox.Show("Hiển thị thông tin nhà hàng.", "Thông báo");
        }

        private void CheckInventory_Click(object sender, RoutedEventArgs e)
        {
            if (_currentRestaurant == null)
            {
                MessageBox.Show("Không tìm thấy thông tin nhà hàng.", "Lỗi");
                return;
            }
            //  NavigationService.Navigate(new InventoryPage(_currentRestaurant.ID_NhaHang));
            MessageBox.Show("Hiển thị thông tin nhà hàng.", "Thông báo");
        }

        private void RateSupplier_Click(object sender, RoutedEventArgs e)
        {
            if (_currentRestaurant == null)
            {
                MessageBox.Show("Không tìm thấy thông tin nhà hàng.", "Lỗi");
                return;
            }
            // NavigationService.Navigate(new SupplierRatingPage(_currentRestaurant.ID_NhaHang));
            MessageBox.Show("Hiển thị thông tin nhà hàng.", "Thông báo");
        }

        private void ShopIngredients_Click(object sender, RoutedEventArgs e)
        {
            if (_currentRestaurant == null)
            {
                MessageBox.Show("Không tìm thấy thông tin nhà hàng.", "Lỗi");
                return;
            }
            // NavigationService.Navigate(new IngredientShopPage(_currentRestaurant.ID_NhaHang));
            MessageBox.Show("Hiển thị thông tin nhà hàng.", "Thông báo");
        }

        private void ManageMenu_Click(object sender, RoutedEventArgs e)
        {
            if (_currentRestaurant == null)
            {
                MessageBox.Show("Không tìm thấy thông tin nhà hàng.", "Lỗi");
                return;
            }
            //NavigationService.Navigate(new MenuManagementPage(_currentRestaurant.ID_NhaHang));
            MessageBox.Show("Hiển thị thông tin nhà hàng.", "Thông báo");
        }

        private void ScanReceive_Click(object sender, RoutedEventArgs e)
        {
            if (_currentRestaurant == null)
            {
                MessageBox.Show("Không tìm thấy thông tin nhà hàng.", "Lỗi");
                return;
            }
            // NavigationService.Navigate(new QRReceivePage(_currentRestaurant.ID_NhaHang));
            MessageBox.Show("Hiển thị thông tin nhà hàng.", "Thông báo");
        }

        private void OrderIngredient_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var alert = button?.DataContext as InventoryAlert;
            if (alert == null)
            {
                MessageBox.Show("Không tìm thấy thông tin nguyên liệu.", "Lỗi");
                return;
            }
            if (_currentRestaurant == null)
            {
                MessageBox.Show("Không tìm thấy thông tin nhà hàng.", "Lỗi");
                return;
            }
            // NavigationService.Navigate(new OrderPage(alert.IngredientName, alert.Supplier, _currentRestaurant.ID_NhaHang));
            MessageBox.Show("Hiển thị thông tin nhà hàng.", "Thông báo");
        }

        private void ViewFullInventory_Click(object sender, RoutedEventArgs e)
        {
            if (_currentRestaurant == null)
            {
                MessageBox.Show("Không tìm thấy thông tin nhà hàng.", "Lỗi");
                return;
            }
            MessageBox.Show("Hiển thị thông tin nhà hàng.", "Thông báo");
            // NavigationService.Navigate(new FullInventoryPage(_currentRestaurant.ID_NhaHang));
        }

        private void AnalyzeMenu_Click(object sender, RoutedEventArgs e)
        {
            if (_currentRestaurant == null)
            {
                MessageBox.Show("Không tìm thấy thông tin nhà hàng.", "Lỗi");
                return;
            }
            // NavigationService.Navigate(new MenuAnalysisPage(_currentRestaurant.ID_NhaHang));
            MessageBox.Show("Hiển thị thông tin nhà hàng.", "Thông báo");
        }

        private void FindNewSupplier_Click(object sender, RoutedEventArgs e)
        {
            if (_currentRestaurant == null)
            {
                MessageBox.Show("Không tìm thấy thông tin nhà hàng.", "Lỗi");
                return;
            }
            // NavigationService.Navigate(new SupplierSearchPage(_currentRestaurant.ID_NhaHang));
            MessageBox.Show("Hiển thị thông tin nhà hàng.", "Thông báo");
        }

        private async void RefreshData_Click(object sender, RoutedEventArgs e)
        {
            await LoadRestaurantDataAsync();
            await UpdateDashboardStatsAsync();
            MessageBox.Show("Dữ liệu đã được làm mới!", "Thông báo");
        }
    }

    // Định nghĩa các lớp cần thiết
    public class InventoryAlert
    {
        public string IngredientName { get; set; }
        public string Supplier { get; set; }
        public string StockLevel { get; set; }
        public string Status { get; set; }
        public string LastOrderDate { get; set; }
        public StockStatus StockStatus { get; set; }
    }

    public enum StockStatus
    {
        Low,
        Normal,
        Good
    }
}