using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using HeThongChuoiCungUng.Data;

namespace HeThongChuoiCungUng.Views.Tracking
{
    public partial class DeliveryTrackingPage : Page
    {
        private string _distributorId;
        public ObservableCollection<TrackingOrder> TrackingOrders { get; set; }

        public DeliveryTrackingPage(string distributorId)
        {
            InitializeComponent();
            _distributorId = distributorId;
            TrackingOrders = new ObservableCollection<TrackingOrder>();
            Loaded += DeliveryTrackingPage_Loaded;
        }

        private void DeliveryTrackingPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadTrackingOrders();
        }

        private void LoadTrackingOrders()
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    var orders = db.DonHangs
                        .Where(dh => dh.ID_NhaPhanPhoi == _distributorId &&
                                     (dh.TrangThai == "dang_giao" || dh.TrangThai == "da_dong_goi"))
                        .OrderBy(dh => dh.NgayGiaoDuKien)
                        .ToList();

                    TrackingOrders.Clear();

                    foreach (var order in orders)
                    {
                        var trackingOrder = new TrackingOrder
                        {
                            OrderId = order.ID_DonHang,
                            RestaurantName = order.NhaHang?.TenNhaHang ?? "N/A",
                            RestaurantAddress = order.NhaHang?.DiaChi ?? "N/A",
                            DeliveryTime = order.NgayGiaoDuKien?.ToString("dd/MM/yyyy HH:mm") ?? "N/A",
                            Status = order.TrangThai ?? "da_dong_goi",
                            CurrentLocation = GetCurrentLocation(order.TrangThai),
                            EstimatedArrival = CalculateETA(order.NgayGiaoDuKien),
                            Progress = GetProgressPercentage(order.TrangThai)
                        };

                        TrackingOrders.Add(trackingOrder);
                    }

                    lvTrackingOrders.ItemsSource = TrackingOrders;
                    txtTotalTracking.Text = TrackingOrders.Count.ToString();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải theo dõi: {ex.Message}", "Lỗi");
            }
        }

        private string GetCurrentLocation(string status)
        {
            switch (status)
            {
                case "da_dong_goi":
                    return "Tại nông trại - Chờ lấy hàng";
                case "dang_giao":
                    return "Đang trên đường giao hàng";
                default:
                    return "Không xác định";
            }
        }

        private string CalculateETA(DateTime? deliveryTime)
        {
            if (!deliveryTime.HasValue) return "Chưa xác định";

            var timeRemaining = deliveryTime.Value - DateTime.Now;

            if (timeRemaining.TotalMinutes < 0)
                return "Đã quá giờ";
            else if (timeRemaining.TotalHours < 1)
                return $"Còn {(int)timeRemaining.TotalMinutes} phút";
            else if (timeRemaining.TotalDays < 1)
                return $"Còn {(int)timeRemaining.TotalHours} giờ";
            else
                return $"Còn {(int)timeRemaining.TotalDays} ngày";
        }

        private double GetProgressPercentage(string status)
        {
            switch (status)
            {
                case "da_dong_goi":
                    return 25;
                case "dang_giao":
                    return 75;
                case "hoan_thanh":
                    return 100;
                default:
                    return 0;
            }
        }

        private void ViewOrderDetail_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var order = button?.DataContext as TrackingOrder;
            if (order != null)
            {
                ShowTrackingDetail(order);
            }
        }

        private void ShowTrackingDetail(TrackingOrder order)
        {
            var detail = $"THEO DÕI ĐƠN HÀNG\n\n" +
                        $"Mã đơn: {order.OrderId}\n" +
                        $"Nhà hàng: {order.RestaurantName}\n" +
                        $"Địa chỉ: {order.RestaurantAddress}\n" +
                        $"Thời gian giao: {order.DeliveryTime}\n" +
                        $"Vị trí hiện tại: {order.CurrentLocation}\n" +
                        $"Thời gian còn lại: {order.EstimatedArrival}\n" +
                        $"Tiến độ: {order.Progress}%";

            MessageBox.Show(detail, "Chi tiết theo dõi",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void UpdateLocation_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var order = button?.DataContext as TrackingOrder;
            if (order != null)
            {
                MessageBox.Show($"Cập nhật vị trí cho đơn {order.OrderId}", "Cập nhật");
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadTrackingOrders();
            MessageBox.Show("Đã cập nhật thông tin theo dõi!", "Thành công");
        }

        private void BackToDashboard_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }
    }

    public class TrackingOrder
    {
        public string OrderId { get; set; }
        public string RestaurantName { get; set; }
        public string RestaurantAddress { get; set; }
        public string DeliveryTime { get; set; }
        public string Status { get; set; }
        public string CurrentLocation { get; set; }
        public string EstimatedArrival { get; set; }
        public double Progress { get; set; }
    }
}