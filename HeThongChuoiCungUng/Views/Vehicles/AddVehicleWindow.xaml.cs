using System;
using System.Windows;

namespace HeThongChuoiCungUng.Views.Vehicles
{
    public partial class AddVehicleWindow : Window
    {
        public AddVehicleWindow()
        {
            InitializeComponent();
            LoadVehicleTypes();
            LoadManufacturers();
        }

        private void LoadVehicleTypes()
        {
            cbVehicleType.Items.Add("Xe tải nhẹ");
            cbVehicleType.Items.Add("Xe tải trung");
            cbVehicleType.Items.Add("Xe tải nặng");
            cbVehicleType.Items.Add("Xe bán tải");
            cbVehicleType.Items.Add("Xe Van");
            cbVehicleType.SelectedIndex = 0;
        }

        private void LoadManufacturers()
        {
            cbManufacturer.Items.Add("Hyundai");
            cbManufacturer.Items.Add("Ford");
            cbManufacturer.Items.Add("Isuzu");
            cbManufacturer.Items.Add("Hino");
            cbManufacturer.Items.Add("Toyota");
            cbManufacturer.Items.Add("Thaco");
            cbManufacturer.Items.Add("Khác");
            cbManufacturer.SelectedIndex = 0;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            // Validate
            if (string.IsNullOrWhiteSpace(txtLicensePlate.Text))
            {
                MessageBox.Show("Vui lòng nhập biển số xe!", "Thông báo");
                return;
            }

            if (string.IsNullOrWhiteSpace(txtCapacity.Text))
            {
                MessageBox.Show("Vui lòng nhập tải trọng!", "Thông báo");
                return;
            }

            if (!int.TryParse(txtYear.Text, out int year) || year < 1990 || year > DateTime.Now.Year)
            {
                MessageBox.Show("Năm sản xuất không hợp lệ!", "Thông báo");
                return;
            }

            // TODO: Lưu vào database
            // Hiện tại chỉ đóng cửa sổ với DialogResult = true
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}