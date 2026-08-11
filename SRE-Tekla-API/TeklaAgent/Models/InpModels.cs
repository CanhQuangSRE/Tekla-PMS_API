using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TeklaAgent.Models
{
    public class UdaOptionDto
    {
        public string Label { get; set; }
        public int Value { get; set; }
        public bool IsDefault { get; set; }
    }

    public class UdaFieldDto
    {
        public string AttributeName { get; set; }
        public string Label { get; set; }
        public string DataType { get; set; } // string, option, int, float...
        public List<UdaOptionDto> Options { get; set; } = new List<UdaOptionDto>();
        public int DefaultIndex { get; set; } = 0;
    }

    public class TabUdaResponseDto
    {
        public string TabName { get; set; }
        public string DisplayName { get; set; }
        public List<UdaFieldDto> Fields { get; set; } = new List<UdaFieldDto>();
    }

    public class InpTabInfo
    {
        public string RawTabId { get; set; }
        public string DisplayTabName { get; set; }
        public List<InpAttrInfo> Attributes { get; set; } = new List<InpAttrInfo>();
    }

    public class InpAttrInfo
    {
        public string AttributeName { get; set; }
        public string DataType { get; set; }
        public int DefaultIndex { get; set; }
    }
}
