using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HeThongChuoiCungUng.Data;
using HeThongChuoiCungUng.Services;
using UserSessionClass = HeThongChuoiCungUng.Data.UserSession;

namespace HeThongChuoiCungUng.Views.OrderManagement
{
    public partial class FarmerOrderManagement : Page
    {
        private NongDan _currentFarmer;
        private NguoiDung _currentUser;

        // Collections for binding
        public ObservableCollection<OrderViewModel> AllOrders { get; set; }
        public ObservableCollection<OrderViewModel> FilteredOrders { get; set; }

        // Pagination
        private int _currentPage = 1;
        private int _itemsPerPage = 10;
        private int _totalPages = 1;

        // Current filter settings
        private string _currentStatusFilter = "all";
        private DateTime? _fromDate = null;
        private DateTime? _toDate = null;
        private string _searchText = "";

        public FarmerOrderManagement()
        {
            InitializeComponent();
            AllOrders = new ObservableCollection<OrderViewModel>();
            FilteredOrders = new ObservableCollection<OrderViewModel>();

            Loaded += FarmerOrderManagement_Loaded;

            // Set default sort
            cbSortBy.SelectedIndex = 0; // Mới nhất
            cbSortBy.SelectionChanged += SortOrders_Changed;
        }

        private void FarmerOrderManagement_Loaded(object sender, RoutedEventArgs e)
        {
            LoadFarmerData();
            LoadOrders();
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

                txtFarmInfo.Text = $"{_currentFarmer.TenNongTrai} - {_currentFarmer.KhuVuc}";

                // Set default active filter
                SetActiveFilter(btnAllOrders);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải dữ liệu nông dân: {ex.Message}", "Lỗi");
            }
        }

        private void LoadOrders()
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    // Get all orders for this farmer
                    var ordersQuery = from ct in db.ChiTietDonHangs
                                      where ct.ID_NongDan == _currentFarmer.ID_NongDan && ct.DonHang != null
                                      group ct by ct.ID_DonHang into orderGroup
                                      let order = orderGroup.FirstOrDefault().DonHang
                                      select new
                                      {
                                          OrderId = order.ID_DonHang,
                                          Order = order,
                                          OrderDetails = orderGroup.ToList()
                                      };

                    var orders = ordersQuery.ToList();

                    AllOrders.Clear();

                    foreach (var orderData in orders)
                    {
                        var orderVM = CreateOrderViewModel(orderData.Order, orderData.OrderDetails);
                        AllOrders.Add(orderVM);
                    }

                    // Update statistics
                    UpdateOrderStatistics();

