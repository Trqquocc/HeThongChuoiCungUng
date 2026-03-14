using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using HeThongChuoiCungUng.Data;

namespace HeThongChuoiCungUng.Views.Reports
{
    public partial class IncomeReportPage : Page
    {
        private string _distributorId;

        public IncomeReportPage(string distributorId)
        {
            InitializeComponent();
            _distributorId = distributorId;
            Loaded += IncomeReportPage_Loaded;
        }

        private void IncomeReportPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadIncomeReport();
        }

        private void LoadIncomeReport()
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    var distributor = db.NhaPhanPhois.FirstOrDefault(d => d.ID_NhaPhanPhoi == _distributorId);
                    if (distributor == null) return;

                    txtDistributorName.Text = distributor.TenCongTy;

                    // Thu nhập tháng này
                    var currentMonth = DateTime.Now.Month;
                    var currentYear = DateTime.Now.Year;
                    DateTime startOfMonth = new DateTime(currentYear, currentMonth, 1);
                    DateTime startOfNextMonth = startOfMonth.AddMonths(1);

                    var monthlyOrders = db.DonHangs
                        .Where(dh => dh.ID_NhaPhanPhoi == _distributorId &&
                                     dh.TrangThai == "hoan_thanh" &&
                                     dh.NgayGiaoThucTe.HasValue &&
                                     dh.NgayGiaoThucTe.Value >= startOfMonth &&
                                     dh.NgayGiaoThucTe.Value < startOfNextMonth)
                        .ToList();

                    decimal monthlyIncome = monthlyOrders.Count * 180000;
                    txtMonthlyIncome.Text = $"{monthlyIncome:N0}đ";
                    txtMonthlyOrders.Text = monthlyOrders.Count.ToString();

                    // Thu nhập năm này
                    DateTime startOfYear = new DateTime(currentYear, 1, 1);
                    DateTime startOfNextYear = new DateTime(currentYear + 1, 1, 1);

                    var yearlyOrders = db.DonHangs
                        .Where(dh => dh.ID_NhaPhanPhoi == _distributorId &&
                                     dh.TrangThai == "hoan_thanh" &&
                                     dh.NgayGiaoThucTe.HasValue &&
                                     dh.NgayGiaoThucTe.Value >= startOfYear &&
                                     dh.NgayGiaoThucTe.Value < startOfNextYear)
                        .ToList();

                    decimal yearlyIncome = yearlyOrders.Count * 180000;
                    txtYearlyIncome.Text = $"{yearlyIncome:N0}đ";
                    txtYearlyOrders.Text = yearlyOrders.Count.ToString();

                    // Trung bình/ngày
                    var daysInMonth = DateTime.DaysInMonth(currentYear, currentMonth);
                    decimal avgPerDay = monthlyIncome / daysInMonth;
                    txtAvgPerDay.Text = $"{avgPerDay:N0}đ";

                    // Biểu đồ thu nhập 6 tháng gần đây
                    LoadMonthlyChart(db, currentYear, currentMonth);

                    // Top 5 tuyến đường thu nhập cao
                    LoadTopRoutes(db);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải báo cáo: {ex.Message}", "Lỗi");
            }
        }

        private void LoadMonthlyChart(DBHeThongEntities db, int currentYear, int currentMonth)
        {
            var chartData = new List<MonthlyIncome>();

            for (int i = 5; i >= 0; i--)
            {
                var targetDate = new DateTime(currentYear, currentMonth, 1).AddMonths(-i);
                var startDate = new DateTime(targetDate.Year, targetDate.Month, 1);
                var endDate = startDate.AddMonths(1);

                var orders = db.DonHangs
                    .Where(dh => dh.ID_NhaPhanPhoi == _distributorId &&
                                 dh.TrangThai == "hoan_thanh" &&
                                 dh.NgayGiaoThucTe.HasValue &&
                                 dh.NgayGiaoThucTe.Value >= startDate &&
                                 dh.NgayGiaoThucTe.Value < endDate)
                    .Count();

                chartData.Add(new MonthlyIncome
                {
                    Month = $"T{targetDate.Month}",
                    Income = orders * 180000,
                    Orders = orders
                });
            }

            lvMonthlyChart.ItemsSource = chartData;
        }

        private void LoadTopRoutes(DBHeThongEntities db)
        {
            var routes = db.DonHangs
                .Where(dh => dh.ID_NhaPhanPhoi == _distributorId &&
                             dh.TrangThai == "hoan_thanh")
                .ToList()
                .GroupBy(dh => dh.NhaHang?.DiaChi ?? "Địa chỉ không rõ")
                .Select(g => new RouteIncome
                {
                    Route = g.Key,
                    OrderCount = g.Count(),
                    Income = g.Count() * 180000
                })
                .OrderByDescending(r => r.Income)
                .Take(5)
                .ToList();

            lvTopRoutes.ItemsSource = routes;
        }

        private void ExportReport_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Chức năng xuất báo cáo đang được phát triển.", "Thông báo");
        }

        private void BackToDashboard_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }
    }

    public class MonthlyIncome
    {
        public string Month { get; set; }
        public decimal Income { get; set; }
        public int Orders { get; set; }
        public string DisplayText => $"{Month}: {Income:N0}đ ({Orders} đơn)";
    }

    public class RouteIncome
    {
        public string Route { get; set; }
        public int OrderCount { get; set; }
        public decimal Income { get; set; }
        public string DisplayText => $"{Route} - {OrderCount} đơn - {Income:N0}đ";
    }
}