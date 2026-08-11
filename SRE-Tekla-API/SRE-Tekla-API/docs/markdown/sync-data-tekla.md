### Sync Data Tekla to Database 

#### Table Tekla_PieceMarkData 
Data các đối tượng trong Model Tekla :  
- ProjectCode ( F4-OSS-JK-PP,...)
- FacilityCode ( OSS-JK,...)
- PieceMarkNo ( F4PL-S0104-0206.2-02A, F4PL-S0104-0206.2-02B,...)
- Level4Code ( F4PL-S0104-0206.2-01, F4PL-S0104-0206.2-01,...)
- Level3Code ( F4PL-S0104-0206.2, F4PL-S0104-0206.2,...)
- Level2Code ( F4PL-S0104-0206, F4PL-S0104-0206,...)
- Level1Code ( F4PL-S0104, F4PL-S0104,...)
- TeklaObjectID
- TeklaPartID
- Audit ( CreatedBy, CreatedDate, UpdatedBy, UpdatedDate)

#### Table Tekla_JointData
Data mối hàn cac đối tượng trong Model Tekla :
- ProjectCode ( F4-OSS-JK-PP,...)
- FacilityCode ( OSS-JK,...)
- Level4Code ( F4PL-S0104-0206.2-01, F4PL-S0104-0206.2-01,...)
- Level3Code ( F4PL-S0104-0206.2, F4PL-S0104-0206.2,...)
- Level2Code ( F4PL-S0104-0206, F4PL-S0104-0206,...)
- Level1Code ( F4PL-S0104, F4PL-S0104,...)
- JointNo ( LS01, LS02, CS01, CS02, ...)
- Component1
- Component2
- Level / DataType ( Level1, Level2, Level3, Level4)
- ProductNo
- TeklaObjectID
- TeklaPartID
- Audit ( CreatedBy, CreatedDate, UpdatedBy, UpdatedDate)

##### Ghi chú 

Đường hàn dọc ***LS-Longitudinal Seal*** hàn 2 miếng thép ( PieceMarkNo ) với nhau thành ống :
- ***Vị trí***: Chạy dọc theo chiều dài của ống thép.
- ***Công dụng***: Hàn gắn mép của tấm thép đã uốn cong (hoặc hai nửa tấm thép PieceMarkNo tương ứng) để tạo thành một ống hoàn chỉnh ban đầu.

Đường hàn ngang/chu vi ***CS-Circumferential Seam*** hàn 2 ống :
- ***Vị trí***: Chạy vòng tròn xung quanh thân ống (vuông góc với trục dọc ống).
- ***Công dụng***: Nối đầu của ống thứ nhất với đầu của ống thứ hai (hoặc nối các đốt ống với nhau)..

***Component1***, ***Component2*** là 2 Object được hàn , lắp bởi LS hoặc CS tùy theo Level 

- Audit thì đã có BaseEntity.cs trong SRE_Tekla_API.Entities khi định nghĩa các entity thêm phụ thuộc BaseEntity là có Audit.

