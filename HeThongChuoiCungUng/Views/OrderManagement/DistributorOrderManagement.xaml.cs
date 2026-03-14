using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HeThongChuoiCungUng.Data;
using UserSessionClass = HeThongChuoiCungUng.Data.UserSession;

namespace HeThongChuoiCungUng.Views.OrderManagement
{
    public partial class DistributorOrderManagement : Page
    {
        private NhaPhanPhoi _currentDistributor;
        private NguoiDung _currentUser;

        public ObservableCollection<DistributorOrderViewModel> AllOrders { get; set; }
        public ObservableCollection<DistributorOrderViewModel> FilteredOrders { get; set; }

        private int _currentPage = 1;
        private int _itemsPerPage = 10;
        private int _totalPages = 1;

        private string _currentStatusFilter = "all";
        private DateTime? _fromDate = null;
        private DateTime? _toDate = null;
        private string _searchText = "";

        public DistributorOrderManagement()
        {
            InitializeComponent();
            AllOrders = new ObservableCollection<DistributorOrderViewModel>();
            FilteredOrders = new ObservableCollection<DistributorOrderViewModel>();

            Loaded += DistributorOrderManagement_Loaded;
            cbSortBy.SelectedIndex = 0;
            cbSortBy.SelectionChanged += SortOrders_Changed;
        }

        private void DistributorOrderManagement_Loaded(object sender, RoutedEventArgs e)
        {
            LoadDistributorData();
            LoadOrders();
        }

        private void LoadDistributorData()
        {
            try
            {
                _currentUser = UserSessionClass.CurrentUser;
                _currentDistributor = UserSessionClass.CurrentDistributor;

                if (_currentUser == null || _currentDistributor == null ||
                    UserSessionClass.CurrentUserRole != UserRole.NhaPhanPhoi)
                {
                    MessageBox.Show("Vui lòng đăng nhập với vai trò Nhà Phân Phối!", "Thông báo");
                    NavigateToLogin();
                    return;
                }

                txtDistributorInfo.Text = $"{_currentDistributor.TenCongTy} - {_currentDistributor.KhuVucHoatDong}";
                SetActiveFilter(btnAllOrders);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải dữ liệu nhà phân phối: {ex.Message}", "Lỗi");
            }
        }

        private void LoadOrders()
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    var ordersQuery = db.DonHangs
                        .Where(dh => dh.ID_NhaPhanPhoi == _currentDistributor.ID_NhaPhanPhoi)
                        .OrderByDescending(dh => dh.NgayDatHang)
                        .ToList();

                    AllOrders.Clear();

                    foreach (var order in ordersQuery)
                    {
                        var orderVM = CreateOrderViewModel(order, db);
                        AllOrders.Add(orderVM);
                    }

