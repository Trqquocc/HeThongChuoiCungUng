using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using HeThongChuoiCungUng.Data;

namespace HeThongChuoiCungUng.Views.Schedule
{
    public partial class DeliverySchedulePage : Page
    {
        private string _distributorId;
        public ObservableCollection<DailySchedule> WeekSchedule { get; set; }
        private DateTime _currentWeekStart;

        public DeliverySchedulePage(string distributorId)
        {
            InitializeComponent();
            _distributorId = distributorId;
            WeekSchedule = new ObservableCollection<DailySchedule>();
            _currentWeekStart = GetMonday(DateTime.Now);
            Loaded += DeliverySchedulePage_Loaded;
        }

        private void DeliverySchedulePage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadWeekSchedule();
        }

        private DateTime GetMonday(DateTime date)
        {
            var dayOfWeek = (int)date.DayOfWeek;
            dayOfWeek = dayOfWeek == 0 ? 7 : dayOfWeek;
            return date.AddDays(1 - dayOfWeek).Date;
        }

        private void LoadWeekSchedule()
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    WeekSchedule.Clear();

                    var weekEnd = _currentWeekStart.AddDays(7);
                    txtWeekRange.Text = $"{_currentWeekStart:dd/MM/yyyy} - {weekEnd.AddDays(-1):dd/MM/yyyy}";

                    for (int i = 0; i < 7; i++)
                    {
                        var currentDay = _currentWeekStart.AddDays(i);
                        var nextDay = currentDay.AddDays(1);

                        var orders = db.DonHangs
                            .Where(dh => dh.ID_NhaPhanPhoi == _distributorId &&
                                         dh.NgayGiaoDuKien.HasValue &&
                                         dh.NgayGiaoDuKien.Value >= currentDay &&
                                         dh.NgayGiaoDuKien.Value < nextDay)
                            .OrderBy(dh => dh.NgayGiaoDuKien)
                            .ToList();

                        var deliveries = orders.Select(o => new DeliveryItem
                        {
                            OrderId = o.ID_DonHang,
                            Time = o.NgayGiaoDuKien?.ToString("HH:mm") ?? "N/A",
                            Restaurant = o.NhaHang?.TenNhaHang ?? "N/A",
                            Address = o.NhaHang?.DiaChi ?? "N/A",
                            Status = o.TrangThai ?? "cho_nhan"
                        }).ToList();

                        WeekSchedule.Add(new DailySchedule
                        {
                            Date = currentDay,
                            DayName = GetDayName(currentDay.DayOfWeek),
                            DisplayDate = currentDay.ToString("dd/MM"),
                            OrderCount = orders.Count,
                            Deliveries = deliveries,
                            IsToday = currentDay.Date == DateTime.Now.Date
                        });
                    }

                    lvWeekSchedule.ItemsSource = WeekSchedule;

                    // Thống kê tuần
                    var totalOrders = WeekSchedule.Sum(d => d.OrderCount);
                    txtTotalWeekOrders.Text = totalOrders.ToString();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải lịch trình: {ex.Message}", "Lỗi");
            }
        }

        private string GetDayName(DayOfWeek dayOfWeek)
        {
            switch (dayOfWeek)
            {
                case DayOfWeek.Monday: return "Thứ 2";
                case DayOfWeek.Tuesday: return "Thứ 3";
                case DayOfWeek.Wednesday: return "Thứ 4";
                case DayOfWeek.Thursday: return "Thứ 5";
                case DayOfWeek.Friday: return "Thứ 6";
                case DayOfWeek.Saturday: return "Thứ 7";
                case DayOfWeek.Sunday: return "Chủ nhật";
                default: return "";
            }
        }

        private void PreviousWeek_Click(object sender, RoutedEventArgs e)
        {
            _currentWeekStart = _currentWeekStart.AddDays(-7);
            LoadWeekSchedule();
        }

        private void NextWeek_Click(object sender, RoutedEventArgs e)
        {
            _currentWeekStart = _currentWeekStart.AddDays(7);
            LoadWeekSchedule();
        }

        private void ThisWeek_Click(object sender, RoutedEventArgs e)
        {
            _currentWeekStart = GetMonday(DateTime.Now);
            LoadWeekSchedule();
        }

        private void ViewDeliveryDetail_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var delivery = button?.DataContext as DeliveryItem;
            if (delivery != null)
            {
                var detail = $"CHI TIẾT GIAO HÀNG\n\n" +
                            $"Mã đơn: {delivery.OrderId}\n" +
                            $"Thời gian: {delivery.Time}\n" +
                            $"Nhà hàng: {delivery.Restaurant}\n" +
                            $"Địa chỉ: {delivery.Address}\n" +
                            $"Trạng thái: {GetStatusDisplay(delivery.Status)}";

                MessageBox.Show(detail, "Chi tiết",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private string GetStatusDisplay(string status)
        {
            switch (status?.ToLower())
            {
                case "cho_nhan": return "Chờ nhận hàng";
                case "da_dong_goi": return "Đã đóng gói";
                case "dang_giao": return "Đang giao hàng";
                case "hoan_thanh": return "Hoàn thành";
                default: return "Không xác định";
            }
        }

        private void ExportSchedule_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Chức năng xuất lịch trình đang được phát triển.", "Thông báo");
        }

        private void BackToDashboard_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }
    }

    public class DailySchedule
    {
        public DateTime Date { get; set; }
        public string DayName { get; set; }
        public string DisplayDate { get; set; }
        public int OrderCount { get; set; }
        public List<DeliveryItem> Deliveries { get; set; }
        public bool IsToday { get; set; }

        public string DayHeader => $"{DayName} - {DisplayDate}";
        public string OrderCountText => $"{OrderCount} đơn";
        public string TodayMarker => IsToday ? "⭐ HÔM NAY" : "";
    }

    public class DeliveryItem
    {
        public string OrderId { get; set; }
        public string Time { get; set; }
        public string Restaurant { get; set; }
        public string Address { get; set; }
        public string Status { get; set; }

        public string DisplayText => $"{Time} - {Restaurant}";
    }
}