using Microsoft.EntityFrameworkCore;
using SRE_Tekla_API.Data; // AppDbContext
using SRE_Tekla_API.DTOs;
using SRE_Tekla_API.Entities;
using SRE_Tekla_API.Interface;

namespace SRE_Tekla_API.Services
{
    public class TeklaSyncService : ITeklaSyncService
    {
        private readonly ApplicationDbContext _context;
        private readonly ITeklaService _teklaService; // Service giao tiếp với TeklaAgent

        public TeklaSyncService(ApplicationDbContext context, ITeklaService teklaService)
        {
            _context = context;
            _teklaService = teklaService;
        }
        #region Sync Tekla Model to Database
        public async Task<SyncResultDto> SyncTeklaModelToDbAsync(SyncModelRequestDto request, string currentUser)
        {
            var result = new SyncResultDto();

            // 1. Lấy toàn bộ danh sách Parts từ Tekla Model
            var beams = await _teklaService.GetSimpleBeamsAsync();
            result.TotalPartsProcessed = beams.Count;

            foreach (var beam in beams)
            {
                try
                {
                    // 2. Lấy chi tiết UDAs của từng Part
                    var udaResponse = await _teklaService.GetPartUdasAsync(new GetPartUdaRequestDto
                    {
                        PartId = beam.PartId,
                        InpFilePath = request.InpFilePath
                    });

                    // Lấy dictionary chứa các giá trị UDA (Nếu rỗng thì dùng Dictionary trống)
                    var pipeUdas = udaResponse?.Tabs?.FirstOrDefault(t => t.RawTabId == "pipe_attributes")?.UdaValues
                                   ?? new Dictionary<string, object>();
                    var weldUdas = udaResponse?.Tabs?.FirstOrDefault(t => t.RawTabId == "weld_attributes")?.UdaValues
                                   ?? new Dictionary<string, object>();

                    #region 1. SYNC TEKLA_PIECEMARKDATA (LƯU TẤT CẢ PART, KỂ CẢ CHƯA CÓ UDA)

                    // Lấy PieceMark từ UDA
                    //string rawPieceMark = GetStringVal(pipeUdas, "pieceMark");
                    //string finalPieceMark = !string.IsNullOrEmpty(rawPieceMark) ? rawPieceMark : (beam.Name ?? "");

                    string finalPieceMark = GetStringVal(pipeUdas, "pieceMark");

                    var existingPiece = await _context.Tekla_PieceMarkDatas
                        .FirstOrDefaultAsync(x => x.TeklaObjectID == beam.Guid);

                    if (existingPiece == null)
                    {
                        var newPiece = new Tekla_PieceMarkData
                        {
                            TeklaObjectID = beam.Guid,
                            TeklaPartID = beam.PartId,
                            ProjectCode = GetStringVal(pipeUdas, "projectCode"),
                            FacilityCode = GetStringVal(pipeUdas, "facilityCode"),
                            Level1Code = GetStringVal(pipeUdas, "level1Code"),
                            Level2Code = GetStringVal(pipeUdas, "level2Code"),
                            Level3Code = GetStringVal(pipeUdas, "level3Code"),
                            Level4Code = GetStringVal(pipeUdas, "level4Code"),
                            PieceMarkNo = finalPieceMark,
                            SyncStatus = SyncStatus.Synced,
                            ObjectType = beam.ObjectType,
                            CreatedBy = currentUser,
                            CreatedAt = DateTime.Now
                        };
                        _context.Tekla_PieceMarkDatas.Add(newPiece);
                        result.PieceMarkAdded++;
                    }
                    else
                    {
                        existingPiece.TeklaPartID = beam.PartId;
                        existingPiece.ProjectCode = GetStringVal(pipeUdas, "projectCode");
                        existingPiece.FacilityCode = GetStringVal(pipeUdas, "facilityCode");
                        existingPiece.Level1Code = GetStringVal(pipeUdas, "level1Code");
                        existingPiece.Level2Code = GetStringVal(pipeUdas, "level2Code");
                        existingPiece.Level3Code = GetStringVal(pipeUdas, "level3Code");
                        existingPiece.Level4Code = GetStringVal(pipeUdas, "level4Code");
                        existingPiece.PieceMarkNo = finalPieceMark;
                        existingPiece.SyncStatus = SyncStatus.Synced;
                        existingPiece.UpdatedBy = currentUser;
                        existingPiece.UpdatedAt = DateTime.Now;
                        existingPiece.ObjectType = beam.ObjectType;

                        result.PieceMarkUpdated++;
                    }
                    #endregion

                    #region 2. SYNC TEKLA_JOINTDATA (LƯU TẤT CẢ MỐI HÀN / CHƯA CÓ JOINTNO VẪN LƯU)

                    var existingJoint = await _context.Tekla_JointDatas
                        .FirstOrDefaultAsync(x => x.TeklaObjectID == beam.Guid);

                    int levelCodeInt = GetIntVal(weldUdas, "levelCode");
                    //string levelDataType = levelCodeInt > 0 ? $"LV{levelCodeInt}" : "";
                    string levelDataType = levelCodeInt > 0 ? $"{levelCodeInt}" : "";


                    if (existingJoint == null)
                    {
                        var newJoint = new Tekla_JointData
                        {
                            TeklaObjectID = beam.Guid,
                            TeklaPartID = beam.PartId,
                            ProjectCode = GetStringVal(weldUdas, "weld_projectCode"),
                            FacilityCode = GetStringVal(weldUdas, "weld_facilityCode"),
                            Level1Code = GetStringVal(pipeUdas, "level1Code"),
                            Level2Code = GetStringVal(pipeUdas, "level2Code"),
                            Level3Code = GetStringVal(pipeUdas, "level3Code"),
                            Level4Code = GetStringVal(pipeUdas, "level4Code"),
                            JointNo = GetStringVal(weldUdas, "jointNo"), 
                            Component1 = GetStringVal(weldUdas, "Component1No"),
                            Component2 = GetStringVal(weldUdas, "Component2No"),
                            LevelDataType = levelDataType,
                            ProductNo = GetStringVal(weldUdas, "productNo"),
                            VisualCheckResult = GetIntVal(weldUdas, "visualCheckResult"),
                            WeldingActualFinish = GetIntVal(weldUdas, "weldingActualFinish"),
                            ObjectType = beam.ObjectType,
                            SyncStatus = SyncStatus.Synced,
                            CreatedBy = currentUser,
                            CreatedAt = DateTime.Now
                        };
                        _context.Tekla_JointDatas.Add(newJoint);
                        result.JointAdded++;
                    }
                    else
                    {
                        existingJoint.TeklaPartID = beam.PartId;
                        existingJoint.ProjectCode = GetStringVal(weldUdas, "weld_projectCode");
                        existingJoint.FacilityCode = GetStringVal(weldUdas, "weld_facilityCode");
                        existingJoint.Level1Code = GetStringVal(pipeUdas, "level1Code");
                        existingJoint.Level2Code = GetStringVal(pipeUdas, "level2Code");
                        existingJoint.Level3Code = GetStringVal(pipeUdas, "level3Code");
                        existingJoint.Level4Code = GetStringVal(pipeUdas, "level4Code");
                        existingJoint.JointNo = GetStringVal(weldUdas, "jointNo");
                        existingJoint.Component1 = GetStringVal(weldUdas, "Component1No");
                        existingJoint.Component2 = GetStringVal(weldUdas, "Component2No");
                        existingJoint.LevelDataType = levelDataType;
                        existingJoint.ProductNo = GetStringVal(weldUdas, "productNo");
                        existingJoint.VisualCheckResult = GetIntVal(weldUdas, "visualCheckResult");
                        existingJoint.WeldingActualFinish = GetIntVal(weldUdas, "weldingActualFinish");
                        existingJoint.SyncStatus = SyncStatus.Synced;
                        existingJoint.UpdatedBy = currentUser;
                        existingJoint.UpdatedAt = DateTime.Now;
                        existingJoint.ObjectType = beam.ObjectType;

                        result.JointUpdated++;
                    }
                    #endregion
                }
                catch (Exception ex)
                {
                    result.Errors.Add($"Error PartId {beam.PartId} ({beam.Guid}): {ex.Message}");
                }
            }

            await _context.SaveChangesAsync();
            return result;
        }
        #endregion

