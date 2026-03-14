using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using HeThongChuoiCungUng.Data;
using UserSessionClass = HeThongChuoiCungUng.Data.UserSession;

namespace HeThongChuoiCungUng.Views.DashBoard
{
    public partial class AddProductPage : Page
    {
        private NongDan _currentFarmer;
        private readonly List<int> Months = Enumerable.Range(1, 12).ToList();

        // Constructor mặc định (fallback)
        public AddProductPage()
        {
            InitializeComponent();
            DataContext = this;
            Loaded += AddProductPage_Loaded;
        }

        // Constructor mới nhận trực tiếp NongDan
        public AddProductPage(NongDan farmer)
        {
            InitializeComponent();
            DataContext = this;
            _currentFarmer = farmer;
            Loaded += AddProductPage_Loaded;
        }

        // Constructor mới nhận ID NongDan
        public AddProductPage(string farmerId)
        {
            InitializeComponent();
            DataContext = this;
            Loaded += (s, e) => LoadInitialData(farmerId);
        }

        private void AddProductPage_Loaded(object sender, RoutedEventArgs e)
        {
            // Nếu dùng constructor không tham số hoặc truyền object NongDan
            if (_currentFarmer == null)
                LoadInitialData();
            else
                LoadInitialData(_currentFarmer.ID_NongDan);
        }

