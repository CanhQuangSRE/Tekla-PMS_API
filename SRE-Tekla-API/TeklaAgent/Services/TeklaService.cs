using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Tekla.Structures.Model;
using Tekla.Structures.Model.Operations;
using Tekla.Structures.ModelInternal;
using TeklaAgent.DTOs;
using TeklaAgent.Models;

namespace TeklaAgent.Services
{
    public class TeklaService : ITeklaService
    {
        #region Export IFC
        public ExportResultDto ExportIfc(IfcExportRequestDto request)
        {
            try
            {
                Model model = new Model();
                if (!model.GetConnectionStatus())
                {
                    return new ExportResultDto
                    {
                        Success = false,
                        Message = "Cannot connect to Tekla Structures. Please ensure the model is open."
                    };
                }

                // Tự tạo đường dẫn mặc định nếu Client truyền rỗng
                string targetPath = request.TargetFilePath;
                if (string.IsNullOrWhiteSpace(targetPath))
                {
                    string modelPath = model.GetInfo().ModelPath;
                    string exportDir = Path.Combine(modelPath, "IFC_Exports");
                    Directory.CreateDirectory(exportDir);
                    targetPath = Path.Combine(exportDir, $"TeklaExport_{DateTime.Now:yyyyMMdd_HHmmss}.ifc");
                }

                // Xóa file cũ nếu đã tồn tại
                if (File.Exists(targetPath))
                {
                    File.Delete(targetPath);
                }

                // Cấu hình Flags
                var flags = new Tekla.Structures.Model.Operations.Operation.IFCExportFlags
                {
                    IncludeAssemblyHierarchy = true,
                    IsBoltsEnabled = true,
                    IsRebarsEnabled = true,
                    IsWeldsEnabled = true,
                    IsGridsEnabled = true,
                    IsPoursEnabled = true,
                    IsSpacesEnabled = false,
                    IsSurfaceTreatmentsAndSurfacesEnabled = true,
                    UseIfcMapConversion = true
                };

                Tekla.Structures.Model.Operations.Operation.IFCExportVersionEnum version =
                    request.Format?.ToUpper() == "IFC4"
                        ? Tekla.Structures.Model.Operations.Operation.IFCExportVersionEnum.IFC4
                        : Tekla.Structures.Model.Operations.Operation.IFCExportVersionEnum.IFC2x3;

                string objectColor = string.IsNullOrWhiteSpace(request.ObjectColor) ? "standard" : request.ObjectColor;

                bool success;
                if (request.ScopeIndex == 0)
                {
                    // Export toàn bộ Model
                    success = Tekla.Structures.Model.Operations.Operation.CreateIFC4ExportFromAll(
                        targetPath,
                        Tekla.Structures.Model.Operations.Operation.IFCExportViewTypeEnum.REFERENCE_VIEW,
                        version,
                        Enumerable.Empty<string>(),
                        Enumerable.Empty<string>(),
                        Tekla.Structures.Model.Operations.Operation.ExportBasePoint.GLOBAL,
                        "__Name__",
                        objectColor,
                        flags,
                        string.Empty);
                }
                else
                {
                    // Export các đối tượng đang chọn (Selected)
                    success = Tekla.Structures.Model.Operations.Operation.CreateIFC4ExportFromSelected(
                        targetPath,
                        Tekla.Structures.Model.Operations.Operation.IFCExportViewTypeEnum.REFERENCE_VIEW,
                        version,
                        Enumerable.Empty<string>(),
                        Enumerable.Empty<string>(),
                        Tekla.Structures.Model.Operations.Operation.ExportBasePoint.GLOBAL,
                        "__Name__",
                        objectColor,
                        flags,
                        string.Empty);
                }

                bool fileExists = File.Exists(targetPath);
                if (success && fileExists)
                {
                    FileInfo fi = new FileInfo(targetPath);
                    return new ExportResultDto
                    {
                        Success = true,
                        Message = "Export IFC file successfully!",
                        OutputFilePath = targetPath,
                        FileSizeBytes = fi.Length
                    };
                }

                return new ExportResultDto
                {
                    Success = false,
                    Message = "Export function did not report an error but no output IFC file was found."
                };

            }
            catch (Exception ex)
            {
                return new ExportResultDto
                {
                    Success = false,
                    Message = $"An error occurred while exporting the IFC file: {ex.Message}"
                };
                
            }

        }
#endregion