        #region Sync PMS Data to Database and Tekla Models
        //public async Task<bool> PushPmsDataToDbAndTeklaAsync(UpdateUdaFromPmsDto dto, string updatedBy)
        //{
        //    // ==========================================
        //    // BƯỚC 1: CẬP NHẬT DỮ LIỆU VÀO DATABASE
        //    // ==========================================
        //    var pieceEntity = await _context.Tekla_PieceMarkDatas
        //        .FirstOrDefaultAsync(x => x.TeklaObjectID == dto.TeklaObjectID || (dto.TeklaPartID > 0 && x.TeklaPartID == dto.TeklaPartID));

        //    var jointEntity = await _context.Tekla_JointDatas
        //        .FirstOrDefaultAsync(x => x.TeklaObjectID == dto.TeklaObjectID || (dto.TeklaPartID > 0 && x.TeklaPartID == dto.TeklaPartID));

        //    if (pieceEntity == null && jointEntity == null)
        //    {
        //        return false; // Không tìm thấy bản ghi trong DB
        //    }

        //    // Gán dữ liệu cho PieceMark (Nếu có)
        //    if (pieceEntity != null)
        //    {
        //        if (dto.ProjectCode != null) pieceEntity.ProjectCode = dto.ProjectCode;
        //        if (dto.FacilityCode != null) pieceEntity.FacilityCode = dto.FacilityCode;
        //        if (dto.PieceMark != null) pieceEntity.PieceMarkNo = dto.PieceMark;
        //        if (dto.Level1Code != null) pieceEntity.Level1Code = dto.Level1Code;
        //        if (dto.Level2Code != null) pieceEntity.Level2Code = dto.Level2Code;
        //        if (dto.Level3Code != null) pieceEntity.Level3Code = dto.Level3Code;
        //        if (dto.Level4Code != null) pieceEntity.Level4Code = dto.Level4Code;

        //        pieceEntity.SyncStatus = SyncStatus.Updated;
        //        pieceEntity.UpdatedBy = updatedBy;
        //        pieceEntity.UpdatedAt = DateTime.Now;
        //    }

        //    // Gán dữ liệu cho JointData (Nếu có)
        //    if (jointEntity != null)
        //    {
        //        // --- Các trường chung (Project & Structure Level) ---
        //        if (dto.ProjectCode != null) jointEntity.ProjectCode = dto.ProjectCode;
        //        if (dto.FacilityCode != null) jointEntity.FacilityCode = dto.FacilityCode;
        //        if (dto.Level1Code != null) jointEntity.Level1Code = dto.Level1Code;
        //        if (dto.Level2Code != null) jointEntity.Level2Code = dto.Level2Code;
        //        if (dto.Level3Code != null) jointEntity.Level3Code = dto.Level3Code;
        //        if (dto.Level4Code != null) jointEntity.Level4Code = dto.Level4Code;

