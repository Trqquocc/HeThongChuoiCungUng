
using System;
using System.Collections.Generic;
using System.Linq;
using HeThongChuoiCungUng.Data;

namespace HeThongChuoiCungUng.Services
{
    public static class DistributorService
    {
        public static List<DonHang> GetTodayDeliveries(string distributorId)
        {
            using (var db = new DBHeThongEntities())
            {
                var today = DateTime.Today;
                return db.DonHangs
                    .Where(dh => dh.ID_NhaPhanPhoi == distributorId &&
                                dh.NgayGiaoDuKien.HasValue &&
                                dh.NgayGiaoDuKien.Value.Date == today)
                    .ToList();
            }
        }

        public static decimal CalculateMonthlyIncome(string distributorId, int month, int year)
        {
            using (var db = new DBHeThongEntities())
            {
                var orders = db.DonHangs
                    .Where(dh => dh.ID_NhaPhanPhoi == distributorId &&
                                dh.TrangThai == "hoan_thanh" &&
                                dh.NgayGiaoThucTe.HasValue &&
                                dh.NgayGiaoThucTe.Value.Month == month &&
                                dh.NgayGiaoThucTe.Value.Year == year)
                    .ToList();

                return orders.Sum(o => o.TongTien ?? 0) * 0.1m; 
            }
        }
    }
}