        #region Get Color Settings
        public List<string> GetColorSettings()
        {
            List<string> colors = new List<string> { "By object class", "By class", "By phase", "standard" };
            try
            {
                Model model = new Model();
                if (model.GetConnectionStatus())
                {
                    string modelPath = model.GetInfo().ModelPath;
                    string attrDir = Path.Combine(modelPath, "attributes");
                    if (Directory.Exists(attrDir))
                    {
                        var repFiles = Directory.GetFiles(attrDir, "*.rep")
                                                .Select(Path.GetFileNameWithoutExtension);
                        foreach (var f in repFiles)
                        {
                            if (!colors.Contains(f)) colors.Add(f);
                        }
                    }
                }
            }
            catch { }
            return colors;
        }
        #endregion


        #region Get UDA by Tab
        private static readonly Dictionary<string, string> TabNameAliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Parameters", "Parameters" },
            { "ContourPlateOrientation", "Contour Plate Orientation" },
            { "HiddenAttributes", "Hidden Attributes" },
            { "pipe_attributes", "SRE Pipe" },
            { "weld_attributes", "SRE Weld" }
        };

        public UdaTabResponseDto GetUdaByTab(GetUdaRequestDto request)
        {
            var response = new UdaTabResponseDto();

            // 1. Xác định đường dẫn file objects.inp
            string inpPath = request.InpFilePath;
            if (string.IsNullOrEmpty(inpPath) || !File.Exists(inpPath))
            {
                inpPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "inp", "objects.inp");
            }

            if (!File.Exists(inpPath))
            {
                throw new FileNotFoundException($"Không tìm thấy file objects.inp tại: {inpPath}");
            }

            // 2. Lấy Target Part từ Tekla Model (nếu có PartId)
            Part targetPart = null;
            if (request.PartId.HasValue && request.PartId.Value > 0)
            {
                var model = new Model();
                if (model.GetConnectionStatus())
                {
                    targetPart = model.SelectModelObject(new Tekla.Structures.Identifier(request.PartId.Value)) as Part;
                }
            }

            // 3. Read & Parse File .inp
            string[] lines = File.ReadAllLines(inpPath);
            bool insideMainPartBlock = false;
            bool insideTargetTab = false;
            bool insideAttribute = false;

