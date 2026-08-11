namespace SRE_Tekla_API.DTOs
{
    public enum SyncStatus
    {
        Synced = 0, // Đã đồng bộ hoàn toàn giữa DB và Tekla 3D Model
        PendingWriteToTekla = 1,   // PMS đã cập nhật DB, nhưng Tekla chưa nhận (Tekla đang tắt/Offline)
        PendingWriteToDb = 2,      // Tekla thay đổi, chưa đẩy lên DB,
        Error = 3, // Lỗi trong quá trình ghi (VD: Lệch Profile, Sai Index Option)
        Updated = 4, // Đã cập nhật
    }
}