####  Trường dữ liệu thêm vào inp

 tab_page("pipe_attributes")
	{		
		unique_attribute("label_projectcode", "Project", label, "%s", No, none, "0.0", "0.0",50,20)
		unique_attribute("projectCode", "", string, "%s", No, none, "0.0", "0.0",350,20,300)
		{
		  value("", 0)
		}
		
		unique_attribute("label_facilitycode", "Facility", label, "%s", No, none, "0.0", "0.0",50,60)
		unique_attribute("facilityCode", "", string, "%s", No, none, "0.0", "0.0",350,60,300)
		{
		  value("", 0)
		}
		
		unique_attribute("label_level1Code", "Level_1_Code", label, "%s", No, none, "0.0", "0.0",50,100)
		unique_attribute("level1Code", "", string, "%s", No, none, "0.0", "0.0",350,100,300)
		{
		  value("", 0)
		}

		unique_attribute("label_level2Code", "Level_2_Code", label, "%s", No, none, "0.0", "0.0",50,140)
		unique_attribute("level2Code", "", string, "%s", No, none, "0.0", "0.0",350,140,300)
		{
		  value("", 0)
		}
		
		unique_attribute("label_level3Code", "Level_3_Code", label, "%s", No, none, "0.0", "0.0",50,180)
		unique_attribute("level3Code", "", string, "%s", No, none, "0.0", "0.0",350,180,300)
		{
		  value("", 0)
		}
		
		unique_attribute("label_level4Code", "Level_4_Code", label, "%s", No, none, "0.0", "0.0",50,220)
		unique_attribute("level4Code", "", string, "%s", No, none, "0.0", "0.0",350,220,300)
		{
		  value("", 0)
		}
        
        unique_attribute("label_pieceMark", "Piece_Mark_No", label, "%s", No, none, "0.0", "0.0",50,260)
        unique_attribute("pieceMark", "", string, "%s", No, none, "0.0", "0.0",350,260,300)
        {
            value("", 0)
        }
	}
	tab_page("weld_attributes")
  {
    unique_attribute("jointNo", "JointNo", string, "%s", no, none, "0.0", "0.0")
    {
        value("", 0)
    }
    unique_attribute("Component1No", "Component1No", string, "%s", no, none, "0.0", "0.0")
    {
        value("", 0)
    }
    unique_attribute("Component2No", "Component2No", string, "%s", no, none, "0.0", "0.0")
    {
        value("", 0)
    }
    attribute("levelCode", "Level_Code", option, "%s", no, none, "0.0", "0.0")
    {
        value("", 0)
        value("1=LV1", 0)
        value("2=LV2", 0)
        value("3=LV3", 0)
        value("4=LV4", 0)
    }
    attribute("visualCheckResult", "VisualCheckResult", option, "%s", no, none, "0.0", "0.0")
    {
        value("", 0)
        value("1=ST01", 0)
        value("2=ST02", 0)
        value("3=ST03", 0)
        value("4=ST04", 0)
        value("5=ST05", 0)
        value("6=ST06", 0)
        value("7=ST07", 0)
        value("8=ST08", 0)
        value("9=ST09", 0)
        value("10=ST10", 0)
        value("11=ST11", 0)
        value("12=ST12", 0)
        value("13=ST13", 0)
        value("14=ST14", 0)
    }
    attribute("weldingActualFinish", "WeldingActualFinish", option, "%s", no, none, "0.0", "0.0")
    {
        value("", 0)
        value("1=ST01", 0)
        value("2=ST02", 0)
        value("3=ST03", 0)
        value("4=ST04", 0)
        value("5=ST05", 0)
        value("6=ST06", 0)
        value("7=ST07", 0)
        value("8=ST08", 0)
        value("9=ST09", 0)
        value("10=ST10", 0)
        value("11=ST11", 0)
        value("12=ST12", 0)
        value("13=ST13", 0)
        value("14=ST14", 0)
    }
    attribute("fitUpCheck", "Fit-Up_Check", option, "%s", no, none, "0.0", "0.0")
    {
        value("", 0)
        value("Yes", 0)
        value("No", 0)
    }
    attribute("visualCheck", "Visual_Check", option, "%s", no, none, "0.0", "0.0")
    {
        value("", 0)
        value("Yes", 0)
        value("No", 0)
    }
    attribute("dimensionCheck", "Dimension_Check", option, "%s", no, none, "0.0", "0.0")
    {
        value("", 0)
        value("Yes", 0)
        value("No", 0)
    }
    attribute("pwhtCheck", "PWHT_Check", option, "%s", no, none, "0.0", "0.0")
    {
        value("", 0)
        value("Yes", 0)
        value("No", 0)
    }
    attribute("ndtCheck", "NDT_Check", option, "%s", no, none, "0.0", "0.0")
    {
        value("", 0)
        value("Yes", 0)
        value("No", 0)
    }
    attribute("hardnessCheck", "Hardness_Check", option, "%s", no, none, "0.0", "0.0")
    {
        value("", 0)
        value("Yes", 0)
        value("No", 0)
    }
    attribute("final", "Final", option, "%s", no, none, "0.0", "0.0")
    {
        value("", 0)
        value("Yes", 0)
        value("No", 0)
    }
  }

#### API test

API : https://localhost:7062/api/Uda/get-beams