        //        if (dto.JointNo != null) jointEntity.JointNo = dto.JointNo;
        //        if (dto.Component1No != null) jointEntity.Component1 = dto.Component1No;
        //        if (dto.Component2No != null) jointEntity.Component2 = dto.Component2No;
        //        if (dto.VisualCheckResult.HasValue) jointEntity.VisualCheckResult = dto.VisualCheckResult.Value;
        //        if (dto.WeldingActualFinish.HasValue) jointEntity.WeldingActualFinish = dto.WeldingActualFinish.Value;

        //        jointEntity.SyncStatus = SyncStatus.Updated;
        //        jointEntity.UpdatedBy = updatedBy;
        //        jointEntity.UpdatedAt = DateTime.Now;
        //    }

        //    await _context.SaveChangesAsync();

        //    // ==========================================
        //    // BƯỚC 2: GHI NGƯỢC (WRITE-BACK) LÊN TEKLA MODEL
        //    // ==========================================
        //    try
        //    {
        //        // Chuẩn bị dictionary các UDA cần set lại trong Tekla
        //        var pipeUdasToSet = new Dictionary<string, object>();
        //        var weldUdasToSet = new Dictionary<string, object>();

        //        if (dto.ProjectCode != null) pipeUdasToSet["projectCode"] = dto.ProjectCode;
        //        if (dto.FacilityCode != null) pipeUdasToSet["facilityCode"] = dto.FacilityCode;
        //        if (dto.PieceMark != null) pipeUdasToSet["pieceMark"] = dto.PieceMark;
        //        if (dto.Level1Code != null) pipeUdasToSet["level1Code"] = dto.Level1Code;
        //        if (dto.Level2Code != null) pipeUdasToSet["level2Code"] = dto.Level2Code;
        //        if (dto.Level3Code != null) pipeUdasToSet["level3Code"] = dto.Level3Code;
        //        if (dto.Level4Code != null) pipeUdasToSet["level4Code"] = dto.Level4Code;

        //        if (dto.JointNo != null) weldUdasToSet["jointNo"] = dto.JointNo;
        //        if (dto.Component1No != null) weldUdasToSet["Component1No"] = dto.Component1No;
        //        if (dto.Component2No != null) weldUdasToSet["Component2No"] = dto.Component2No;
        //        if (dto.VisualCheckResult.HasValue) weldUdasToSet["visualCheckResult"] = dto.VisualCheckResult.Value;
        //        if (dto.WeldingActualFinish.HasValue) weldUdasToSet["weldingActualFinish"] = dto.WeldingActualFinish.Value;

        //        int targetPartId = dto.TeklaPartID ?? pieceEntity?.TeklaPartID ?? jointEntity?.TeklaPartID ?? 0;

        //        // Gọi ITeklaService đẩy dữ liệu xuống Agent/Tekla Open API
        //        if (targetPartId > 0)
        //        {
        //            await _teklaService.SetPartUdasAsync(new SetPartUdaRequestDto
        //            {
        //                PartId = targetPartId,
        //                Guid = dto.TeklaObjectID,
        //                PipeAttributes = pipeUdasToSet,
        //                WeldAttributes = weldUdasToSet
        //            });
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        // Lưu vết nếu việc ghi lên Tekla Model thất bại (DB vẫn đã được lưu)
        //        // Bạn có thể đánh dấu SyncStatus = SyncFailed
        //        if (pieceEntity != null) pieceEntity.SyncStatus = SyncStatus.Error;
        //        if (jointEntity != null) jointEntity.SyncStatus = SyncStatus.Error;
        //        await _context.SaveChangesAsync();

        //        throw new Exception($"Đã lưu Database nhưng gặp lỗi khi ghi lên Tekla Model: {ex.Message}");
        //    }

        //    return true;
        //}
        #endregion
        
        #region Helper Extractor
        private string GetStringVal(Dictionary<string, object> dict, string key)
        {
            if (dict.TryGetValue(key, out var val) && val != null)
            {
                return val.ToString()?.Trim() ?? "";
            }
            return "";
        }

        private int GetIntVal(Dictionary<string, object> dict, string key)
        {
            if (dict.TryGetValue(key, out var val) && val != null)
            {
                if (int.TryParse(val.ToString(), out int res)) return res;
            }
            return 0;
        }
        #endregion

        #region Set Global Project Info (ProjectCode & FacilityCode) for all Tekla Objects
        public async Task<SetGlobalProjectInfoResponseDto> SetGlobalProjectInfoAndDbAsync(SetGlobalProjectInfoRequestDto dto, string updatedBy)
        {
            // 1. Gọi TeklaAgent để cập nhật UDA cho tất cả đối tượng trên 3D Model
            var agentResult = await _teklaService.SetGlobalProjectInfoAsync(dto);

            if (!agentResult.Success)
            {
                return agentResult;
            }

            // 2. Cập nhật đồng loạt vào Database (Cả 2 bảng Tekla_PieceMarkData và Tekla_JointData)
            var now = DateTime.Now;

            var pieceList = await _context.Tekla_PieceMarkDatas.ToListAsync();
            foreach (var piece in pieceList)
            {
                if (!string.IsNullOrEmpty(dto.ProjectCode)) piece.ProjectCode = dto.ProjectCode;
                if (!string.IsNullOrEmpty(dto.FacilityCode)) piece.FacilityCode = dto.FacilityCode;
                piece.SyncStatus = SyncStatus.Updated;
                piece.UpdatedBy = updatedBy;
                piece.UpdatedAt = now;
            }

            var jointList = await _context.Tekla_JointDatas.ToListAsync();
            foreach (var joint in jointList)
            {
                if (!string.IsNullOrEmpty(dto.ProjectCode)) joint.ProjectCode = dto.ProjectCode;
                if (!string.IsNullOrEmpty(dto.FacilityCode)) joint.FacilityCode = dto.FacilityCode;
                joint.SyncStatus = SyncStatus.Updated;
                joint.UpdatedBy = updatedBy;
                joint.UpdatedAt = now;
            }

            await _context.SaveChangesAsync();

            return agentResult;
        }
        #endregion



