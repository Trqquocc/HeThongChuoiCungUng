using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using HeThongChuoiCungUng.Data;

namespace HeThongChuoiCungUng.Views.OrderManagement
{
    public partial class CreateOrderPage : Page
    {
        private string _distributorId;
        public ObservableCollection<ProductSelectionViewModel> AvailableProducts { get; set; }
        public ObservableCollection<OrderItemViewModel> OrderItems { get; set; }

        public CreateOrderPage(string distributorId)
        {
            InitializeComponent();
            _distributorId = distributorId;
            AvailableProducts = new ObservableCollection<ProductSelectionViewModel>();
            OrderItems = new ObservableCollection<OrderItemViewModel>();

            lvOrderItems.ItemsSource = OrderItems;
            Loaded += CreateOrderPage_Loaded;
        }

        private void CreateOrderPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadRestaurants();
            LoadProducts();
            dpDeliveryDate.SelectedDate = DateTime.Now.AddDays(1);
        }

        private void LoadRestaurants()
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    var restaurants = db.NhaHangs
                        .OrderBy(nh => nh.TenNhaHang)
                        .ToList();

                    cbRestaurant.Items.Clear();
                    cbRestaurant.Items.Add(new ComboBoxItem
                    {
                        Content = "-- Chọn nhà hàng --",
                        Tag = null
                    });

                    foreach (var restaurant in restaurants)
                    {
                        cbRestaurant.Items.Add(new ComboBoxItem
                        {
                            Content = $"{restaurant.TenNhaHang} - {restaurant.DiaChi}",
                            Tag = restaurant.ID_NhaHang
                        });
                    }