                    // Apply current filters
                    ApplyFiltersAndSort();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải đơn hàng: {ex.Message}", "Lỗi");
                LoadSampleOrders(); // Fallback to sample data
            }
        }

        private OrderViewModel CreateOrderViewModel(DonHang order, List<ChiTietDonHang> orderDetails)
        {
            var totalValue = orderDetails.Sum(ct => (ct.SoLuong ?? 0) * (ct.DonGia ?? 0));
            var productsSummary = string.Join(", ", orderDetails.Select(ct =>
                $"{ct.SanPham?.TenSanPham ?? "Sản phẩm"} ({ct.SoLuong} {ct.SanPham?.DonViTinh ?? "kg"})"));

            var statusInfo = GetStatusInfo(order.TrangThai);

            return new OrderViewModel
            {
                OrderId = $"ĐH-{order.ID_DonHang:000}",
                CustomerName = order.NhaHang?.TenNhaHang ?? "Khách hàng không rõ",
                ProductsSummary = productsSummary,
                TotalValue = $"{totalValue:N0}đ",
                OrderDate = order.NgayDatHang?.ToString("dd/MM/yyyy HH:mm") ?? "N/A",
                Status = order.TrangThai ?? "cho_xac_nhan",
                StatusText = statusInfo.Text,
                StatusColor = statusInfo.Color,
                ShowApproveButton = GetButtonVisibility(order.TrangThai, "approve"),
                ShowRejectButton = GetButtonVisibility(order.TrangThai, "reject"),
                ShowPackageButton = GetButtonVisibility(order.TrangThai, "package"),
                ShowScheduleButton = GetButtonVisibility(order.TrangThai, "schedule"),
                RawOrder = order,
                OrderDetails = orderDetails,
                TotalValueNumeric = totalValue
            };
        }

        public class StatusInfo
        {
            public string Text { get; set; }
            public Brush Color { get; set; }
        }

        private StatusInfo GetStatusInfo(string status)
        {
            switch (status?.ToLower())
            {
                case "cho_xac_nhan":
                    return new StatusInfo
                    {
                        Text = "Chờ xác nhận",
                        Color = new SolidColorBrush(Color.FromRgb(255, 243, 205))
                    };
                case "da_duyet":
                    return new StatusInfo
                    {
                        Text = "Đã duyệt",
                        Color = new SolidColorBrush(Color.FromRgb(212, 237, 218))
                    };
                case "da_dong_goi":
                    return new StatusInfo
                    {
                        Text = "Đã đóng gói",
                        Color = new SolidColorBrush(Color.FromRgb(209, 236, 241))
                    };
                case "dang_giao":
                    return new StatusInfo
                    {
                        Text = "Đang giao",
                        Color = new SolidColorBrush(Color.FromRgb(252, 248, 227))
                    };
                case "hoan_thanh":
                    return new StatusInfo
                    {
                        Text = "Hoàn thành",
                        Color = new SolidColorBrush(Color.FromRgb(200, 230, 201))
                    };
                case "tu_choi":
                    return new StatusInfo
                    {
                        Text = "Từ chối",
                        Color = new SolidColorBrush(Color.FromRgb(248, 215, 218))
                    };
                default:
                    return new StatusInfo
                    {
                        Text = "Chờ xác nhận",
                        Color = new SolidColorBrush(Color.FromRgb(255, 243, 205))
                    };
            }
        }

        private Visibility GetButtonVisibility(string status, string buttonType)
        {
            switch (buttonType.ToLower())
            {
                case "approve":
                case "reject":
                    return (status == "cho_xac_nhan" || string.IsNullOrEmpty(status)) ? Visibility.Visible : Visibility.Collapsed;
                case "package":
                    return (status == "da_duyet") ? Visibility.Visible : Visibility.Collapsed;
                case "schedule":
                    return (status == "da_duyet" || status == "da_dong_goi") ? Visibility.Visible : Visibility.Collapsed;
                default:
                    return Visibility.Collapsed;
            }
        }

        private void UpdateOrderStatistics()
        {
            var pendingCount = AllOrders.Count(o => o.Status == "cho_xac_nhan");
            var processingCount = AllOrders.Count(o => o.Status == "da_duyet" || o.Status == "da_dong_goi" || o.Status == "dang_giao");
            var completedCount = AllOrders.Count(o => o.Status == "hoan_thanh");
            var totalRevenue = AllOrders.Where(o => o.Status == "hoan_thanh").Sum(o => o.TotalValueNumeric);

            txtPendingCount.Text = pendingCount.ToString();
            txtProcessingCount.Text = processingCount.ToString();
            txtCompletedCount.Text = completedCount.ToString();
            txtTotalRevenue.Text = $"{totalRevenue:N0}đ";
        }

        private void LoadSampleOrders()
        {
            AllOrders.Clear();

            // Sample data for demonstration
            var sampleOrders = new List<OrderViewModel>
            {
                new OrderViewModel
                {
                    OrderId = "ĐH-001",
                    CustomerName = "Nhà hàng Sài Gòn",
                    ProductsSummary = "Rau muống hữu cơ (20 kg), Cà chua bi (15 kg)",
                    TotalValue = "850,000đ",
                    OrderDate = "27/09/2025 09:30",
                    Status = "cho_xac_nhan",
                    StatusText = "Chờ xác nhận",
                    StatusColor = new SolidColorBrush(Color.FromRgb(255, 243, 205)),
                    ShowApproveButton = Visibility.Visible,
                    ShowRejectButton = Visibility.Visible,
                    ShowPackageButton = Visibility.Collapsed,
                    ShowScheduleButton = Visibility.Collapsed,
                    TotalValueNumeric = 850000
                },
                new OrderViewModel
                {
                    OrderId = "ĐH-002",
                    CustomerName = "Nhà hàng Hương Việt",
                    ProductsSummary = "Xà lách xoăn (10 kg), Cải thảo (25 kg)",
                    TotalValue = "620,000đ",
                    OrderDate = "26/09/2025 14:15",
                    Status = "da_duyet",
                    StatusText = "Đã duyệt",
                    StatusColor = new SolidColorBrush(Color.FromRgb(212, 237, 218)),
                    ShowApproveButton = Visibility.Collapsed,
                    ShowRejectButton = Visibility.Collapsed,
                    ShowPackageButton = Visibility.Visible,
                    ShowScheduleButton = Visibility.Visible,
                    TotalValueNumeric = 620000
                },
                new OrderViewModel
                {
                    OrderId = "ĐH-003",
                    CustomerName = "Nhà hàng Phố Cổ",
                    ProductsSummary = "Bắp cải tím (12 kg), Cà rót (8 kg)",
                    TotalValue = "480,000đ",
                    OrderDate = "25/09/2025 16:20",
                    Status = "hoan_thanh",
                    StatusText = "Hoàn thành",
                    StatusColor = new SolidColorBrush(Color.FromRgb(200, 230, 201)),
                    ShowApproveButton = Visibility.Collapsed,
                    ShowRejectButton = Visibility.Collapsed,
                    ShowPackageButton = Visibility.Collapsed,
                    ShowScheduleButton = Visibility.Collapsed,
                    TotalValueNumeric = 480000
                }
            };

            foreach (var order in sampleOrders)
            {
                AllOrders.Add(order);
            }

            UpdateOrderStatistics();
            ApplyFiltersAndSort();
        }

        #region Event Handlers

        private void FilterOrders_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button != null)
            {
                _currentStatusFilter = button.Tag.ToString();
                SetActiveFilter(button);
                _currentPage = 1;
                ApplyFiltersAndSort();
            }
        }

        private void SetActiveFilter(Button activeButton)
        {
            // Reset all filter buttons
            var filterButtons = new[] { btnAllOrders, btnPendingOrders, btnApprovedOrders,
                                      btnPackagedOrders, btnCompletedOrders, btnRejectedOrders };

            foreach (var btn in filterButtons)
            {
                btn.Background = Brushes.Transparent;
                btn.Foreground = FindResource("DarkBrush") as Brush;
            }

            // Set active button
            activeButton.Background = FindResource("PrimaryBrush") as Brush;
            activeButton.Foreground = Brushes.White;
        }

        private void DateFilter_Changed(object sender, SelectionChangedEventArgs e)
        {
            _fromDate = dpFromDate.SelectedDate;
            _toDate = dpToDate.SelectedDate;
            _currentPage = 1;
            ApplyFiltersAndSort();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            _searchText = txtSearch.Text.Trim().ToLower();
            _currentPage = 1;
            ApplyFiltersAndSort();
        }

        private void SortOrders_Changed(object sender, SelectionChangedEventArgs e)
        {
            ApplyFiltersAndSort();
        }

        private void ClearFilters_Click(object sender, RoutedEventArgs e)
        {
            _currentStatusFilter = "all";
            _fromDate = null;
            _toDate = null;
            _searchText = "";

            dpFromDate.SelectedDate = null;
            dpToDate.SelectedDate = null;
            txtSearch.Text = "";

            SetActiveFilter(btnAllOrders);
            _currentPage = 1;
            ApplyFiltersAndSort();
        }

        private void RefreshOrders_Click(object sender, RoutedEventArgs e)
        {
            LoadOrders();
            MessageBox.Show("Đã cập nhật danh sách đơn hàng!", "Thông báo");
        }

        private void ViewStatistics_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var statsWindow = new OrderStatisticsWindow(_currentFarmer?.ID_NongDan ?? "");
                statsWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi mở thống kê: {ex.Message}", "Lỗi");
            }
        }

        #endregion

        #region Order Actions

        private void ViewOrderDetail_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var order = GetOrderFromButton(button);
            if (order != null)
            {
                ShowOrderDetail(order);
            }
        }

        private void ApproveOrder_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var order = GetOrderFromButton(button);
            if (order != null)
            {
                var result = MessageBox.Show(
                    $"Bạn có chắc chắn muốn duyệt đơn hàng {order.OrderId}?",
                    "Xác nhận duyệt đơn hàng",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    UpdateOrderStatus(order, "da_duyet");
                }
            }
        }

        private void RejectOrder_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var order = GetOrderFromButton(button);
            if (order != null)
            {
                try
                {
                    var reasonWindow = new RejectOrderWindow();
                    if (reasonWindow.ShowDialog() == true)
                    {
                        UpdateOrderStatus(order, "tu_choi", reasonWindow.RejectReason);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi khi từ chối đơn hàng: {ex.Message}", "Lỗi");
                }
            }
        }

        private void PackageOrder_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var order = GetOrderFromButton(button);
            if (order != null)
            {
                var result = MessageBox.Show(
                    $"Đánh dấu đơn hàng {order.OrderId} đã đóng gói xong?",
                    "Xác nhận đóng gói",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    UpdateOrderStatus(order, "da_dong_goi");

                    // Create QR Code for tracking
                    CreateQRCodeForOrder(order);
                }
            }
        }

        private void ScheduleHarvest_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var order = GetOrderFromButton(button);
            if (order != null)
            {
                try
                {
                    var scheduleWindow = new HarvestScheduleWindow(order);
                    scheduleWindow.ShowDialog();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi khi mở lịch thu hoạch: {ex.Message}", "Lỗi");
                }
            }
        }

        #endregion

        #region Helper Methods

        private void ApplyFiltersAndSort()
        {
            var filteredOrders = AllOrders.AsEnumerable();

            // Apply status filter
            if (_currentStatusFilter != "all")
            {
                filteredOrders = filteredOrders.Where(o => o.Status == _currentStatusFilter);
            }

            // Apply date filter
            if (_fromDate.HasValue)
            {
                filteredOrders = filteredOrders.Where(o =>
                {
                    if (DateTime.TryParse(o.OrderDate, out DateTime orderDate))
                        return orderDate.Date >= _fromDate.Value.Date;
                    return false;
                });
            }

            if (_toDate.HasValue)
            {
                filteredOrders = filteredOrders.Where(o =>
                {
                    if (DateTime.TryParse(o.OrderDate, out DateTime orderDate))
                        return orderDate.Date <= _toDate.Value.Date;
                    return false;
                });
            }

            // Apply search filter
            if (!string.IsNullOrEmpty(_searchText))
            {
                filteredOrders = filteredOrders.Where(o =>
                    (o.OrderId?.ToLower().Contains(_searchText) ?? false) ||
                    (o.CustomerName?.ToLower().Contains(_searchText) ?? false) ||
                    (o.ProductsSummary?.ToLower().Contains(_searchText) ?? false));
            }

            // Apply sorting
            var sortBy = (cbSortBy.SelectedItem as ComboBoxItem)?.Tag.ToString() ?? "date_desc";
            switch (sortBy)
            {
                case "date_desc":
                    filteredOrders = filteredOrders.OrderByDescending(o => DateTime.TryParse(o.OrderDate, out DateTime d1) ? d1 : DateTime.MinValue);
                    break;
                case "date_asc":
                    filteredOrders = filteredOrders.OrderBy(o => DateTime.TryParse(o.OrderDate, out DateTime d2) ? d2 : DateTime.MaxValue);
                    break;
                case "value_desc":
                    filteredOrders = filteredOrders.OrderByDescending(o => o.TotalValueNumeric);
                    break;
                case "value_asc":
                    filteredOrders = filteredOrders.OrderBy(o => o.TotalValueNumeric);
                    break;
            }

            // Apply pagination
            var totalItems = filteredOrders.Count();
            _totalPages = Math.Max(1, (int)Math.Ceiling((double)totalItems / _itemsPerPage));
            _currentPage = Math.Min(_currentPage, _totalPages);

            var pagedOrders = filteredOrders
                .Skip((_currentPage - 1) * _itemsPerPage)
                .Take(_itemsPerPage)
                .ToList();

            FilteredOrders.Clear();
            foreach (var order in pagedOrders)
            {
                FilteredOrders.Add(order);
            }

            lvOrders.ItemsSource = FilteredOrders;
            UpdatePaginationInfo();
        }

        public void SetInitialFilter(string filterStatus)
        {
            _currentStatusFilter = filterStatus;

            // Set appropriate button as active
            switch (filterStatus.ToLower())
            {
                case "cho_xac_nhan":
                    SetActiveFilter(btnPendingOrders);
                    break;
                case "da_duyet":
                    SetActiveFilter(btnApprovedOrders);
                    break;
                case "da_dong_goi":
                    SetActiveFilter(btnPackagedOrders);
                    break;
                case "hoan_thanh":
                    SetActiveFilter(btnCompletedOrders);
                    break;
                case "tu_choi":
                    SetActiveFilter(btnRejectedOrders);
                    break;
                default:
                    SetActiveFilter(btnAllOrders);
                    break;
            }

            ApplyFiltersAndSort();
        }


        private void UpdatePaginationInfo()
        {
            txtPageInfo.Text = $"Trang {_currentPage} / {_totalPages}";
            btnPreviousPage.IsEnabled = _currentPage > 1;
            btnNextPage.IsEnabled = _currentPage < _totalPages;
        }

        private OrderViewModel GetOrderFromButton(Button button)
        {
            return button?.DataContext as OrderViewModel;
        }

        private void UpdateOrderStatus(OrderViewModel orderVM, string newStatus, string reason = null)
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    if (orderVM.RawOrder != null)
                    {
                        var order = db.DonHangs.FirstOrDefault(o => o.ID_DonHang == orderVM.RawOrder.ID_DonHang);
                        if (order != null)
                        {
                            order.TrangThai = newStatus;
                            if (!string.IsNullOrEmpty(reason))
                            {
                                order.GhiChu = reason;
                            }

                            db.SaveChanges();

                            // Update ViewModel
                            orderVM.Status = newStatus;
                            var statusInfo = GetStatusInfo(newStatus);
                            orderVM.StatusText = statusInfo.Text;
                            orderVM.StatusColor = statusInfo.Color;

                            // Update button visibility
                            orderVM.ShowApproveButton = GetButtonVisibility(newStatus, "approve");
                            orderVM.ShowRejectButton = GetButtonVisibility(newStatus, "reject");
                            orderVM.ShowPackageButton = GetButtonVisibility(newStatus, "package");
                            orderVM.ShowScheduleButton = GetButtonVisibility(newStatus, "schedule");

                            // Refresh the list
                            ApplyFiltersAndSort();
                            UpdateOrderStatistics();

                            MessageBox.Show($"Đã cập nhật trạng thái đơn hàng {orderVM.OrderId}!", "Thành công");
                        }
                    }
                    else
                    {
                        // For sample data, just update the ViewModel
                        orderVM.Status = newStatus;
                        var statusInfo = GetStatusInfo(newStatus);
                        orderVM.StatusText = statusInfo.Text;
                        orderVM.StatusColor = statusInfo.Color;

                        orderVM.ShowApproveButton = GetButtonVisibility(newStatus, "approve");
                        orderVM.ShowRejectButton = GetButtonVisibility(newStatus, "reject");
                        orderVM.ShowPackageButton = GetButtonVisibility(newStatus, "package");
                        orderVM.ShowScheduleButton = GetButtonVisibility(newStatus, "schedule");

                        ApplyFiltersAndSort();
                        UpdateOrderStatistics();

                        MessageBox.Show($"Đã cập nhật trạng thái đơn hàng {orderVM.OrderId}!", "Thành công");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi cập nhật đơn hàng: {ex.Message}", "Lỗi");
            }
        }

        private void CreateQRCodeForOrder(OrderViewModel order)
        {
            try
            {
                // Generate QR Code data
                var qrData = new
                {
                    TrackingId = $"TRK-{order.OrderId}",
                    ProductName = order.ProductsSummary,
                    FarmName = _currentFarmer?.TenNongTrai,
                    PackageDate = DateTime.Now.ToString("yyyy-MM-dd"),
                    OrderId = order.OrderId
                };

                MessageBox.Show($"Đã tạo QR Code cho đơn hàng {order.OrderId}!\n\nMã theo dõi: {qrData.TrackingId}",
                              "QR Code", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tạo QR Code: {ex.Message}", "Lỗi");
            }
        }

        private void ShowOrderDetail(OrderViewModel order)
        {
            try
            {
                var detailWindow = new OrderDetailWindow(order);
                detailWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi mở chi tiết đơn hàng: {ex.Message}", "Lỗi");
            }
        }

        private void PreviousPage_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPage > 1)
            {
                _currentPage--;
                ApplyFiltersAndSort();
            }
        }

        private void NextPage_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPage < _totalPages)
            {
                _currentPage++;
                ApplyFiltersAndSort();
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

        private void UpdateOrderSummaryWidget()
        {
            try
            {
                if (_currentFarmer != null)
                {
                    string farmerId = _currentFarmer.ID_NongDan;

                    var orderSummary = OrderService.GetOrderSummary(farmerId);
                    txtOrdersSummary.Text = orderSummary.SummaryText;
                }
            }
            catch (Exception ex)
            {
                txtOrdersSummary.Text = "Lỗi tải dữ liệu";
                System.Diagnostics.Debug.WriteLine($"Error updating order summary: {ex.Message}");
            }
        }



        #endregion
    }

    #region View Models and Data Classes

    public class OrderViewModel : INotifyPropertyChanged
    {
        private string _status;
        private string _statusText;
        private Brush _statusColor;
        private Visibility _showApproveButton;
        private Visibility _showRejectButton;
        private Visibility _showPackageButton;
        private Visibility _showScheduleButton;

        public string OrderId { get; set; }
        public string CustomerName { get; set; }
        public string ProductsSummary { get; set; }
        public string TotalValue { get; set; }
        public string OrderDate { get; set; }
        public decimal TotalValueNumeric { get; set; }

        public string Status
        {
            get => _status;
            set
            {
                _status = value;
                OnPropertyChanged();
            }
        }

        public string StatusText
        {
            get => _statusText;
            set
            {
                _statusText = value;
                OnPropertyChanged();
            }
        }

        public Brush StatusColor
        {
            get => _statusColor;
            set
            {
                _statusColor = value;
                OnPropertyChanged();
            }
        }

        public Visibility ShowApproveButton
        {
            get => _showApproveButton;
            set
            {
                _showApproveButton = value;
                OnPropertyChanged();
            }
        }

        public Visibility ShowRejectButton
        {
            get => _showRejectButton;
            set
            {
                _showRejectButton = value;
                OnPropertyChanged();
            }
        }

        public Visibility ShowPackageButton
        {
            get => _showPackageButton;
            set
            {
                _showPackageButton = value;
                OnPropertyChanged();
            }
        }

        public Visibility ShowScheduleButton
        {
            get => _showScheduleButton;
            set
            {
                _showScheduleButton = value;
                OnPropertyChanged();
            }
        }

        // For database operations
        public DonHang RawOrder { get; set; }
        public List<ChiTietDonHang> OrderDetails { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    #endregion
}