        #region Sync Piecemark Data to Tekla Model
        //public async Task<PmsSyncResponseDto> SyncCuttingPiecemarkAsync(PmsCuttingSyncRequestDto dto, string updatedBy)
        //{
        //    var response = new PmsSyncResponseDto { Success = true };
        //    var now = DateTime.Now;

        //    foreach (var item in dto.Piecemarks)
        //    {
        //        try
        //        {
        //            // 1. Tìm bản ghi trong DB theo PieceMarkNo, ProjectCode, FacilityCode
        //            var pieceEntity = await _context.Tekla_PieceMarkDatas
        //                .FirstOrDefaultAsync(x => x.PieceMarkNo == item.PiecemarkNo
        //                                       && x.ProjectCode == dto.ProjectCode
        //                                       && x.FacilityCode == dto.FacilityCode);

        //            if (pieceEntity == null)
        //            {
        //                response.Errors.Add($"Không tìm thấy PiecemarkNo: '{item.PiecemarkNo}' thuộc Project: '{dto.ProjectCode}', Facility: '{dto.FacilityCode}'");
        //                response.FailureCount++;
        //                continue;
        //            }

        //            // 2. Cập nhật dữ liệu trong DB
        //            pieceEntity.CuttingCheckedResult = item.CuttingCheckedResult;
        //            pieceEntity.CuttingDate = item.CuttingCheckedResult == 1 ? item.CuttingDate : null;
        //            pieceEntity.SyncStatus = SyncStatus.Updated;
        //            pieceEntity.UpdatedBy = updatedBy;
        //            pieceEntity.UpdatedAt = now;

        //            // 3. Ghi ngược (Write-Back) trực tiếp lên Tekla 3D Model qua TeklaAgent
        //            if (pieceEntity.TeklaPartID > 0)
        //            {
        //                // Map chính xác giá trị từ PMS sang Index của Option trong Tekla:
        //                // Nếu PMS truyền 1 -> Index 1 ("Yes")
        //                // Nếu PMS truyền 2 -> Index 2 ("No")
        //                // Nếu PMS truyền khác/0 -> Index 0 ("")
        //                int teklaOptionIndex = item.CuttingCheckedResult switch
        //                {
        //                    1 => 1, // Yes
        //                    2 => 2, // No
        //                    _ => 0  // Empty / Not set
        //                };

        //                var pipeUdasToSet = new Dictionary<string, object>
        //                    {
        //                        { "cuttingCheck1", teklaOptionIndex }
        //                    };

        //                await _teklaService.SetPartUdasAsync(new SetPartUdaRequestDto
        //                {
        //                    PartId = pieceEntity.TeklaPartID,
        //                    Guid = pieceEntity.TeklaObjectID,
        //                    PipeAttributes = pipeUdasToSet
        //                });
        //            }

        //            response.SuccessCount++;
        //            response.PartIds.Add(pieceEntity.TeklaPartID);
        //        }
        //        catch (Exception ex)
        //        {
        //            response.Errors.Add($"Lỗi xử lý PieceMarkNo '{item.PiecemarkNo}': {ex.Message}");
        //            response.FailureCount++;
        //        }
        //    }

        //    await _context.SaveChangesAsync();
        //    response.Message = $"Đã xử lý xong Cutting có PartIds {string.Join(", ", response.PartIds)}: Thành công {response.SuccessCount}, Thất bại {response.FailureCount}";
        //    return response;
        //}
        #endregion

        #region Sync PMS Data for Joint (Fitup / NDT) to Tekla Model
        //public async Task<PmsSyncResponseDto> SyncFitupNdtJointAsync(PmsJointSyncRequestDto dto, string updatedBy)
        //{
        //    var response = new PmsSyncResponseDto { Success = true };
        //    var now = DateTime.Now;

        //    foreach (var item in dto.Joints)
        //    {
        //        try
        //        {
        //            // 1. Tìm bản ghi Joint trong DB theo JointNo, ProjectCode, FacilityCode
        //            var jointEntity = await _context.Tekla_JointDatas
        //                .FirstOrDefaultAsync(x => x.JointNo == item.JointNo
        //                                       && x.ProjectCode == dto.ProjectCode
        //                                       && x.FacilityCode == dto.FacilityCode);

        //            if (jointEntity == null)
        //            {
        //                response.Errors.Add($"Không tìm thấy JointNo: '{item.JointNo}' thuộc Project: '{dto.ProjectCode}', Facility: '{dto.FacilityCode}'");
        //                response.FailureCount++;
        //                continue;
        //            }

        //            // 2. Cập nhật dữ liệu vào Database
        //            if (!string.IsNullOrEmpty(item.Component1No)) jointEntity.Component1 = item.Component1No;
        //            if (!string.IsNullOrEmpty(item.Component2No)) jointEntity.Component2 = item.Component2No;
        //            if (!string.IsNullOrEmpty(item.ProductNo)) jointEntity.ProductNo = item.ProductNo;
        //            if (!string.IsNullOrEmpty(item.LevelCode)) jointEntity.LevelDataType = item.LevelCode;

