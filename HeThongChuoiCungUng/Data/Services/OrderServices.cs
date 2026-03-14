using System;
using System.Collections.Generic;
using System.Linq;
using HeThongChuoiCungUng.Data;

namespace HeThongChuoiCungUng.Services
{
    public class OrderService
    {
        public static OrderSummaryInfo GetOrderSummary(string farmerId)
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    var pendingCount = db.ChiTietDonHangs
                        .Where(ct => ct.ID_NongDan == farmerId &&
                                    ct.DonHang != null &&
                                    ct.DonHang.TrangThai == "cho_xac_nhan")
                        .Select(ct => ct.ID_DonHang)
                        .Distinct()
                        .Count();

                    var processingCount = db.ChiTietDonHangs
                        .Where(ct => ct.ID_NongDan == farmerId &&
                                    ct.DonHang != null &&
                                    (ct.DonHang.TrangThai == "da_duyet" ||
                                     ct.DonHang.TrangThai == "da_dong_goi" ||
                                     ct.DonHang.TrangThai == "dang_giao"))
                        .Select(ct => ct.ID_DonHang)
                        .Distinct()
                        .Count();

                    var completedCount = db.ChiTietDonHangs
                        .Where(ct => ct.ID_NongDan == farmerId &&
                                    ct.DonHang != null &&
                                    ct.DonHang.TrangThai == "hoan_thanh")
                        .Select(ct => ct.ID_DonHang)
                        .Distinct()
                        .Count();

                    return new OrderSummaryInfo
                    {
                        PendingCount = pendingCount,
                        ProcessingCount = processingCount,
                        CompletedCount = completedCount,
                        SummaryText = GetSummaryText(pendingCount, processingCount)
                    };
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting order summary: {ex.Message}");
                return new OrderSummaryInfo
                {
                    PendingCount = 0,
                    ProcessingCount = 0,
                    CompletedCount = 0,
                    SummaryText = "Không có dữ liệu"
                };
            }
        }

        private static string GetSummaryText(int pending, int processing)
        {
            if (pending == 0 && processing == 0)
                return "Không có đơn hàng mới";

            var parts = new List<string>();
            if (pending > 0)
                parts.Add($"{pending} chờ xử lý");
            if (processing > 0)
                parts.Add($"{processing} đang xử lý");

            return string.Join(", ", parts);
        }

    }
}

public class OrderSummaryInfo
{
    public int PendingCount { get; set; }
    public int ProcessingCount { get; set; }
    public int CompletedCount { get; set; }
    public string SummaryText { get; set; }
}

