using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace HeThongChuoiCungUng.Views.Vehicles
{
    public partial class VehicleDetailPage : Page
    {
        private string _licensePlate;
        public ObservableCollection<MaintenanceRecord> MaintenanceHistory { get; set; }
        public ObservableCollection<DeliveryRecord> DeliveryHistory { get; set; }

        public VehicleDetailPage(string licensePlate)
        {
            InitializeComponent();
            _licensePlate = licensePlate;
            MaintenanceHistory = new ObservableCollection<MaintenanceRecord>();
            DeliveryHistory = new ObservableCollection<DeliveryRecord>();
            Loaded += VehicleDetailPage_Loaded;
        }

        private void VehicleDetailPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadVehicleDetails();
            LoadMaintenanceHistory();
            LoadDeliveryHistory();
        }

        private void LoadVehicleDetails()
        {
            txtLicensePlate.Text = _licensePlate;
            txtVehicleType.Text = "Xe tải nhẹ";
            txtCapacity.Text = "1.5 tấn";
            txtStatus.Text = "Sẵn sàng";
            txtManufacturer.Text = "Hyundai";
            txtYear.Text = "2020";
            txtLastMaintenance.Text = DateTime.Now.AddDays(-15).ToString("dd/MM/yyyy");
            txtNextMaintenance.Text = DateTime.Now.AddDays(15).ToString("dd/MM/yyyy");
            txtTotalDistance.Text = "12,500 km";
            txtMonthlyDistance.Text = "850 km";
            txtFuelConsumption.Text = "8.5 L/100km";
            txtInsurance.Text = "Còn hiệu lực đến 15/12/2025";
        }

        private void LoadMaintenanceHistory()
        {
            MaintenanceHistory.Add(new MaintenanceRecord
            {
                Date = DateTime.Now.AddDays(-15),
                Type = "Bảo dưỡng định kỳ",
                Description = "Thay dầu máy, lọc gió, kiểm tra phanh",
                Cost = 1500000,
                ServiceCenter = "Garage ABC"
            });

            MaintenanceHistory.Add(new MaintenanceRecord
            {
                Date = DateTime.Now.AddDays(-105),
                Type = "Sửa chữa",
                Description = "Thay lốp xe sau bên trái",
                Cost = 2200000,
                ServiceCenter = "Cửa hàng lốp XYZ"
            });

            MaintenanceHistory.Add(new MaintenanceRecord
            {
                Date = DateTime.Now.AddDays(-195),
                Type = "Bảo dưỡng định kỳ",
                Description = "Bảo dưỡng 10,000km",
                Cost = 1800000,
                ServiceCenter = "Garage ABC"
            });

            lvMaintenanceHistory.ItemsSource = MaintenanceHistory;
        }

        private void LoadDeliveryHistory()
        {
            DeliveryHistory.Add(new DeliveryRecord
            {
                Date = DateTime.Now.AddDays(-1),
                OrderId = "ĐH-001",
                Route = "Nông trại Xanh → Nhà hàng ABC",
                Distance = 15.5,
                Status = "Hoàn thành"
            });

            DeliveryHistory.Add(new DeliveryRecord
            {
                Date = DateTime.Now.AddDays(-2),
                OrderId = "ĐH-002",
                Route = "Nông trại Organic → Nhà hàng XYZ",
                Distance = 22.3,
                Status = "Hoàn thành"
            });

            DeliveryHistory.Add(new DeliveryRecord
            {
                Date = DateTime.Now.AddDays(-3),
                OrderId = "ĐH-003",
                Route = "Nông trại Sạch → Quán ăn 123",
                Distance = 18.7,
                Status = "Hoàn thành"
            });

            lvDeliveryHistory.ItemsSource = DeliveryHistory;
        }

        private void ScheduleMaintenance_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Chức năng đặt lịch bảo trì đang được phát triển.", "Thông báo");
        }

        private void ViewMaintenanceDetail_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var record = button?.DataContext as MaintenanceRecord;
            if (record != null)
            {
                MessageBox.Show(
                    $"Ngày: {record.Date:dd/MM/yyyy}\n" +
                    $"Loại: {record.Type}\n" +
                    $"Mô tả: {record.Description}\n" +
                    $"Chi phí: {record.Cost:N0}đ\n" +
                    $"Nơi sửa: {record.ServiceCenter}",
                    "Chi tiết bảo trì");
            }
        }

        private void BackToList_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }
    }

    public class MaintenanceRecord
    {
        public DateTime Date { get; set; }
        public string Type { get; set; }
        public string Description { get; set; }
        public decimal Cost { get; set; }
        public string ServiceCenter { get; set; }
        public string DisplayDate => Date.ToString("dd/MM/yyyy");
        public string DisplayCost => $"{Cost:N0}đ";
    }

    public class DeliveryRecord
    {
        public DateTime Date { get; set; }
        public string OrderId { get; set; }
        public string Route { get; set; }
        public double Distance { get; set; }
        public string Status { get; set; }
        public string DisplayDate => Date.ToString("dd/MM/yyyy HH:mm");
        public string DisplayDistance => $"{Distance} km";
    }
}