        //            if (item.FitupCheckResult.HasValue)
        //            {
        //                jointEntity.FitupCheckResult = item.FitupCheckResult.Value;
        //                jointEntity.FitupDate = item.FitupCheckResult.Value == 1 ? item.FitupDate : null;
        //            }

        //            if (item.NDTCheckResult.HasValue)
        //            {
        //                jointEntity.NDTCheckResult = item.NDTCheckResult.Value;
        //                jointEntity.NDTDate = item.NDTCheckResult.Value == 1 ? item.NDTDate : null;
        //            }

        //            jointEntity.SyncStatus = SyncStatus.Updated;
        //            jointEntity.UpdatedBy = updatedBy;
        //            jointEntity.UpdatedAt = now;

        //            // 3. Ghi ngược (Write-Back) các trường Weld attributes lên Tekla 3D Model qua TeklaAgent
        //            if (jointEntity.TeklaPartID > 0)
        //            {
        //                var weldUdasToSet = new Dictionary<string, object>
        //        {
        //            // Thông tin dự án
        //            { "weld_projectCode", dto.ProjectCode ?? "" },
        //            { "weld_facilityCode", dto.FacilityCode ?? "" },

        //            // Định danh Mối hàn & Cấu kiện
        //            { "jointNo", item.JointNo ?? "" },
        //            { "productNo", !string.IsNullOrEmpty(item.ProductNo) ? item.ProductNo : jointEntity.ProductNo },
        //            { "Component1No", !string.IsNullOrEmpty(item.Component1No) ? item.Component1No : jointEntity.Component1 },
        //            { "Component2No", !string.IsNullOrEmpty(item.Component2No) ? item.Component2No : jointEntity.Component2 },

        //            // Option: levelCode (0=rỗng, 1=1=LV1, 2=2=LV2, 3=3=LV3, 4=4=LV4)
        //            { "levelCode", MapLevelCodeToOptionIndex(item.LevelCode) }
        //        };

        //                // Option: fitUpCheck (0="", 1="Yes", 2="No")
        //                if (item.FitupCheckResult.HasValue)
        //                {
        //                    weldUdasToSet["fitUpCheck"] = MapCheckResultToTeklaOptionIndex(item.FitupCheckResult.Value);
        //                }

        //                // Option: ndtCheck (0="", 1="Yes", 2="No")
        //                if (item.NDTCheckResult.HasValue)
        //                {
        //                    weldUdasToSet["ndtCheck"] = MapCheckResultToTeklaOptionIndex(item.NDTCheckResult.Value);
        //                }

        //                await _teklaService.SetPartUdasAsync(new SetPartUdaRequestDto
        //                {
        //                    PartId = jointEntity.TeklaPartID,
        //                    Guid = jointEntity.TeklaObjectID,
        //                    WeldAttributes = weldUdasToSet
        //                });
        //            }

        //            response.SuccessCount++;
        //            response.PartIds.Add(jointEntity.TeklaPartID);
        //        }
        //        catch (Exception ex)
        //        {
        //            response.Errors.Add($"Lỗi xử lý JointNo '{item.JointNo}': {ex.Message}");
        //            response.FailureCount++;
        //        }
        //    }

        //    await _context.SaveChangesAsync();
        //    response.Message = $"Đã xử lý xong Fitup/NDT có PartIds {string.Join(", ", response.PartIds)}: Thành công {response.SuccessCount}, Thất bại {response.FailureCount}";
        //    return response;
        //}
        #endregion

        #region Sync Piecemark Data to Tekla Model
        public async Task<PmsSyncResponseDto> SyncCuttingPiecemarkAsync(PmsCuttingSyncRequestDto dto, string updatedBy)
        {
            var response = new PmsSyncResponseDto { Success = true };
            var now = DateTime.Now;
            var bulkItemsToUpdate = new List<SetPartUdaItemDto>();

            foreach (var item in dto.Piecemarks)
            {
                try
                {
                    // 1. Tìm bản ghi trong DB theo PieceMarkNo, ProjectCode, FacilityCode
                    var pieceEntity = await _context.Tekla_PieceMarkDatas
                        .FirstOrDefaultAsync(x => x.PieceMarkNo == item.PiecemarkNo
                                               && x.ProjectCode == dto.ProjectCode
                                               && x.FacilityCode == dto.FacilityCode);

                    if (pieceEntity == null)
                    {
                        response.Errors.Add($"Không tìm thấy PiecemarkNo: '{item.PiecemarkNo}' thuộc Project: '{dto.ProjectCode}', Facility: '{dto.FacilityCode}'");
                        response.FailureCount++;
                        continue;
                    }

                    // 2. Cập nhật dữ liệu trong DB
                    pieceEntity.CuttingCheckedResult = item.CuttingCheckedResult;
                    pieceEntity.CuttingDate = item.CuttingCheckedResult == 1 ? item.CuttingDate : null;
                    pieceEntity.SyncStatus = SyncStatus.Updated;
                    pieceEntity.UpdatedBy = updatedBy;
                    pieceEntity.UpdatedAt = now;

                    // 3. Gom thuộc tính UDA vào danh sách Bulk Update
                    if (!string.IsNullOrEmpty(pieceEntity.TeklaObjectID) || pieceEntity.TeklaPartID > 0)
                    {
                        int teklaOptionIndex = item.CuttingCheckedResult switch
                        {
                            1 => 1, // Yes
                            2 => 2, // No
                            _ => 0  // Empty / Not set
                        };

                        bulkItemsToUpdate.Add(new SetPartUdaItemDto
                        {
                            PartId = pieceEntity.TeklaPartID,
                            Guid = pieceEntity.TeklaObjectID, // TRUYỀN GUID ĐỂ MAPPING CHÍNH XÁC
                            PipeAttributes = new Dictionary<string, object>
                    {
                        { "cuttingCheck1", teklaOptionIndex }
                    }
                        });
                    }

                    response.SuccessCount++;
                    response.PartIds.Add(pieceEntity.TeklaPartID);
                }
                catch (Exception ex)
                {
                    response.Errors.Add($"Lỗi xử lý PieceMarkNo '{item.PiecemarkNo}': {ex.Message}");
                    response.FailureCount++;
                }
            }

            await _context.SaveChangesAsync();

            // 4. GỌI 1 LẦN DÙNG BẰNG BULK WRITE SANG TEKLA AGENT
            if (bulkItemsToUpdate.Count > 0)
            {
                await _teklaService.SetBulkPartUdasAsync(new SetBulkPartUdaRequestDto
                {
                    Items = bulkItemsToUpdate
                });
            }

            response.Message = $"Đã xử lý xong Cutting có PartIds {string.Join(", ", response.PartIds)}: Thành công {response.SuccessCount}, Thất bại {response.FailureCount}";
            return response;
        }
        #endregion

