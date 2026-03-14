using System;
using System.Windows;
using System.Windows.Controls;
using HeThongChuoiCungUng.Data; // Sử dụng lớp LichThuHoach từ Data

namespace HeThongChuoiCungUng.Views.OrderManagement
{
    /// <summary>
    /// Interaction logic for HarvestScheduleWindow.xaml
    /// </summary>
    public partial class HarvestScheduleWindow : Window
    {
        private OrderViewModel _order;

        public HarvestScheduleWindow(OrderViewModel order)
        {
            InitializeComponent();
            _order = order; 
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            lblOrderInfo.Content = $"Đơn hàng: {order.OrderId} - {order.CustomerName}";
            dpHarvestDate.SelectedDate = DateTime.Now.AddDays(1);
        }

        private void SaveSchedule_Click(object sender, RoutedEventArgs e)
        {
            if (!dpHarvestDate.SelectedDate.HasValue)
            {
                MessageBox.Show("Vui lòng chọn ngày thu hoạch!", "Thông báo");
                return;
            }

            var harvestDate = dpHarvestDate.SelectedDate.Value;
            var notes = txtNotes.Text.Trim();

            // Save harvest schedule to database
            SaveHarvestSchedule(harvestDate, notes);

            MessageBox.Show($"Đã lập lịch thu hoạch cho ngày {harvestDate:dd/MM/yyyy}!", "Thành công");
            Close();
        }

        private void SaveHarvestSchedule(DateTime harvestDate, string notes)
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    var schedule = new LichThuHoach // Sử dụng lớp từ HeThongChuoiCungUng.Data
                    {
                        ID_DonHang = _order.RawOrder?.ID_DonHang,
                        NgayThuHoach = harvestDate,
                        GhiChu = notes,
                        TrangThai = "da_lap_lich",
                        NgayTao = DateTime.Now // Kiểm tra xem NgayTao có cần là Nullable<DateTime> không
                    };

                    db.LichThuHoaches.Add(schedule);
                    db.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi lưu lịch thu hoạch: {ex.Message}", "Lỗi");
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}