            string currentAttr = "", currentLabel = "", currentType = "";
            List<string> currentOptions = null;
            int defaultOptionIdx = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.StartsWith("//") || line.StartsWith("/*") || line.StartsWith("*")) continue;

                if (line.StartsWith("part(") || line.StartsWith("part "))
                {
                    insideMainPartBlock = true;
                    continue;
                }

                if (insideMainPartBlock && (line.StartsWith("beam(") || line.StartsWith("column(") || line.StartsWith("rebar(")))
                {
                    break;
                }

                if (!insideMainPartBlock) continue;

                // Match Tab Page
                Match tabMatch = Regex.Match(line, @"tab_page\s*\(\s*""([^""]+)""\s*\)");
                if (tabMatch.Success && !line.Contains(","))
                {
                    insideAttribute = false;
                    string rawTabId = tabMatch.Groups[1].Value;
                    string displayTabName = TabNameAliases.ContainsKey(rawTabId) ? TabNameAliases[rawTabId] : CleanTeklaLabel(rawTabId);

                    if (rawTabId.Equals(request.TabName, StringComparison.OrdinalIgnoreCase) ||
                        displayTabName.Equals(request.TabName, StringComparison.OrdinalIgnoreCase))
                    {
                        insideTargetTab = true;
                        response.RawTabId = rawTabId;
                        response.DisplayTabName = displayTabName;
                    }
                    else
                    {
                        insideTargetTab = false;
                    }
                    continue;
                }

                if (!insideTargetTab) continue;

                // Match Attribute
                Match attrMatch = Regex.Match(line, @"(?:attribute|unique_attribute)\s*\(\s*""([^""]+)""\s*,\s*""([^""]*)""\s*,\s*(\w+)");
                if (attrMatch.Success)
                {
                    currentAttr = attrMatch.Groups[1].Value;
                    currentLabel = CleanTeklaLabel(attrMatch.Groups[2].Value);
                    currentType = attrMatch.Groups[3].Value.ToLower();

                    if (currentType == "label")
                    {
                        insideAttribute = false;
                        continue;
                    }

                    if (string.IsNullOrEmpty(currentLabel)) currentLabel = currentAttr;

                    currentOptions = new List<string>();
                    defaultOptionIdx = 0;
                    insideAttribute = true;
                    continue;
                }

                if (insideAttribute)
                {
                    Match valMatch = Regex.Match(line, @"value\s*\(\s*""([^""]*)""\s*,\s*(\d+)\s*\)");
                    if (valMatch.Success)
                    {
                        string optionText = CleanTeklaLabel(valMatch.Groups[1].Value);
                        int isDefaultFlag = int.Parse(valMatch.Groups[2].Value);

                        currentOptions.Add(optionText);

                        if (isDefaultFlag == 2)
                        {
                            defaultOptionIdx = currentOptions.Count - 1;
                        }
                    }

                    if (line.StartsWith("}"))
                    {
                        insideAttribute = false;

                        // Lấy giá trị thực tế từ Tekla Part (nếu có)
                        object valFromModel = null;
                        if (targetPart != null)
                        {
                            if (currentType == "option")
                            {
                                int intVal = -1;
                                if (targetPart.GetUserProperty(currentAttr, ref intVal))
                                    valFromModel = intVal;
                            }
                            else
                            {
                                string strVal = "";
                                if (targetPart.GetUserProperty(currentAttr, ref strVal))
                                    valFromModel = strVal;
                            }
                        }

                        response.Attributes.Add(new UdaAttributeDto
                        {
                            AttributeName = currentAttr,
                            Label = currentLabel,
                            DataType = currentType,
                            Options = currentOptions,
                            DefaultIndex = defaultOptionIdx,
                            CurrentValue = valFromModel
                        });
                    }
                }
            }

            return response;
        }

        private string CleanTeklaLabel(string rawText)
        {
            if (string.IsNullOrEmpty(rawText)) return "";

            string cleaned = Regex.Replace(rawText, @"^(?:j_|albl_|jd_)", "", RegexOptions.IgnoreCase);
            cleaned = cleaned.Replace("_", " ");

            if (cleaned.Length > 0 && char.IsLower(cleaned[0]))
            {
                cleaned = char.ToUpper(cleaned[0]) + cleaned.Substring(1);
            }

            return cleaned;
        }
        #endregion


        #region 1. API LẤY TẤT CẢ PART TRONG MODEL (BEAM, PLATE, COLUMN, POLYBEAM,...)
        public List<BeamSimpleDto> GetSimpleBeams()
        {
            var result = new List<BeamSimpleDto>();
            var model = new Model();

            if (!model.GetConnectionStatus()) return result;

            // Lấy tất cả ModelObject thuộc kiểu Part trong Tekla
            // Hoặc dùng model.GetModelObjectSelector().GetAllObjects() để quét toàn bộ
            var enumerator = model.GetModelObjectSelector().GetAllObjects();

            while (enumerator.MoveNext())
            {
                // Ép kiểu về Part (Lớp cha của Beam, ContourPlate, PolyBeam, Brep,...)
                if (enumerator.Current is Part part)
                {
                    string partMark = "", assemblyMark = "";
                    part.GetReportProperty("PART_POS", ref partMark);
                    part.GetReportProperty("ASSEMBLY_POS", ref assemblyMark);

                    if (string.IsNullOrEmpty(assemblyMark) && part.AssemblyNumber != null)
                    {
                        assemblyMark = $"{part.AssemblyNumber.Prefix}{part.AssemblyNumber.StartNumber}";
                    }

                    result.Add(new BeamSimpleDto
                    {
                        PartId = part.Identifier.ID,
                        Guid = part.Identifier.GUID.ToString(),
                        Name = part.Name,
                        Profile = part.Profile != null ? part.Profile.ProfileString : "",
                        Material = part.Material != null ? part.Material.MaterialString : "",
                        Class = part.Class,
                        PartMark = partMark,
                        AssemblyMark = assemblyMark,
                        ObjectType = part.GetType().Name // (Tùy chọn) Phân biệt Beam, PolyBeam, ContourPlate...
                    });
                }
            }

            return result;
        }
        #endregion

        #region 2. API LẤY DỮ LIỆU UDA ĐỘNG GIỐNG WINFORMS LOADUDADATA()
        public PartDynamicUdaResponseDto GetDynamicUdasForPart(GetPartUdaRequestDto request)
        {
            var model = new Model();
            if (!model.GetConnectionStatus())
            {
                throw new Exception("Không thể kết nối đến Tekla Structures Model.");
            }

            // Select đúng Target Part theo PartId (Giống WinForms)
            var targetPart = model.SelectModelObject(new Tekla.Structures.Identifier(request.PartId)) as Part;
            if (targetPart == null)
            {
                throw new Exception($"Không tìm thấy Part có ID = {request.PartId} trong Model.");
            }

            var response = new PartDynamicUdaResponseDto
            {
                PartId = targetPart.Identifier.ID,
                PartName = targetPart.Name,
                Guid = targetPart.Identifier.GUID.ToString()
            };

            // Parse file INP để lấy cấu trúc các Tab & Attribute
            var parsedTabs = ParseInpStructure(request.InpFilePath);

            // Đọc dữ liệu UDA giống logic LoadUdaData() trên WinForms
            foreach (var tab in parsedTabs)
            {
                var tabDto = new UdaTabValueDto
                {
                    RawTabId = tab.RawTabId,
                    DisplayTabName = tab.DisplayTabName
                };

                foreach (var attr in tab.Attributes)
                {
                    if (attr.DataType == "option" || attr.DataType == "integer" || attr.DataType == "int")
                    {
                        int intVal = -1;
                        if (targetPart.GetUserProperty(attr.AttributeName, ref intVal))
                        {
                            tabDto.UdaValues[attr.AttributeName] = intVal;
                        }
                        else
                        {
                            tabDto.UdaValues[attr.AttributeName] = attr.DefaultIndex;
                        }
                    }
                    else
                    {
                        string strVal = "";
                        targetPart.GetUserProperty(attr.AttributeName, ref strVal);
                        tabDto.UdaValues[attr.AttributeName] = strVal;
                    }
                }

                response.Tabs.Add(tabDto);
            }

            return response;
        }

        #region Helper Parse INP (Trích xuất từ logic ParseAndBuildUiFromInp)
      

        private List<InpTabInfo> ParseInpStructure(string filePath)
        {
            var result = new List<InpTabInfo>();
            if (!File.Exists(filePath)) return result;

            string[] lines = File.ReadAllLines(filePath);
            var tabNameAliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Parameters", "Parameters" },
                { "ContourPlateOrientation", "Contour Plate Orientation" },
                { "HiddenAttributes", "Hidden Attributes" },
                { "pipe_attributes", "SRE Pipe" },
                { "weld_attributes", "SRE Weld" }
            };

            InpTabInfo currentTab = null;
            bool insideMainPartBlock = false;
            bool insideAttribute = false;
            string currentAttr = "", currentType = "";
            int defaultOptionIdx = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.StartsWith("//") || line.StartsWith("/*") || line.StartsWith("*")) continue;

                if (line.StartsWith("part(") || line.StartsWith("part "))
                {
                    insideMainPartBlock = true;
                    continue;
                }

                if (insideMainPartBlock && (line.StartsWith("beam(") || line.StartsWith("column(") || line.StartsWith("rebar(")))
                {
                    break;
                }

                if (!insideMainPartBlock) continue;

                Match tabMatch = Regex.Match(line, @"tab_page\s*\(\s*""([^""]+)""\s*\)");
                if (tabMatch.Success && !line.Contains(","))
                {
                    insideAttribute = false;
                    string rawTabId = tabMatch.Groups[1].Value;
                    string displayTabName = tabNameAliases.ContainsKey(rawTabId) ? tabNameAliases[rawTabId] : rawTabId;

                    currentTab = new InpTabInfo { RawTabId = rawTabId, DisplayTabName = displayTabName };
                    result.Add(currentTab);
                    continue;
                }

                if (currentTab == null) continue;

                Match attrMatch = Regex.Match(line, @"(?:attribute|unique_attribute)\s*\(\s*""([^""]+)""\s*,\s*""([^""]*)""\s*,\s*(\w+)");
                if (attrMatch.Success)
                {
                    currentAttr = attrMatch.Groups[1].Value;
                    currentType = attrMatch.Groups[3].Value.ToLower();

                    if (currentType == "label")
                    {
                        insideAttribute = false;
                        continue;
                    }

                    defaultOptionIdx = 0;
                    insideAttribute = true;
                    continue;
                }

                if (insideAttribute)
                {
                    Match valMatch = Regex.Match(line, @"value\s*\(\s*""([^""]*)""\s*,\s*(\d+)\s*\)");
                    if (valMatch.Success)
                    {
                        int isDefaultFlag = int.Parse(valMatch.Groups[2].Value);
                        if (isDefaultFlag == 2) defaultOptionIdx = 1;
                    }

                    if (line.StartsWith("}"))
                    {
                        insideAttribute = false;
                        currentTab.Attributes.Add(new InpAttrInfo
                        {
                            AttributeName = currentAttr,
                            DataType = currentType,
                            DefaultIndex = defaultOptionIdx
                        });
                    }
                }
            }

            return result;
        }
        #endregion
        #endregion

        //#region Triển khai phương thức SetDynamicUdasForPart vào lớp TeklaService
        //public SetPartUdaResponseDto SetDynamicUdasForPart(SetPartUdaRequestDto request)
        //{
        //    var response = new SetPartUdaResponseDto();

        //    try
        //    {
        //        var model = new Model();
        //        if (!model.GetConnectionStatus())
        //        {
        //            response.Success = false;
        //            response.Message = "Không thể kết nối tới Tekla Structures Model đang mở.";
        //            return response;
        //        }

        //        ModelObject targetObject = null;

        //        // 1. Tìm đối tượng theo PartID (Identifier ID)
        //        if (request.PartId > 0)
        //        {
        //            targetObject = model.SelectModelObject(new Tekla.Structures.Identifier(request.PartId));
        //        }

        //        // 2. Nếu không tìm thấy theo PartID, tìm theo GUID
        //        if (targetObject == null && !string.IsNullOrEmpty(request.Guid))
        //        {
        //            if (Guid.TryParse(request.Guid, out Guid parsedGuid))
        //            {
        //                targetObject = model.SelectModelObject(new Tekla.Structures.Identifier(parsedGuid));
        //            }
        //        }

        //        if (targetObject == null)
        //        {
        //            response.Success = false;
        //            response.Message = $"Không tìm thấy ModelObject với PartId: {request.PartId} hoặc Guid: {request.Guid}";
        //            return response;
        //        }

        //        int updatedCount = 0;

        //        // 3. Ghi thuộc tính Pipe Attributes (Part UDA)
        //        if (request.PipeAttributes != null && request.PipeAttributes.Count > 0)
        //        {
        //            foreach (var kvp in request.PipeAttributes)
        //            {
        //                if (kvp.Value == null) continue;

        //                bool isSet = false;
        //                if (kvp.Value is int intVal)
        //                {
        //                    isSet = targetObject.SetUserProperty(kvp.Key, intVal);
        //                }
        //                else if (kvp.Value is double doubleVal)
        //                {
        //                    isSet = targetObject.SetUserProperty(kvp.Key, doubleVal);
        //                }
        //                else
        //                {
        //                    isSet = targetObject.SetUserProperty(kvp.Key, kvp.Value.ToString());
        //                }

        //                if (isSet) updatedCount++;
        //            }
        //        }

        //        // 4. Ghi thuộc tính Weld Attributes (Nếu có)
        //        if (request.WeldAttributes != null && request.WeldAttributes.Count > 0)
        //        {
        //            foreach (var kvp in request.WeldAttributes)
        //            {
        //                if (kvp.Value == null) continue;

        //                bool isSet = false;
        //                if (kvp.Value is int intVal)
        //                {
        //                    isSet = targetObject.SetUserProperty(kvp.Key, intVal);
        //                }
        //                else if (kvp.Value is double doubleVal)
        //                {
        //                    isSet = targetObject.SetUserProperty(kvp.Key, doubleVal);
        //                }
        //                else
        //                {
        //                    isSet = targetObject.SetUserProperty(kvp.Key, kvp.Value.ToString());
        //                }

        //                if (isSet) updatedCount++;
        //            }
        //        }

        //        // 5. Commit sửa đổi vào Tekla Model
        //        if (updatedCount > 0)
        //        {
        //            targetObject.Modify();
        //            model.CommitChanges();
        //        }

        //        response.Success = true;
        //        response.UpdatedCount = updatedCount;
        //        response.Message = $"Đã ghi thành công {updatedCount} thuộc tính UDA vào Tekla Model.";
        //    }
        //    catch (Exception ex)
        //    {
        //        response.Success = false;
        //        response.Message = $"Lỗi khi ghi UDA lên Tekla: {ex.Message}";
        //    }

        //    return response;
        //}
        //#endregion
        #region Triển khai phương thức SetDynamicUdasForPart trong TeklaAgent
        public SetPartUdaResponseDto SetDynamicUdasForPart(SetPartUdaRequestDto request)
        {
            var response = new SetPartUdaResponseDto();

            try
            {
                var model = new Model();
                if (!model.GetConnectionStatus())
                {
                    response.Success = false;
                    response.Message = "Không thể kết nối tới Tekla Structures Model đang mở.";
                    return response;
                }

                ModelObject targetObject = null;

                // 1. Tìm đối tượng theo PartID (Identifier ID)
                if (request.PartId > 0)
                {
                    targetObject = model.SelectModelObject(new Tekla.Structures.Identifier(request.PartId));
                }

                // 2. Nếu không tìm thấy theo PartID, tìm theo GUID
                if (targetObject == null && !string.IsNullOrEmpty(request.Guid))
                {
                    if (Guid.TryParse(request.Guid, out Guid parsedGuid))
                    {
                        targetObject = model.SelectModelObject(new Tekla.Structures.Identifier(parsedGuid));
                    }
                }

                if (targetObject == null)
                {
                    response.Success = false;
                    response.Message = $"Không tìm thấy ModelObject với PartId: {request.PartId} hoặc Guid: {request.Guid}";
                    return response;
                }

                int updatedCount = 0;

                // 3. Ghi thuộc tính Pipe Attributes (Part UDA)
                if (request.PipeAttributes != null && request.PipeAttributes.Count > 0)
                {
                    foreach (var kvp in request.PipeAttributes)
                    {
                        if (SetUdaValue(targetObject, kvp.Key, kvp.Value))
                        {
                            updatedCount++;
                        }
                    }
                }

                // 4. Ghi thuộc tính Weld Attributes (Nếu có)
                if (request.WeldAttributes != null && request.WeldAttributes.Count > 0)
                {
                    foreach (var kvp in request.WeldAttributes)
                    {
                        if (SetUdaValue(targetObject, kvp.Key, kvp.Value))
                        {
                            updatedCount++;
                        }
                    }
                }

                // 5. Commit sửa đổi vào Tekla Model
                if (updatedCount > 0)
                {
                    targetObject.Modify();
                    model.CommitChanges();
                }

                response.Success = true;
                response.UpdatedCount = updatedCount;
                response.Message = $"Đã ghi thành công {updatedCount} thuộc tính UDA vào Tekla Model.";
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Lỗi khi ghi UDA lên Tekla: {ex.Message}";
            }

            return response;
        }

        /// <summary>
        /// Hàm Helper ép kiểu dữ liệu thông minh cho Tekla Open API SetUserProperty
        /// </summary>
        private bool SetUdaValue(ModelObject targetObject, string key, object value)
        {
            if (value == null) return false;

            // 1. Xử lý tất cả các kiểu số nguyên (int, long, short, byte, JsonElement integer)
            if (value is int || value is long || value is short || value is byte)
            {
                int intValue = Convert.ToInt32(value);
                return targetObject.SetUserProperty(key, intValue);
            }

            // 2. Xử lý các kiểu số thực (double, float, decimal)
            if (value is double || value is float || value is decimal)
            {
                double doubleValue = Convert.ToDouble(value);
                return targetObject.SetUserProperty(key, doubleValue);
            }

            string strValue = value.ToString()?.Trim() ?? string.Empty;

            // 3. Nếu value là chuỗi nhưng có thể ép về số nguyên (VD: "2") -> Set dưới dạng int cho Option UDA
            if (int.TryParse(strValue, out int parsedInt) && !strValue.Contains("."))
            {
                return targetObject.SetUserProperty(key, parsedInt);
            }

            // 4. Mặc định set dạng string
            return targetObject.SetUserProperty(key, strValue);
        }
        #endregion

        #region Set Global Project Info (ProjectCode, FacilityCode) cho tất cả Part trong Model
        public SetGlobalProjectInfoResponseDto SetGlobalProjectInfo(SetGlobalProjectInfoRequestDto request)
        {
            var response = new SetGlobalProjectInfoResponseDto();

            try
            {
                var model = new Model();
                if (!model.GetConnectionStatus())
                {
                    response.Success = false;
                    response.Message = "Không thể kết nối tới Tekla Structures Model đang mở.";
                    return response;
                }

                // 1. Quét tất cả Model Object thuộc loại Part trong Tekla Model
                var enumerator = model.GetModelObjectSelector().GetAllObjects();
                int count = 0;

                while (enumerator.MoveNext())
                {
                    if (enumerator.Current is Part part)
                    {
                        bool isModified = false;

                        // Gán UDA ProjectCode
                        if (!string.IsNullOrEmpty(request.ProjectCode))
                        {
                            part.SetUserProperty("projectCode", request.ProjectCode);
                            part.SetUserProperty("weld_projectCode", request.ProjectCode);
                            isModified = true;
                        }

                        // Gán UDA FacilityCode
                        if (!string.IsNullOrEmpty(request.FacilityCode))
                        {
                            part.SetUserProperty("facilityCode", request.FacilityCode);
                            part.SetUserProperty("weld_facilityCode", request.FacilityCode);
                            isModified = true;
                        }

                        if (isModified)
                        {
                            part.Modify();
                            count++;
                        }
                    }
                }

                // 2. Commit thay đổi vào Tekla Model
                if (count > 0)
                {
                    model.CommitChanges();
                }

                response.Success = true;
                response.TotalObjectsUpdated = count;
                response.Message = $"Đã gán thành công ProjectCode và FacilityCode cho {count} đối tượng trong Tekla Model.";
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Lỗi khi gán dữ liệu trên Tekla Agent: {ex.Message}";
            }

            return response;
        }
        #endregion

        #region
        public DeletePartsResponseDto DeletePartsFromModel(DeletePartsRequestDto request)
        {
            var response = new DeletePartsResponseDto();
            try
            {
                var model = new Model();
                if (!model.GetConnectionStatus())
                {
                    response.Success = false;
                    response.Message = "Không thể kết nối tới Tekla Structures Model đang mở.";
                    return response;
                }

                int deletedCount = 0;
                foreach (int partId in request.PartIds)
                {
                    var obj = model.SelectModelObject(new Tekla.Structures.Identifier(partId));
                    if (obj != null)
                    {
                        if (obj.Delete())
                        {
                            deletedCount++;
                        }
                    }
                }

                if (deletedCount > 0)
                {
                    model.CommitChanges(); // Commit thay đổi trên mô hình Tekla
                }

                response.Success = true;
                response.DeletedCount = deletedCount;
                response.Message = $"Đã xóa thành công {deletedCount} đối tượng trên Tekla Model.";
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Lỗi khi xóa đối tượng trên Tekla Model: {ex.Message}";
            }

            return response;
        }
        #endregion

        #region Update Color Class cho các Part trong Model
        public UpdateColorResponseDto UpdatePartsColor(UpdateColorRequestDto request)
        {
            var response = new UpdateColorResponseDto();
            try
            {
                var model = new Model();
                if (!model.GetConnectionStatus())
                {
                    response.Success = false;
                    response.Message = "Không thể kết nối tới Tekla Structures Model đang mở.";
                    return response;
                }

                int updatedCount = 0;
                foreach (int partId in request.PartIds)
                {
                    var obj = model.SelectModelObject(new Tekla.Structures.Identifier(partId));
                    if (obj is Part part)
                    {
                        part.Class = request.ColorClass;
                        if (part.Modify())
                        {
                            updatedCount++;
                        }
                    }
                }

                if (updatedCount > 0)
                {
                    model.CommitChanges(); // Lưu thay đổi vào Tekla Model
                }

                response.Success = true;
                response.UpdatedCount = updatedCount;
                response.Message = $"Đã cập nhật màu (Class: {request.ColorClass}) cho {updatedCount} cấu kiện thành công.";
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Lỗi khi cập nhật màu trên Tekla Model: {ex.Message}";
            }

            return response;
        }
        #endregion

        #region Bulk Set Part UDA
        public SetPartUdaResponseDto SetBulkPartUdas(SetBulkPartUdaRequestDto request)
        {
            var response = new SetPartUdaResponseDto();

            try
            {
                var model = new Model();
                if (!model.GetConnectionStatus())
                {
                    response.Success = false;
                    response.Message = "Không thể kết nối tới Tekla Structures Model đang mở.";
                    return response;
                }

                int updatedCount = 0;

                foreach (var item in request.Items)
                {
                    ModelObject targetObject = null;

                    // 1. ƯU TIÊN HÀNG ĐẦU: Tìm đối tượng theo GUID (Không bao giờ bị nhảy ID)
                    if (!string.IsNullOrEmpty(item.Guid) && Guid.TryParse(item.Guid, out Guid parsedGuid))
                    {
                        targetObject = model.SelectModelObject(new Tekla.Structures.Identifier(parsedGuid));
                    }

                    // 2. Dự phòng: Tìm theo PartId nếu không tìm thấy bằng GUID
                    if (targetObject == null && item.PartId > 0)
                    {
                        targetObject = model.SelectModelObject(new Tekla.Structures.Identifier(item.PartId));
                    }

                    if (targetObject == null) continue;

                    bool itemModified = false;

                    // Ghi Pipe Attributes
                    if (item.PipeAttributes != null && item.PipeAttributes.Count > 0)
                    {
                        foreach (var kvp in item.PipeAttributes)
                        {
                            if (SetUdaValue(targetObject, kvp.Key, kvp.Value)) itemModified = true;
                        }
                    }

                    // Ghi Weld Attributes
                    if (item.WeldAttributes != null && item.WeldAttributes.Count > 0)
                    {
                        foreach (var kvp in item.WeldAttributes)
                        {
                            if (SetUdaValue(targetObject, kvp.Key, kvp.Value)) itemModified = true;
                        }
                    }

                    if (itemModified)
                    {
                        targetObject.Modify(); // Chỉ Modify đối tượng, CHƯA Commit vội
                        updatedCount++;
                    }
                }

                // 3. CHỈ COMMIT 1 LẦN DUY NHẤT SAU KHI ĐÃ SỬA XONG TOÀN BỘ DANH SÁCH
                if (updatedCount > 0)
                {
                    model.CommitChanges();
                }

                response.Success = true;
                response.UpdatedCount = updatedCount;
                response.Message = $"Đã ghi thành công UDA cho {updatedCount} đối tượng trên Tekla Model.";
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Lỗi khi ghi UDA hàng loạt lên Tekla: {ex.Message}";
            }

            return response;
        }
        #endregion
    }
}