Response : 
```json
[
{
    "partId": 853206,
    "guid": "800aaf51-a166-44f9-a7f0-2d043e4acf25",
    "name": "F4PL-S0104-0206.1-01B",
    "profile": "PL80X3750",
    "material": "S355MLO",
    "class": "3",
    "partMark": "F4PL-S0104-0206.1-01B-00(?)",
    "assemblyMark": "F4PL-S0104-0206.1.0(?)",
    "objectType": "PolyBeam"
  }
 ]
```

API : https://localhost:7062/api/Uda/get-part-udas

Request : 
```json
{
  "partId": 853206,
  "inpFilePath": "C:\\Users\\PC DELL\\Downloads\\Ita_Dev\\Tekla_API\\Tekla_API\\inp\\objects.inp"
}
```

Response : 
```json
{
  "partId": 853206,
  "partName": "F4PL-S0104-0206.1-01B",
  "guid": "800aaf51-a166-44f9-a7f0-2d043e4acf25",
  "tabs": [
    {
      "rawTabId": "Parameters",
      "displayTabName": "Parameters",
      "udaValues": {
        "comment": "",
        "xs_shorten": "",
        "cambering": "",
        "PRELIM_MARK": "",
        "PRELIM_ASSEM_MARK": "",
        "OBJECT_LOCKED": 1,
        "fabricator": "",
        "USER_FIELD_1": "",
        "USER_FIELD_2": "",
        "USER_FIELD_3": "OD4500X80",
        "USER_FIELD_4": "",
        "USER_PHASE": "",
        "FixedMainView": 1,
        "PRODUCT_CODE": "",
        "PRODUCT_DESCR": "",
        "PRODUCT_WEBSITE": "",
        "PRODUCT_WEIGHT": "",
        "PRODUCT_UNIT": "",
        "initial_GUID": "",
        "EN1090_EXC_PART": 1,
        "LOAD_BEARING": 1
      }
    },
    {
      "rawTabId": "ContourPlateOrientation",
      "displayTabName": "Contour Plate Orientation",
      "udaValues": {
        "__DisableOrient": 1
      }
    },
    {
      "rawTabId": "HiddenAttributes",
      "displayTabName": "Hidden Attributes",
      "udaValues": {
        "initial_GUID": "",
        "initial_profile": "",
        "SDNF_MEMBER_NUMBER": 0,
        "__CustomObjectType": ""
      }
    },
    {
      "rawTabId": "pipe_attributes",
      "displayTabName": "SRE Pipe",
      "udaValues": {
        "projectCode": "F4-OSS-JK-PP",
        "facilityCode": "OSS-JK",
        "level1Code": "F4PL-S0104",
        "level2Code": "F4PL-S0104-0206",
        "level3Code": "F4PL-S0104-0206.1",
        "level4Code": "F4PL-S0104-0206.1-01",
        "pieceMark": "F4PL-S0104-0206.1-01B"
      }
    },
    {
      "rawTabId": "weld_attributes",
      "displayTabName": "SRE Weld",
      "udaValues": {
        "jointNo": "LS1-01A",
        "Component1No": "F4PL-S0104-0206.1-01B",
        "Component2No": "F4PL-S0104-0206.1-01A",
        "levelCode": 4,
        "visualCheckResult": 1,
        "weldingActualFinish": 1,
        "fitUpCheck": 1,
        "visualCheck": 2,
        "dimensionCheck": 1,
        "pwhtCheck": 2,
        "ndtCheck": 1,
        "hardnessCheck": 2,
        "final": 1
      }
    }
  ]
}
```


#### Ý tưởng 
- guid ( Identifier.GUID ) , PartID ( Identifier.ID ) đều là thông tin trên hệ thống của Tekla 
- API trên dùng để kết nối giữa PMS ( IRS, SAP ) với Tekla nên 2 bảng tôi nêu trên sẽ thêm Status hay phương thức gì đó để đánh dấu trạng thái dữ liệu đã được đồng bộ hay chưa, dữ liệu nào cập nhật hoặc thêm mới.
- Xây dựng API để lấy dữ liệu từ Tekla Model và đồng bộ vào Database.
- Sử dụng PartID hoặc ObjectID để Mapping dữ liệu để xây dựng chức năng cập nhập dữ liệu Model Tekla ( Ví dụ : truyền vào Parameter PieceMarkNo, Level1Code, ... -> Gọi DB -> Lấy ObjectID ( Guid ) hoặc PartId -> Update trường dữ liệu cần Update ) ).