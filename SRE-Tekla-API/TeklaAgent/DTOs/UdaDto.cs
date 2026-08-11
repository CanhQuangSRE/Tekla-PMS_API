using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TeklaAgent.DTOs
{
    #region Attribute Tab & Attribute
    public class UdaAttributeDto
    {
        public string AttributeName { get; set; }
        public string Label { get; set; }
        public string DataType { get; set; } // option, string, integer, float, ...
        public List<string> Options { get; set; } = new List<string>();
        public int DefaultIndex { get; set; }
        public object CurrentValue { get; set; } // Giá trị lấy từ Tekla Model (nếu có partId)
    }

    public class UdaTabResponseDto
    {
        public string RawTabId { get; set; }
        public string DisplayTabName { get; set; }
        public List<UdaAttributeDto> Attributes { get; set; } = new List<UdaAttributeDto>();
    }

    public class GetUdaRequestDto
    {
        public string TabName { get; set; }
        public string InpFilePath { get; set; } // Đường dẫn tới file objects.inp (hoặc để null dùng file mặc định)
        public int? PartId { get; set; }        // ID của Part trong Tekla (Tùy chọn - để đọc giá trị)
    }
    #endregion

    #region Yêu cầu gửi lên
    public class GetAllUdaValuesRequestDto
    {
        public string TabName { get; set; }
        public string InpFilePath { get; set; }
    }

    public class PartUdaRecordDto
    {
        public int PartId { get; set; }
        public string PartName { get; set; }
        public string PartGuid { get; set; }
        public string AssemblyMark { get; set; }
        public Dictionary<string, object> UdaValues { get; set; } = new Dictionary<string, object>();
    }

    public class GetAllUdaValuesResponseDto
    {
        public string RawTabId { get; set; }
        public string DisplayTabName { get; set; }
        public int TotalParts { get; set; }
        public List<PartUdaRecordDto> Data { get; set; } = new List<PartUdaRecordDto>();
    }
    #endregion

    #region Beam Detail
    public class BeamDetailDto
    {
        // Định danh
        public int PartId { get; set; }
        public string Guid { get; set; }
        public string Name { get; set; }
        public string Profile { get; set; }
        public string Material { get; set; }
        public string Class { get; set; }
        public string Finish { get; set; }

        // Số hiệu (Mark)
        public string PartMark { get; set; }
        public string AssemblyMark { get; set; }

        // Thông số vật lý / Hình học
        public double Length { get; set; }
        public double Weight { get; set; }
        public double Volume { get; set; }

        // Các thuộc tính UDA Custom (pipe_attributes)
        public PipeAttributesDto PipeAttributes { get; set; } = new PipeAttributesDto();
    }

    public class PipeAttributesDto
    {
        public string ProjectCode { get; set; } = string.Empty;
        public string FacilityCode { get; set; } = string.Empty;
        public string Level1Code { get; set; } = string.Empty;
        public string Level2Code { get; set; } = string.Empty;
        public string Level3Code { get; set; } = string.Empty;
        public string Level4Code { get; set; } = string.Empty;
        public string PieceMark { get; set; } = string.Empty;
    }
    #endregion

    #region Part UDA
    // DTO cho API 1: Lấy thông tin Beam ngắn gọn
    public class BeamSimpleDto
    {
        public int PartId { get; set; }
        public string Guid { get; set; }
        public string Name { get; set; }
        public string Profile { get; set; }
        public string Material { get; set; }
        public string Class { get; set; }
        public string PartMark { get; set; }
        public string AssemblyMark { get; set; }
        public string ObjectType { get; set; }
    }

    // DTO cho API 2 Request: Yêu cầu lấy UDAs của 1 Part
    public class GetPartUdaRequestDto
    {
        public int PartId { get; set; }
        public string InpFilePath { get; set; } // Đường dẫn file objects.inp
    }

    // DTO cho API 2 Response: Trả về dữ liệu UDA động theo từng Tab
    public class PartDynamicUdaResponseDto
    {
        public int PartId { get; set; }
        public string PartName { get; set; }
        public string Guid { get; set; }
        public List<UdaTabValueDto> Tabs { get; set; } = new List<UdaTabValueDto>();
    }

    public class UdaTabValueDto
    {
        public string RawTabId { get; set; }
        public string DisplayTabName { get; set; }
        public Dictionary<string, object> UdaValues { get; set; } = new Dictionary<string, object>();
    }
    #endregion

    #region Set Part UDA
    public class SetPartUdaRequestDto
    {
        public int PartId { get; set; }
        public string Guid { get; set; }

        // Danh sách các cặp Key-Value cần ghi vào UDA của Part/Assembly (Pipe attributes)
        public Dictionary<string, object> PipeAttributes { get; set; } = new Dictionary<string, object>();

        // Danh sách các cặp Key-Value cần ghi vào UDA của Weld/Joint (Weld attributes)
        public Dictionary<string, object> WeldAttributes { get; set; } = new Dictionary<string, object>();
    }

    public class SetPartUdaResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int UpdatedCount { get; set; }
    }
    #endregion

    #region SetGlobalProjectInfoRequestDto
    public class SetGlobalProjectInfoRequestDto
    {
        public string ProjectCode { get; set; }
        public string FacilityCode { get; set; }
    }

    public class SetGlobalProjectInfoResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int TotalObjectsUpdated { get; set; }
    }
    #endregion

    #region Delete Parts
    public class DeletePartsRequestDto
    {
        public List<int> PartIds { get; set; } = new List<int>();
    }

    public class DeletePartsResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int DeletedCount { get; set; }
    }
    #endregion

    #region Update Color
    public class UpdateColorRequestDto
    {
        public List<int> PartIds { get; set; } = new List<int>();
        public string ColorClass { get; set; } = "1"; // Mã Class màu của Tekla (vd: "1", "2", "3", "4"...)
    }

    public class UpdateColorResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int UpdatedCount { get; set; }
    }
    #endregion

    #region Bulk Set Part UDA
    public class SetBulkPartUdaRequestDto
    {
        public List<SetPartUdaItemDto> Items { get; set; } = new List<SetPartUdaItemDto>();
    }

    public class SetPartUdaItemDto
    {
        public int PartId { get; set; }
        public string Guid { get; set; } = string.Empty;
        public Dictionary<string, object> PipeAttributes { get; set; } = new Dictionary<string, object>();
        public Dictionary<string, object> WeldAttributes { get; set; } = new Dictionary<string, object>();
    }
    #endregion
}
