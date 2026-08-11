using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TeklaAgent.DTOs;
using Tekla.Structures.Model;

namespace TeklaAgent.Services
{
    public interface ITeklaService
    {
        ExportResultDto ExportIfc(IfcExportRequestDto request);
        List<string> GetColorSettings();
        UdaTabResponseDto GetUdaByTab(GetUdaRequestDto request);
        List<BeamSimpleDto> GetSimpleBeams();
        PartDynamicUdaResponseDto GetDynamicUdasForPart(GetPartUdaRequestDto request);
        SetPartUdaResponseDto SetDynamicUdasForPart(SetPartUdaRequestDto request);
        SetGlobalProjectInfoResponseDto SetGlobalProjectInfo(SetGlobalProjectInfoRequestDto request);
        // Xóa các Part khỏi model
        DeletePartsResponseDto DeletePartsFromModel(DeletePartsRequestDto request);
        UpdateColorResponseDto UpdatePartsColor(UpdateColorRequestDto request);

        SetPartUdaResponseDto SetBulkPartUdas(SetBulkPartUdaRequestDto request);

    }
}
