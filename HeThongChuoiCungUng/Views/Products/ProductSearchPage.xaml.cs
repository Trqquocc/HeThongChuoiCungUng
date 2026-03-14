using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using HeThongChuoiCungUng.Data;

namespace HeThongChuoiCungUng.Views.Products
{
    public partial class ProductSearchPage : Page
    {
        public ObservableCollection<ProductViewModel> Products { get; set; }
        private List<ProductViewModel> _allProducts;
        private string _distributorId;

        public ProductSearchPage()
        {
            InitializeComponent();
            Products = new ObservableCollection<ProductViewModel>();
            _allProducts = new List<ProductViewModel>();
            Loaded += ProductSearchPage_Loaded;
        }

        private void ProductSearchPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadCategories();
            LoadProducts();
        }

        public ProductSearchPage(string distributorId)
        {
            InitializeComponent();
            _distributorId = distributorId;

            Products = new ObservableCollection<ProductViewModel>();
            _allProducts = new List<ProductViewModel>();
            Loaded += ProductSearchPage_Loaded;
        }

        private void LoadCategories()
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    var categories = db.DanhMucSanPhams.ToList();
                    cbCategory.Items.Add(new ComboBoxItem { Content = "Tất cả danh mục", Tag = "all" });

                    foreach (var cat in categories)
                    {
                        cbCategory.Items.Add(new ComboBoxItem
                        {
                            Content = cat.TenDanhMuc,
                            Tag = cat.ID_DanhMuc
                        });
                    }
                    cbCategory.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải danh mục: {ex.Message}", "Lỗi");
            }
        }

        private void LoadProducts()
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    var products = db.SanPhams
                        .Where(sp => sp.TrangThai == "dang_kinh_doanh" && sp.SoLuongHienCo > 0)
                        .ToList()
                        .Select(sp => new ProductViewModel
                        {
                            ProductId = sp.ID_SanPham,
                            ProductName = sp.TenSanPham,
                            FarmerName = sp.NongDan?.TenNongTrai ?? "N/A",
                            Category = sp.DanhMucSanPham?.TenDanhMuc ?? "Chưa phân loại",
                            Price = sp.GiaTien ?? 0,
                            Unit = sp.DonViTinh ?? "kg",
                            AvailableQuantity = sp.SoLuongHienCo ?? 0,
                            Location = sp.NongDan?.KhuVuc ?? "N/A",
                            Certification = sp.NongDan?.ChungNhan ?? "Không có",
                            RawProduct = sp
                        })
                        .ToList();

                    _allProducts = products;
                    RefreshProductList();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải sản phẩm: {ex.Message}", "Lỗi");
            }
        }

        private void RefreshProductList()
        {
            var filtered = _allProducts.AsEnumerable();

            // Lọc theo từ khóa
            var searchText = txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(searchText))
            {
                filtered = filtered.Where(p =>
                    p.ProductName.ToLower().Contains(searchText) ||
                    p.FarmerName.ToLower().Contains(searchText) ||
                    p.Location.ToLower().Contains(searchText));
            }

            // Lọc theo danh mục
            var selectedCategory = (cbCategory.SelectedItem as ComboBoxItem)?.Tag.ToString();
            if (selectedCategory != "all")
            {
                filtered = filtered.Where(p => p.Category ==
                    (cbCategory.SelectedItem as ComboBoxItem)?.Content.ToString());
            }

            // Lọc theo giá
            if (chkPriceFilter.IsChecked == true)
            {
                if (decimal.TryParse(txtMinPrice.Text, out decimal minPrice))
                    filtered = filtered.Where(p => p.Price >= minPrice);

                if (decimal.TryParse(txtMaxPrice.Text, out decimal maxPrice))
                    filtered = filtered.Where(p => p.Price <= maxPrice);
            }

            // Lọc theo khu vực
            if (chkLocationFilter.IsChecked == true && !string.IsNullOrEmpty(txtLocation.Text))
            {
                var location = txtLocation.Text.Trim().ToLower();
                filtered = filtered.Where(p => p.Location.ToLower().Contains(location));
            }

            // Sắp xếp
            var sortBy = (cbSort.SelectedItem as ComboBoxItem)?.Tag.ToString() ?? "name";
            switch (sortBy)
            {
                case "name":
                    filtered = filtered.OrderBy(p => p.ProductName);
                    break;
                case "price_asc":
                    filtered = filtered.OrderBy(p => p.Price);
                    break;
                case "price_desc":
                    filtered = filtered.OrderByDescending(p => p.Price);
                    break;
                case "quantity":
                    filtered = filtered.OrderByDescending(p => p.AvailableQuantity);
                    break;
            }

            Products.Clear();
            foreach (var product in filtered)
            {
                Products.Add(product);
            }

            lvProducts.ItemsSource = Products;
            txtResultCount.Text = $"Tìm thấy {Products.Count} sản phẩm";
        }

        private void Search_Click(object sender, RoutedEventArgs e)
        {
            RefreshProductList();
        }

        private void ClearFilter_Click(object sender, RoutedEventArgs e)
        {
            txtSearch.Text = "";
            cbCategory.SelectedIndex = 0;
            chkPriceFilter.IsChecked = false;
            txtMinPrice.Text = "";
            txtMaxPrice.Text = "";
            chkLocationFilter.IsChecked = false;
            txtLocation.Text = "";
            RefreshProductList();
        }

        private void ViewProductDetail_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var product = button?.DataContext as ProductViewModel;
            if (product != null)
            {
                ShowProductDetail(product);
            }
        }

        private void ShowProductDetail(ProductViewModel product)
        {
            var detail = $"SẢN PHẨM: {product.ProductName}\n\n" +
                        $"Nông trại: {product.FarmerName}\n" +
                        $"Danh mục: {product.Category}\n" +
                        $"Giá: {product.Price:N0}đ/{product.Unit}\n" +
                        $"Số lượng có sẵn: {product.AvailableQuantity} {product.Unit}\n" +
                        $"Khu vực: {product.Location}\n" +
                        $"Chứng nhận: {product.Certification}";

            MessageBox.Show(detail, "Chi tiết sản phẩm",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ContactFarmer_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var product = button?.DataContext as ProductViewModel;
            if (product != null)
            {
                MessageBox.Show($"Liên hệ với {product.FarmerName}\n" +
                              $"Về sản phẩm: {product.ProductName}",
                              "Liên hệ nông dân");
            }
        }

        private void BackToDashboard_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }
    }

    public class ProductViewModel
    {
        public string ProductId { get; set; }
        public string ProductName { get; set; }
        public string FarmerName { get; set; }
        public string Category { get; set; }
        public decimal Price { get; set; }
        public string Unit { get; set; }
        public decimal AvailableQuantity { get; set; }
        public string Location { get; set; }
        public string Certification { get; set; }
        public SanPham RawProduct { get; set; }

        public string DisplayPrice => $"{Price:N0}đ/{Unit}";
        public string DisplayQuantity => $"Còn: {AvailableQuantity} {Unit}";
    }
}