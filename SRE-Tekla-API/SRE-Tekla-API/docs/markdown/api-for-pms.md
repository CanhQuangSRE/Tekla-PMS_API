### API for PMS
- Xây dựng API để PMS gọi đồng bộ Data được nhập trên PMS lên bản vẽ 


 #### Table Add Column

 Tekla_PieceMarkData
 - Add columns: CheckedResult, AcceptedDate

 Tekla_JointData
 - Add columns: FitupCheckResult, FitupDate, NDTCheckResult, NDTDate, FinalCheckResult, FinalDate

#### 1. API for Cutting - Piecemark

- Params: 
 ```json
 {
   "ProjectCode": "string",
   "FacilityCode": "string",
   "Piecemarks": [
					PiecemarkNo: "string", // PK
					CheckedResult: 1 // ACCEPTED : 1 , REJECTED : 0
					AcceptedDate: "2024-06-01T00:00:00Z" // Optional, only required if CheckedResult is ACCEPTED
				]
 }
 ```

 #### 2. API for Fitup, NDT

- Params: 
 ```json
 {
   "ProjectCode": "string",
   "FacilityCode": "string",
   "Joints": [
				JointNo: "string", // PK
				LevelCode : "string", // Optional : LV1 = 1, LV2 = 2, LV3 = 3, LV4 = 4
				Component1No : "string",
				Component2No : "string",
				DataType : "string", // Optional : FITUP, NDT
				ProductNo : "string",
				FitupCheckResult : 1, // Optional : ACCEPTED : 1 , REJECTED : 0
				FitupDate : "2024-06-01T00:00:00Z", // Optional, only required if FitupCheckResult is ACCEPTED
				NDTCheckResult : 1, // Optional : ACCEPTED : 1 , REJECTED : 0
				NDTDate : "2024-06-01T00:00:00Z" // Optional, only required if NDTCheckResult is ACCEPTED
			]
 }
 ```