        #region Sync PMS Data for Joint (Fitup / NDT) to Tekla Model
        //public async Task<PmsSyncResponseDto> SyncFitupNdtJointAsync(PmsJointSyncRequestDto dto, string updatedBy)
        //{
        //    var response = new PmsSyncResponseDto { Success = true };
        //    var now = DateTime.Now;
        //    var bulkItemsToUpdate = new List<SetPartUdaItemDto>();

        //    foreach (var item in dto.Joints)
        //    {
        //        try
        //        {
        //            // 1. Tìm bản ghi Joint trong DB
        //            var jointEntity = await _context.Tekla_JointDatas
        //                .FirstOrDefaultAsync(x => x.JointNo == item.JointNo
        //                                       && x.ProjectCode == dto.ProjectCode
        //                                       && x.FacilityCode == dto.FacilityCode);

        //            if (jointEntity == null)
        //            {
        //                response.Errors.Add($"Không tìm thấy JointNo: '{item.JointNo}' thuộc Project: '{dto.ProjectCode}', Facility: '{dto.FacilityCode}'");
        //                response.FailureCount++;
        //                continue;
        //            }

        //            // 2. Cập nhật dữ liệu vào Database
        //            if (!string.IsNullOrEmpty(item.Component1No)) jointEntity.Component1 = item.Component1No;
        //            if (!string.IsNullOrEmpty(item.Component2No)) jointEntity.Component2 = item.Component2No;
        //            if (!string.IsNullOrEmpty(item.ProductNo)) jointEntity.ProductNo = item.ProductNo;
        //            if (!string.IsNullOrEmpty(item.LevelCode)) jointEntity.LevelDataType = item.LevelCode;

        //            if (item.FitupCheckResult.HasValue)
        //            {
        //                jointEntity.FitupCheckResult = item.FitupCheckResult.Value;
        //                jointEntity.FitupDate = item.FitupCheckResult.Value == 1 ? item.FitupDate : null;
        //            }

        //            if (item.NDTCheckResult.HasValue)
        //            {
        //                jointEntity.NDTCheckResult = item.NDTCheckResult.Value;
        //                jointEntity.NDTDate = item.NDTCheckResult.Value == 1 ? item.NDTDate : null;
        //            }

        //            jointEntity.SyncStatus = SyncStatus.Updated;
        //            jointEntity.UpdatedBy = updatedBy;
        //            jointEntity.UpdatedAt = now;

        //            // 3. Gom thuộc tính UDA vào danh sách Bulk Update
        //            if (!string.IsNullOrEmpty(jointEntity.TeklaObjectID) || jointEntity.TeklaPartID > 0)
        //            {
        //                var weldUdasToSet = new Dictionary<string, object>
        //        {
        //            { "weld_projectCode", dto.ProjectCode ?? "" },
        //            { "weld_facilityCode", dto.FacilityCode ?? "" },
        //            { "jointNo", item.JointNo ?? "" },
        //            { "productNo", !string.IsNullOrEmpty(item.ProductNo) ? item.ProductNo : jointEntity.ProductNo },
        //            { "Component1No", !string.IsNullOrEmpty(item.Component1No) ? item.Component1No : jointEntity.Component1 },
        //            { "Component2No", !string.IsNullOrEmpty(item.Component2No) ? item.Component2No : jointEntity.Component2 },
        //            { "levelCode", MapLevelCodeToOptionIndex(item.LevelCode) }
        //        };

        //                if (item.FitupCheckResult.HasValue)
        //                {
        //                    weldUdasToSet["fitUpCheck"] = MapCheckResultToTeklaOptionIndex(item.FitupCheckResult.Value);
        //                }

        //                if (item.NDTCheckResult.HasValue)
        //                {
        //                    weldUdasToSet["ndtCheck"] = MapCheckResultToTeklaOptionIndex(item.NDTCheckResult.Value);
        //                }

