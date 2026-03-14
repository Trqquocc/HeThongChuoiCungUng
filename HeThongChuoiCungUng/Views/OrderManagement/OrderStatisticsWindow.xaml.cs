using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using HeThongChuoiCungUng.Data;

namespace HeThongChuoiCungUng.Views.OrderManagement
{
    public partial class OrderStatisticsWindow : Window
    {
        private string _farmerId; // ID là string

        public OrderStatisticsWindow(string farmerId)
        {
            InitializeComponent();
            _farmerId = farmerId;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            LoadStatistics();
        }

        private void LoadStatistics()
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    var currentMonth = DateTime.Now.Month;
                    var currentYear = DateTime.Now.Year;

                    var farmerIdStr = _farmerId;

                    // Total orders this month
                    var ordersThisMonth = db.ChiTietDonHangs
                        .Where(ct => ct.ID_NongDan == farmerIdStr &&
                                     ct.DonHang.NgayDatHang.HasValue &&
                                     ct.DonHang.NgayDatHang.Value.Month == currentMonth &&
                                     ct.DonHang.NgayDatHang.Value.Year == currentYear)
                        .Select(ct => ct.ID_DonHang)
                        .Distinct()
                        .Count();

                    // Completed orders
                    var completedOrders = db.ChiTietDonHangs
                        .Where(ct => ct.ID_NongDan == farmerIdStr &&
                                     ct.DonHang.TrangThai == "hoan_thanh" &&
                                     ct.DonHang.NgayDatHang.HasValue &&
                                     ct.DonHang.NgayDatHang.Value.Month == currentMonth &&
                                     ct.DonHang.NgayDatHang.Value.Year == currentYear)
                        .Select(ct => ct.ID_DonHang)
                        .Distinct()
                        .Count();

                    // Revenue this month
                    var revenueThisMonth = db.ChiTietDonHangs
                        .Where(ct => ct.ID_NongDan == farmerIdStr &&
                                     ct.DonHang.TrangThai == "hoan_thanh" &&
                                     ct.DonHang.NgayDatHang.HasValue &&
                                     ct.DonHang.NgayDatHang.Value.Month == currentMonth &&
                                     ct.DonHang.NgayDatHang.Value.Year == currentYear)
                        .Sum(ct => (decimal?)(ct.SoLuong * ct.DonGia) ?? 0);

                    // Average order value
                    var avgOrderValue = completedOrders > 0 ? revenueThisMonth / completedOrders : 0;

                    // Success rate
                    var successRate = ordersThisMonth > 0 ? (double)completedOrders / ordersThisMonth * 100 : 0;

                    // Update UI
                    lblTotalOrders.Content = ordersThisMonth.ToString();
                    lblCompletedOrders.Content = completedOrders.ToString();
                    lblRevenue.Content = $"{revenueThisMonth:N0}đ";
                    lblAvgOrderValue.Content = $"{avgOrderValue:N0}đ";
                    lblSuccessRate.Content = $"{successRate:F1}%";

                    // Load top products
                    LoadTopProducts();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải thống kê: {ex.Message}", "Lỗi");
            }
        }

        private void RefreshData_Click(object sender, RoutedEventArgs e)
        {
            LoadStatistics();
        }

        private void ExportReport_Click(object sender, RoutedEventArgs e)
        {
            // Logic để xuất báo cáo, ví dụ: lưu dữ liệu vào file
            MessageBox.Show("Chức năng xuất báo cáo sẽ được triển khai.", "Thông báo");
        }

        private void LoadTopProducts()
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    var topProducts = db.ChiTietDonHangs
                        .Where(ct => ct.ID_NongDan == _farmerId)
                        .GroupBy(ct => ct.ID_SanPham)
                        .Select(g => new
                        {
                            ProductName = g.FirstOrDefault().SanPham.TenSanPham,
                            TotalQuantity = g.Sum(ct => ct.SoLuong),
                            TotalRevenue = g.Sum(ct => ct.SoLuong * ct.DonGia),
                            OrderCount = g.Count()
                        })
                        .OrderByDescending(p => p.TotalRevenue)
                        .Take(5)
                        .ToList();

                    dgTopProducts.ItemsSource = topProducts;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải sản phẩm bán chạy: {ex.Message}", "Lỗi");
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
