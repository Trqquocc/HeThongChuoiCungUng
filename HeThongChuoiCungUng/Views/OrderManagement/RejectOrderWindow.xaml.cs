// RejectOrderWindow.xaml.cs
using System;
using System.Windows;

namespace HeThongChuoiCungUng.Views.OrderManagement
{
    public partial class RejectOrderWindow : Window
    {
        public string RejectReason { get; private set; }

        public RejectOrderWindow()
        {
            InitializeComponent();
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }

        private void ConfirmReject_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtReason.Text))
            {
                MessageBox.Show("Vui lòng nhập lý do từ chối!", "Thông báo");
                return;
            }

            RejectReason = txtReason.Text.Trim();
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