        private void LoadInitialData(string farmerId = null)
        {
            try
            {
                // Nếu không truyền farmerId thì dùng UserSession
                if (farmerId == null)
                {
                    _currentFarmer = UserSessionClass.CurrentFarmer;
                    if (_currentFarmer == null || UserSessionClass.CurrentUserRole != UserRole.NongDan)
                    {
                        MessageBox.Show("Vui lòng đăng nhập với vai trò Nông Dân!", "Thông báo");
                        NavigateToLogin();
                        return;
                    }
                    farmerId = _currentFarmer.ID_NongDan;
                }
                else
                {
                    using (var db = new DBHeThongEntities())
                    {
                        _currentFarmer = db.NongDans.FirstOrDefault(nd => nd.ID_NongDan == farmerId);
                        if (_currentFarmer == null)
                        {
                            MessageBox.Show("Không tìm thấy thông tin nông dân!", "Lỗi");
                            NavigateToLogin();
                            return;
                        }
                    }
                }

                using (var db = new DBHeThongEntities())
                {
                    // Load danh mục sản phẩm
                    cbCategory.ItemsSource = db.DanhMucSanPhams.ToList();
                    cbCategory.DisplayMemberPath = "TenDanhMuc";
                    cbCategory.SelectedValuePath = "ID_DanhMuc";

                    // Load tháng
                    cbStartMonth.ItemsSource = Months;
                    cbEndMonth.ItemsSource = Months;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải dữ liệu: {ex.Message}", "Lỗi",
                               MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddProduct_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_currentFarmer == null)
                {
                    MessageBox.Show("Không xác định được nông dân!", "Lỗi",
                                   MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Validate input
                if (string.IsNullOrWhiteSpace(txtProductName.Text) ||
                    cbCategory.SelectedItem == null ||
                    string.IsNullOrWhiteSpace(txtPrice.Text) ||
                    string.IsNullOrWhiteSpace(txtUnit.Text))
                {
                    MessageBox.Show("Vui lòng điền đầy đủ các trường bắt buộc!", "Cảnh báo",
                                   MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!decimal.TryParse(txtPrice.Text, out decimal price) || price < 0)
                {
                    MessageBox.Show("Giá tiền phải là số hợp lệ và không âm!", "Cảnh báo",
                                   MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Validate optional numeric fields
                decimal? currentQuantity = null;
                if (!string.IsNullOrWhiteSpace(txtCurrentQuantity.Text) &&
                    (!decimal.TryParse(txtCurrentQuantity.Text, out decimal currQty) || currQty < 0))
                {
                    MessageBox.Show("Số lượng hiện có phải là số hợp lệ và không âm!", "Cảnh báo",
                                   MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                else if (!string.IsNullOrWhiteSpace(txtCurrentQuantity.Text))
                {
                    currentQuantity = decimal.Parse(txtCurrentQuantity.Text);
                }

                decimal? minimumQuantity = null;
                if (!string.IsNullOrWhiteSpace(txtMinimumQuantity.Text) &&
                    (!decimal.TryParse(txtMinimumQuantity.Text, out decimal minQty) || minQty < 0))
                {
                    MessageBox.Show("Số lượng tối thiểu phải là số hợp lệ và không âm!", "Cảnh báo",
                                   MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                else if (!string.IsNullOrWhiteSpace(txtMinimumQuantity.Text))
                {
                    minimumQuantity = decimal.Parse(txtMinimumQuantity.Text);
                }

                int? storageTime = null;
                if (!string.IsNullOrWhiteSpace(txtStorageTime.Text) &&
                    (!int.TryParse(txtStorageTime.Text, out int storeTime) || storeTime < 0))
                {
                    MessageBox.Show("Thời gian bảo quản phải là số nguyên hợp lệ và không âm!", "Cảnh báo",
                                   MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                else if (!string.IsNullOrWhiteSpace(txtStorageTime.Text))
                {
                    storageTime = int.Parse(txtStorageTime.Text);
                }

                int? startMonth = cbStartMonth.SelectedItem != null ? (int?)cbStartMonth.SelectedItem : null;
                int? endMonth = cbEndMonth.SelectedItem != null ? (int?)cbEndMonth.SelectedItem : null;
                double? priceIncreaseRate = null;
                if (!string.IsNullOrWhiteSpace(txtPriceIncreaseRate.Text) &&
                    (!double.TryParse(txtPriceIncreaseRate.Text, out double rate) || rate < 0))
                {
                    MessageBox.Show("Tỷ lệ giá tăng phải là số hợp lệ và không âm!", "Cảnh báo",
                                   MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                else if (!string.IsNullOrWhiteSpace(txtPriceIncreaseRate.Text))
                {
                    priceIncreaseRate = double.Parse(txtPriceIncreaseRate.Text);
                }

                using (var db = new DBHeThongEntities())
                {
                    var newProduct = new SanPham
                    {
                        ID_SanPham = Guid.NewGuid().ToString(),
                        ID_NongDan = _currentFarmer.ID_NongDan,
                        ID_DanhMuc = cbCategory.SelectedValue.ToString(),
                        TenSanPham = txtProductName.Text,
                        MoTa = txtDescription.Text,
                        GiaTien = price,
                        DonViTinh = txtUnit.Text,
                        SoLuongHienCo = currentQuantity,
                        SoLuongToiThieu = minimumQuantity,
                        ThoiGianBaoQuan = storageTime,
                        AnhDaiDien = txtImageUrl.Text,
                        TrangThai = "dang_kinh_doanh",
                        NgayTao = DateTime.Now,
                        NgayCapNhat = DateTime.Now
                    };

                    db.SanPhams.Add(newProduct);

                    if (startMonth.HasValue || endMonth.HasValue || priceIncreaseRate.HasValue)
                    {
                        var seasonInfo = new MuaSanPham
                        {
                            ID_Mua = Guid.NewGuid().ToString(),
                            ID_SanPham = newProduct.ID_SanPham,
                            ThangBatDau = startMonth,
                            ThangKetThuc = endMonth,
                            TyLeGiaTang = priceIncreaseRate
                        };
                        db.MuaSanPhams.Add(seasonInfo);
                    }

                    db.SaveChanges();
                    MessageBox.Show("Thêm sản phẩm thành công!", "Thành công",
                                   MessageBoxButton.OK, MessageBoxImage.Information);
                    NavigationService?.Navigate(new FarmerDashboard());
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi thêm sản phẩm: {ex.Message}", "Lỗi",
                               MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new FarmerDashboard());
        }

        private void NavigateToLogin()
        {
            try
            {
                UserSessionClass.ClearSession();
                var loginPage = new LoginPage();
                NavigationService?.Navigate(loginPage);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi chuyển trang: {ex.Message}", "Lỗi",
                               MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