        //                bulkItemsToUpdate.Add(new SetPartUdaItemDto
        //                {
        //                    PartId = jointEntity.TeklaPartID,
        //                    Guid = jointEntity.TeklaObjectID, // TRUYỀN GUID LÀM ĐỊNH DANH CHÍNH
        //                    WeldAttributes = weldUdasToSet
        //                });
        //            }

        //            response.SuccessCount++;
        //            response.PartIds.Add(jointEntity.TeklaPartID);
        //        }
        //        catch (Exception ex)
        //        {
        //            response.Errors.Add($"Lỗi xử lý JointNo '{item.JointNo}': {ex.Message}");
        //            response.FailureCount++;
        //        }
        //    }

        //    await _context.SaveChangesAsync();

        //    // 4. GỌI 1 LẦN DÙNG BẰNG BULK WRITE SANG TEKLA AGENT
        //    if (bulkItemsToUpdate.Count > 0)
        //    {
        //        await _teklaService.SetBulkPartUdasAsync(new SetBulkPartUdaRequestDto
        //        {
        //            Items = bulkItemsToUpdate
        //        });
        //    }

        //    response.Message = $"Đã xử lý xong Fitup/NDT có PartIds {string.Join(", ", response.PartIds)}: Thành công {response.SuccessCount}, Thất bại {response.FailureCount}";
        //    return response;
        //}
        #endregion

        #region Sync PMS Data for Joint (Fitup / NDT) to Tekla Model
        public async Task<PmsSyncResponseDto> SyncFitupNdtJointAsync(PmsJointSyncRequestDto dto, string updatedBy)
        {
            var response = new PmsSyncResponseDto { Success = true };
            var now = DateTime.Now;
            var bulkItemsToUpdate = new List<SetPartUdaItemDto>();

            foreach (var item in dto.Joints)
            {
                try
                {
                    // 1. TÌM CHÍNH XÁC BẢN GHI DỰA TRÊN ĐỊNH DANH (JointNo + ProductNo + Component1 + Component2)
                    var jointEntity = await _context.Tekla_JointDatas
                        .FirstOrDefaultAsync(x => x.ProjectCode == dto.ProjectCode
                                               && x.FacilityCode == dto.FacilityCode
                                               && x.JointNo == item.JointNo
                                               && (string.IsNullOrEmpty(item.ProductNo) || x.ProductNo == item.ProductNo)
                                               && (string.IsNullOrEmpty(item.Component1No) || x.Component1 == item.Component1No)
                                               && (string.IsNullOrEmpty(item.Component2No) || x.Component2 == item.Component2No));

                    if (jointEntity == null)
                    {
                        response.Errors.Add($"Không tìm thấy Mối hàn '{item.JointNo}' (Product: '{item.ProductNo}', Comp1: '{item.Component1No}', Comp2: '{item.Component2No}') thuộc Project: '{dto.ProjectCode}', Facility: '{dto.FacilityCode}'");
                        response.FailureCount++;
                        continue;
                    }

                    // 2. CẬP NHẬT DỮ LIỆU KIỂM ĐỊNH VÀO DATABASE
                    if (item.LevelCode.HasValue)
                        jointEntity.LevelDataType = item.LevelCode.Value.ToString();

                    if (item.FitupCheckResult.HasValue)
                    {
                        jointEntity.FitupCheckResult = item.FitupCheckResult.Value;
                        jointEntity.FitupDate = item.FitupCheckResult.Value == 1 ? item.FitupDate : null;
                    }

                    if (item.NDTCheckResult.HasValue)
                    {
                        jointEntity.NDTCheckResult = item.NDTCheckResult.Value;
                        jointEntity.NDTDate = item.NDTCheckResult.Value == 1 ? item.NDTDate : null;
                    }

                    jointEntity.SyncStatus = SyncStatus.Updated;
                    jointEntity.UpdatedBy = updatedBy;
                    jointEntity.UpdatedAt = now;

                    // 3. GOM CÁC THUỘC TÍNH CẦN UPDATE LÊN TEKLA 3D MODEL
                    if (!string.IsNullOrEmpty(jointEntity.TeklaObjectID) || jointEntity.TeklaPartID > 0)
                    {
                        var weldUdasToSet = new Dictionary<string, object>();

                        // Cập nhật levelCode nếu có truyền (int?)
                        if (item.LevelCode.HasValue)
                        {
                            weldUdasToSet["levelCode"] = MapLevelCodeToOptionIndex(item.LevelCode);
                        }

                        // Cập nhật kết quả FitUp (Option: 0="", 1="Yes", 2="No")
                        if (item.FitupCheckResult.HasValue)
                        {
                            weldUdasToSet["fitUpCheck"] = MapCheckResultToTeklaOptionIndex(item.FitupCheckResult.Value);
                        }

                        // Cập nhật kết quả NDT (Option: 0="", 1="Yes", 2="No")
                        if (item.NDTCheckResult.HasValue)
                        {
                            weldUdasToSet["ndtCheck"] = MapCheckResultToTeklaOptionIndex(item.NDTCheckResult.Value);
                        }

                        // Chỉ thêm vào danh sách gửi Agent nếu có thuộc tính UDA thay đổi
                        if (weldUdasToSet.Count > 0)
                        {
                            bulkItemsToUpdate.Add(new SetPartUdaItemDto
                            {
                                PartId = jointEntity.TeklaPartID,
                                Guid = jointEntity.TeklaObjectID, // Định danh chính bằng GUID duy nhất
                                WeldAttributes = weldUdasToSet
                            });
                        }
                    }

                    response.SuccessCount++;
                    response.PartIds.Add(jointEntity.TeklaPartID);
                }
                catch (Exception ex)
                {
                    response.Errors.Add($"Lỗi xử lý JointNo '{item.JointNo}': {ex.Message}");
                    response.FailureCount++;
                }
            }

            await _context.SaveChangesAsync();

            // 4. GỬI BULK UPDATE SANG TEKLA AGENT
            if (bulkItemsToUpdate.Count > 0)
            {
                await _teklaService.SetBulkPartUdasAsync(new SetBulkPartUdaRequestDto
                {
                    Items = bulkItemsToUpdate
                });
            }

            response.Message = $"Đã xử lý xong Fitup/NDT có PartIds {string.Join(", ", response.PartIds)}: Thành công {response.SuccessCount}, Thất bại {response.FailureCount}";
            return response;
        }
        #endregion