                    cbRestaurant.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải danh sách nhà hàng: {ex.Message}", "Lỗi");
            }
        }

        private void LoadProducts()
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    var products = db.SanPhams
                        .Where(sp => sp.TrangThai == "dang_kinh_doanh" &&
                                     sp.SoLuongHienCo > 0)
                        .ToList();
                    AvailableProducts.Clear();
                    foreach (var product in products)
                    {
                        AvailableProducts.Add(new ProductSelectionViewModel
                        {
                            ProductId = product.ID_SanPham,
                            ProductName = product.TenSanPham ?? "Chưa có tên",
                            FarmerName = product.NongDan?.TenNongTrai ?? "N/A",
                            FarmerId = product.ID_NongDan,
                            Category = product.DanhMucSanPham?.TenDanhMuc ?? "Chưa phân loại",
                            Price = product.GiaTien ?? 0,
                            Unit = product.DonViTinh ?? "kg",
                            AvailableQuantity = product.SoLuongHienCo ?? 0,
                            DisplayInfo = $"{product.TenSanPham ?? "Chưa có tên"} - {product.NongDan?.TenNongTrai ?? "N/A"} " +
                                        $"({product.GiaTien:N0}đ/{product.DonViTinh ?? "kg"})"
                        });
                    }
                    lvProducts.ItemsSource = AvailableProducts;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải sản phẩm: {ex.Message}", "Lỗi");
            }
        }

        private void SearchProduct_TextChanged(object sender, TextChangedEventArgs e)
        {
  
        }

        private void AddToOrder_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var product = button?.DataContext as ProductSelectionViewModel;

            if (product == null) return;

            // Kiểm tra xem sản phẩm đã có trong đơn chưa
            var existingItem = OrderItems.FirstOrDefault(oi =>
                oi.ProductId == product.ProductId);

            if (existingItem != null)
            {
                MessageBox.Show("Sản phẩm đã có trong đơn hàng. Vui lòng chỉnh sửa số lượng.",
                    "Thông báo");
                return;
            }

            // Thêm sản phẩm mới
            var orderItem = new OrderItemViewModel
            {
                ProductId = product.ProductId,
                ProductName = product.ProductName,
                FarmerName = product.FarmerName,
                FarmerId = product.FarmerId,
                Unit = product.Unit,
                Price = product.Price,
                Quantity = 1,
                AvailableQuantity = product.AvailableQuantity
            };

            OrderItems.Add(orderItem);
            UpdateOrderSummary();
        }

        private void RemoveFromOrder_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var item = button?.DataContext as OrderItemViewModel;

            if (item != null)
            {
                OrderItems.Remove(item);
                UpdateOrderSummary();
            }
        }

        private void Quantity_Changed(object sender, TextChangedEventArgs e)
        {
            UpdateOrderSummary();
        }

        private void UpdateOrderSummary()
        {
            decimal totalAmount = 0;
            int totalItems = 0;

            foreach (var item in OrderItems)
            {
                if (item.Quantity > item.AvailableQuantity)
                {
                    MessageBox.Show(
                        $"Số lượng {item.ProductName} vượt quá số lượng có sẵn ({item.AvailableQuantity} {item.Unit})",
                        "Cảnh báo");
                    item.Quantity = item.AvailableQuantity;
                }

                totalAmount += item.TotalPrice;
                totalItems += (int)item.Quantity;
            }

            txtTotalItems.Text = $"{totalItems} sản phẩm";
            txtTotalAmount.Text = $"{totalAmount:N0}đ";
        }

        private void CreateOrder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Validate
                if (cbRestaurant.SelectedIndex <= 0)
                {
                    MessageBox.Show("Vui lòng chọn nhà hàng!", "Thông báo");
                    return;
                }

                if (OrderItems.Count == 0)
                {
                    MessageBox.Show("Vui lòng thêm ít nhất một sản phẩm!", "Thông báo");
                    return;
                }

                if (!dpDeliveryDate.SelectedDate.HasValue)
                {
                    MessageBox.Show("Vui lòng chọn ngày giao hàng!", "Thông báo");
                    return;
                }

                var selectedRestaurant = (cbRestaurant.SelectedItem as ComboBoxItem)?.Tag.ToString();
                var deliveryDate = dpDeliveryDate.SelectedDate.Value;

                // Thêm giờ giao hàng
                int hour = 8;
                if (int.TryParse(txtDeliveryHour.Text, out int h) && h >= 0 && h < 24)
                    hour = h;

                int minute = 0;
                if (int.TryParse(txtDeliveryMinute.Text, out int m) && m >= 0 && m < 60)
                    minute = m;

                var deliveryDateTime = new DateTime(
                    deliveryDate.Year, deliveryDate.Month, deliveryDate.Day,
                    hour, minute, 0);

                // Tạo đơn hàng
                using (var db = new DBHeThongEntities())
                {
                    var orderId = "DH" + DateTime.Now.Ticks.ToString().Substring(8);

                    var order = new DonHang
                    {
                        ID_DonHang = orderId,
                        ID_NhaHang = selectedRestaurant,
                        ID_NhaPhanPhoi = _distributorId,
                        NgayDatHang = DateTime.Now,
                        NgayGiaoDuKien = deliveryDateTime,
                        TrangThai = "da_duyet",
                        GhiChu = txtNotes.Text.Trim()
                    };

                    db.DonHangs.Add(order);

                    // Tạo chi tiết đơn hàng
                    foreach (var item in OrderItems)
                    {
                        var detail = new ChiTietDonHang
                        {
                            ID_ChiTiet = "CT" + DateTime.Now.Ticks.ToString().Substring(8) +
                                        OrderItems.IndexOf(item),
                            ID_DonHang = orderId,
                            ID_SanPham = item.ProductId,
                            ID_NongDan = item.FarmerId,
                            SoLuong = item.Quantity,
                            DonGia = item.Price,
                            ThanhTien = item.TotalPrice
                        };

                        db.ChiTietDonHangs.Add(detail);

                        // Cập nhật số lượng sản phẩm
                        var product = db.SanPhams.FirstOrDefault(p =>
                            p.ID_SanPham == item.ProductId);
                        if (product != null)
                        {
                            product.SoLuongHienCo -= item.Quantity;
                        }
                    }

                    db.SaveChanges();

                    MessageBox.Show(
                        $"Đã tạo đơn hàng {orderId} thành công!\n" +
                        $"Thời gian giao: {deliveryDateTime:dd/MM/yyyy HH:mm}",
                        "Thành công",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    NavigationService?.GoBack();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tạo đơn hàng: {ex.Message}", "Lỗi");
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Bạn có chắc chắn muốn hủy? Dữ liệu sẽ không được lưu.",
                "Xác nhận",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                NavigationService?.GoBack();
            }
        }
    }

    public class ProductSelectionViewModel
    {
        public string ProductId { get; set; }
        public string ProductName { get; set; }
        public string FarmerName { get; set; }
        public string FarmerId { get; set; }
        public string Category { get; set; }
        public decimal Price { get; set; }
        public string Unit { get; set; }
        public decimal AvailableQuantity { get; set; }
        public string DisplayInfo { get; set; }

        public string DisplayPrice => $"{Price:N0}đ/{Unit}";
        public string DisplayStock => $"Còn: {AvailableQuantity} {Unit}";
    }

    public class OrderItemViewModel
    {
        public string ProductId { get; set; }
        public string ProductName { get; set; }
        public string FarmerName { get; set; }
        public string FarmerId { get; set; }
        public string Unit { get; set; }
        public decimal Price { get; set; }
        public decimal Quantity { get; set; }
        public decimal AvailableQuantity { get; set; }

        public decimal TotalPrice => Price * Quantity;
        public string DisplayTotal => $"{TotalPrice:N0}đ";
    }
}