                    UpdateOrderStatistics();
                    ApplyFiltersAndSort();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải đơn hàng: {ex.Message}", "Lỗi");
                LoadSampleOrders();
            }
        }

        private DistributorOrderViewModel CreateOrderViewModel(DonHang order, DBHeThongEntities db)
        {
            var productsSummary = GetProductsSummary(db, order.ID_DonHang);
            var pickupAddress = GetPickupAddress(db, order.ID_DonHang);
            var statusInfo = GetStatusInfo(order.TrangThai);

            return new DistributorOrderViewModel
            {
                OrderId = $"ĐH-{order.ID_DonHang}",
                RestaurantName = order.NhaHang?.TenNhaHang ?? "Nhà hàng không rõ",
                RestaurantAddress = order.NhaHang?.DiaChi ?? "Địa chỉ không rõ",
                ProductsSummary = productsSummary,
                DeliveryTime = order.NgayGiaoDuKien?.ToString("dd/MM/yyyy HH:mm") ?? "Chưa xác định",
                PickupAddress = pickupAddress,
                Status = order.TrangThai ?? "cho_nhan",
                StatusText = statusInfo.Text,
                StatusColor = statusInfo.Color,
                ShowPickupButton = GetButtonVisibility(order.TrangThai, "pickup"),
                ShowDeliverButton = GetButtonVisibility(order.TrangThai, "deliver"),
                ShowScanButton = GetButtonVisibility(order.TrangThai, "scan"),
                RawOrder = order
            };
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
                return "Sản phẩm không xác định";
            }
        }

        private string GetPickupAddress(DBHeThongEntities db, string orderId)
        {
            try
            {
                var firstDetail = db.ChiTietDonHangs
                    .Where(ct => ct.ID_DonHang == orderId)
                    .FirstOrDefault();

                if (firstDetail?.NongDan != null)
                {
                    return $"{firstDetail.NongDan.TenNongTrai} - {firstDetail.NongDan.DiaChi}";
                }
                return "Nông trại các khu vực";
            }
            catch
            {
                return "Địa chỉ không xác định";
            }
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
                case "cho_nhan":
                case "da_dong_goi":
                    return new StatusInfo
                    {
                        Text = "Chờ nhận hàng",
                        Color = new SolidColorBrush(Color.FromRgb(255, 243, 205))
                    };
                case "dang_giao":
                    return new StatusInfo
                    {
                        Text = "Đang giao hàng",
                        Color = new SolidColorBrush(Color.FromRgb(209, 236, 241))
                    };
                case "hoan_thanh":
                    return new StatusInfo
                    {
                        Text = "Hoàn thành",
                        Color = new SolidColorBrush(Color.FromRgb(212, 237, 218))
                    };
                default:
                    return new StatusInfo
                    {
                        Text = "Chờ xử lý",
                        Color = new SolidColorBrush(Color.FromRgb(248, 215, 218))
                    };
            }
        }

        private Visibility GetButtonVisibility(string status, string buttonType)
        {
            switch (buttonType.ToLower())
            {
                case "pickup":
                    return (status == "da_dong_goi" || status == "cho_nhan")
                        ? Visibility.Visible : Visibility.Collapsed;
                case "deliver":
                    return (status == "dang_giao")
                        ? Visibility.Visible : Visibility.Collapsed;
                case "scan":
                    return (status == "da_dong_goi" || status == "dang_giao")
                        ? Visibility.Visible : Visibility.Collapsed;
                default:
                    return Visibility.Collapsed;
            }
        }

        private void UpdateOrderStatistics()
        {
            var today = DateTime.Today;
            var todayCount = AllOrders.Count(o =>
                o.DeliveryTime.Contains(today.ToString("dd/MM/yyyy")));
            var inTransitCount = AllOrders.Count(o => o.Status == "dang_giao");
            var completedCount = AllOrders.Count(o => o.Status == "hoan_thanh");
            var pendingCount = AllOrders.Count(o =>
                o.Status == "cho_nhan" || o.Status == "da_dong_goi");

            txtTodayCount.Text = todayCount.ToString();
            txtInTransitCount.Text = inTransitCount.ToString();
            txtCompletedCount.Text = completedCount.ToString();
            txtPendingCount.Text = pendingCount.ToString();
        }

        private void LoadSampleOrders()
        {
            AllOrders.Clear();

            var sampleOrders = new List<DistributorOrderViewModel>
            {
                new DistributorOrderViewModel
                {
                    OrderId = "ĐH-001",
                    RestaurantName = "Nhà hàng Sài Gòn",
                    RestaurantAddress = "123 Nguyễn Văn Linh",
                    ProductsSummary = "Rau muống hữu cơ (20 kg), Cà chua bi (15 kg)",
                    DeliveryTime = DateTime.Now.AddHours(2).ToString("dd/MM/yyyy HH:mm"),
                    PickupAddress = "Nông trại Xanh - Quận Hải Châu",
                    Status = "cho_nhan",
                    StatusText = "Chờ nhận hàng",
                    StatusColor = new SolidColorBrush(Color.FromRgb(255, 243, 205)),
                    ShowPickupButton = Visibility.Visible,
                    ShowDeliverButton = Visibility.Collapsed,
                    ShowScanButton = Visibility.Visible
                },
                new DistributorOrderViewModel
                {
                    OrderId = "ĐH-002",
                    RestaurantName = "Nhà hàng Hương Việt",
                    RestaurantAddress = "456 Trần Phú",
                    ProductsSummary = "Xà lách xoăn (10 kg), Cải thảo (25 kg)",
                    DeliveryTime = DateTime.Now.AddHours(1).ToString("dd/MM/yyyy HH:mm"),
                    PickupAddress = "Nông trại Organic - Quận Sơn Trà",
                    Status = "dang_giao",
                    StatusText = "Đang giao hàng",
                    StatusColor = new SolidColorBrush(Color.FromRgb(209, 236, 241)),
                    ShowPickupButton = Visibility.Collapsed,
                    ShowDeliverButton = Visibility.Visible,
                    ShowScanButton = Visibility.Visible
                }
            };

            foreach (var order in sampleOrders)
            {
                AllOrders.Add(order);
            }

            UpdateOrderStatistics();
            ApplyFiltersAndSort();
        }

        #region Filtering and Sorting

        private void ApplyFiltersAndSort()
        {
            var filteredOrders = AllOrders.AsEnumerable();

            if (_currentStatusFilter != "all")
            {
                filteredOrders = filteredOrders.Where(o => o.Status == _currentStatusFilter);
            }

            if (_fromDate.HasValue)
            {
                filteredOrders = filteredOrders.Where(o =>
                {
                    if (DateTime.TryParse(o.DeliveryTime, out DateTime orderDate))
                        return orderDate.Date >= _fromDate.Value.Date;
                    return false;
                });
            }

            if (_toDate.HasValue)
            {
                filteredOrders = filteredOrders.Where(o =>
                {
                    if (DateTime.TryParse(o.DeliveryTime, out DateTime orderDate))
                        return orderDate.Date <= _toDate.Value.Date;
                    return false;
                });
            }

            if (!string.IsNullOrEmpty(_searchText))
            {
                filteredOrders = filteredOrders.Where(o =>
                    o.OrderId.ToLower().Contains(_searchText) ||
                    o.RestaurantName.ToLower().Contains(_searchText) ||
                    o.ProductsSummary.ToLower().Contains(_searchText));
            }

            var sortBy = (cbSortBy.SelectedItem as ComboBoxItem)?.Tag.ToString() ?? "date_desc";
            switch (sortBy)
            {
                case "date_desc":
                    filteredOrders = filteredOrders.OrderByDescending(o =>
                        DateTime.TryParse(o.DeliveryTime, out DateTime d1) ? d1 : DateTime.MinValue);
                    break;
                case "date_asc":
                    filteredOrders = filteredOrders.OrderBy(o =>
                        DateTime.TryParse(o.DeliveryTime, out DateTime d2) ? d2 : DateTime.MaxValue);
                    break;
                case "delivery_asc":
                    filteredOrders = filteredOrders.OrderBy(o =>
                        DateTime.TryParse(o.DeliveryTime, out DateTime d3) ? d3 : DateTime.MaxValue);
                    break;
            }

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

        private void UpdatePaginationInfo()
        {
            txtPageInfo.Text = $"Trang {_currentPage} / {_totalPages}";
            btnPreviousPage.IsEnabled = _currentPage > 1;
            btnNextPage.IsEnabled = _currentPage < _totalPages;
        }

        #endregion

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
            var filterButtons = new[] { btnAllOrders, btnPendingOrders,
                btnInTransitOrders, btnDeliveredOrders };

            foreach (var btn in filterButtons)
            {
                btn.Background = Brushes.Transparent;
                btn.Foreground = FindResource("DarkBrush") as Brush;
            }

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
            MessageBox.Show("Chức năng thống kê đang được phát triển.", "Thông báo");
        }

        private void ViewOrderDetail_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var order = button?.DataContext as DistributorOrderViewModel;
            if (order != null)
            {
                ShowOrderDetail(order);
            }
        }

        private void PickupOrder_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var order = button?.DataContext as DistributorOrderViewModel;
            if (order != null)
            {
                var result = MessageBox.Show(
                    $"Xác nhận đã nhận hàng từ nông trại cho đơn {order.OrderId}?",
                    "Xác nhận nhận hàng",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    UpdateOrderStatus(order, "dang_giao");
                }
            }
        }

        private void DeliverOrder_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var order = button?.DataContext as DistributorOrderViewModel;
            if (order != null)
            {
                var result = MessageBox.Show(
                    $"Xác nhận đã giao hàng thành công cho đơn {order.OrderId}?",
                    "Xác nhận giao hàng",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    UpdateOrderStatus(order, "hoan_thanh");
                }
            }
        }

        private void ScanQR_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Chức năng scan QR đang được phát triển.", "Thông báo");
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

        #endregion

        #region Helper Methods

        private void UpdateOrderStatus(DistributorOrderViewModel orderVM, string newStatus)
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    if (orderVM.RawOrder != null)
                    {
                        var order = db.DonHangs.FirstOrDefault(o =>
                            o.ID_DonHang == orderVM.RawOrder.ID_DonHang);

                        if (order != null)
                        {
                            order.TrangThai = newStatus;

                            if (newStatus == "dang_giao")
                            {
                                order.NgayGiaoCapNhat = DateTime.Now;
                            }
                            else if (newStatus == "hoan_thanh")
                            {
                                order.NgayGiaoThucTe = DateTime.Now;
                            }

                            db.SaveChanges();

                            orderVM.Status = newStatus;
                            var statusInfo = GetStatusInfo(newStatus);
                            orderVM.StatusText = statusInfo.Text;
                            orderVM.StatusColor = statusInfo.Color;

                            orderVM.ShowPickupButton = GetButtonVisibility(newStatus, "pickup");
                            orderVM.ShowDeliverButton = GetButtonVisibility(newStatus, "deliver");
                            orderVM.ShowScanButton = GetButtonVisibility(newStatus, "scan");

                            ApplyFiltersAndSort();
                            UpdateOrderStatistics();

                            MessageBox.Show($"Đã cập nhật trạng thái đơn hàng {orderVM.OrderId}!",
                                "Thành công");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi cập nhật đơn hàng: {ex.Message}", "Lỗi");
            }
        }

        private void ShowOrderDetail(DistributorOrderViewModel order)
        {
            var detail = $"Mã đơn hàng: {order.OrderId}\n" +
                        $"Nhà hàng: {order.RestaurantName}\n" +
                        $"Địa chỉ giao: {order.RestaurantAddress}\n" +
                        $"Sản phẩm: {order.ProductsSummary}\n" +
                        $"Địa chỉ lấy hàng: {order.PickupAddress}\n" +
                        $"Thời gian giao: {order.DeliveryTime}\n" +
                        $"Trạng thái: {order.StatusText}";

            MessageBox.Show(detail, "Chi tiết đơn hàng",
                MessageBoxButton.OK, MessageBoxImage.Information);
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

        #endregion
    }

    #region ViewModel

    public class DistributorOrderViewModel : INotifyPropertyChanged
    {
        private string _status;
        private string _statusText;
        private Brush _statusColor;
        private Visibility _showPickupButton;
        private Visibility _showDeliverButton;
        private Visibility _showScanButton;

        public string OrderId { get; set; }
        public string RestaurantName { get; set; }
        public string RestaurantAddress { get; set; }
        public string ProductsSummary { get; set; }
        public string DeliveryTime { get; set; }
        public string PickupAddress { get; set; }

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

        public Visibility ShowPickupButton
        {
            get => _showPickupButton;
            set
            {
                _showPickupButton = value;
                OnPropertyChanged();
            }
        }

        public Visibility ShowDeliverButton
        {
            get => _showDeliverButton;
            set
            {
                _showDeliverButton = value;
                OnPropertyChanged();
            }
        }

        public Visibility ShowScanButton
        {
            get => _showScanButton;
            set
            {
                _showScanButton = value;
                OnPropertyChanged();
            }
        }

        public DonHang RawOrder { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName]
            string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    #endregion
}