        #region Helper Mapping Functions for Tekla Option UDAs
        /// <summary>
        /// Map kết quả kiểm định sang Option Index Tekla: 1 = Yes (Index 1), 2 = No (Index 2), 0 = Rỗng (Index 0)
        /// </summary>
        private int MapCheckResultToTeklaOptionIndex(int result)
        {
            return result switch
            {
                1 => 1, // Yes
                2 => 2, // No
                _ => 0  // Empty / Not set
            };
        }

        /// <summary>
        /// Map mã LevelCode (1, 2, 3, 4) sang Option Index trong Tekla Option List (1..4)
        /// </summary>
        private int MapLevelCodeToOptionIndex(int? levelCode)
        {
            if (!levelCode.HasValue) return 0;

            return levelCode.Value switch
            {
                1 => 1, // 1=LV1
                2 => 2, // 2=LV2
                3 => 3, // 3=LV3
                4 => 4, // 4=LV4
                _ => 0  // Empty / Not set
            };
        }
        #endregion


        #region
        public async Task<DeleteEmptyCodePartsResponseDto> DeleteEmptyCodePartsAsync(DeleteEmptyCodePartsRequestDto dto)
        {
            var response = new DeleteEmptyCodePartsResponseDto();

            // 1. Tìm danh sách bản ghi PieceMarkData bị trống ProjectCode / FacilityCode
            IQueryable<Tekla_PieceMarkData> pieceQuery = _context.Tekla_PieceMarkDatas;
            if (dto.MatchBothEmpty)
            {
                pieceQuery = pieceQuery.Where(x => (x.ProjectCode == null || x.ProjectCode == "")
                                                && (x.FacilityCode == null || x.FacilityCode == ""));
            }
            else
            {
                pieceQuery = pieceQuery.Where(x => (x.ProjectCode == null || x.ProjectCode == "")
                                                || (x.FacilityCode == null || x.FacilityCode == ""));
            }

            var pieceList = await pieceQuery.ToListAsync();

            // 2. Tìm danh sách bản ghi JointData bị trống ProjectCode / FacilityCode
            IQueryable<Tekla_JointData> jointQuery = _context.Tekla_JointDatas;
            if (dto.MatchBothEmpty)
            {
                jointQuery = jointQuery.Where(x => (x.ProjectCode == null || x.ProjectCode == "")
                                               && (x.FacilityCode == null || x.FacilityCode == ""));
            }
            else
            {
                jointQuery = jointQuery.Where(x => (x.ProjectCode == null || x.ProjectCode == "")
                                               || (x.FacilityCode == null || x.FacilityCode == ""));
            }

            var jointList = await jointQuery.ToListAsync();

            if (pieceList.Count == 0 && jointList.Count == 0)
            {
                response.Success = true;
                response.Message = "Không tìm thấy đối tượng nào có ProjectCode và FacilityCode bị trống.";
                return response;
            }

            // 3. Gom danh sách TeklaPartID để xóa trên Tekla Model (nếu được yêu cầu)
            if (dto.DeleteFromTeklaModel)
            {
                var targetPartIds = pieceList.Select(x => x.TeklaPartID)
                    .Union(jointList.Select(x => x.TeklaPartID))
                    .Where(id => id > 0)
                    .Distinct()
                    .ToList();

                if (targetPartIds.Count > 0)
                {
                    var agentResult = await _teklaService.DeletePartsFromAgentAsync(targetPartIds);
                    response.DeletedTeklaModelCount = agentResult.DeletedCount;
                }
            }

            // 4. Xóa dữ liệu trong Database
            _context.Tekla_PieceMarkDatas.RemoveRange(pieceList);
            _context.Tekla_JointDatas.RemoveRange(jointList);
            await _context.SaveChangesAsync();

            response.Success = true;
            response.DeletedPieceMarkDbCount = pieceList.Count;
            response.DeletedJointDbCount = jointList.Count;
            response.Message = $"Đã xóa {pieceList.Count} bản ghi PieceMark, {jointList.Count} bản ghi Joint trong DB" +
                               (dto.DeleteFromTeklaModel ? $" và {response.DeletedTeklaModelCount} đối tượng 3D trên Tekla Model." : ".");

            return response;
        }
        #endregion

        #region 
        public async Task<UpdatePartsColorApiResponseDto> UpdatePartsColorAsync(UpdatePartsColorApiRequestDto dto)
        {
            if (dto.PartIds == null || dto.PartIds.Count == 0)
            {
                return new UpdatePartsColorApiResponseDto
                {
                    Success = false,
                    Message = "Danh sách PartIds không được để trống."
                };
            }

            var agentResult = await _teklaService.UpdatePartsColorAsync(dto.PartIds, dto.ColorClass);
            return agentResult;
        }
        #endregion
    }
}