# SRE-Tekla-API

```
SRE-Tekla-API
├─ README.md
├─ SRE-Tekla-API
│  ├─ appsettings.Development.json
│  ├─ appsettings.json
│  ├─ appsettings.Production.json
│  ├─ Constants
│  │  └─ Roles.cs
│  ├─ Controllers
│  │  ├─ AuthController.cs
│  │  ├─ IfcExportController.cs
│  │  ├─ SyncController.cs
│  │  ├─ TeklaConnectionController.cs
│  │  ├─ UdaController.cs
│  │  ├─ UserController.cs
│  │  └─ WeatherForecastController.cs
│  ├─ Data
│  │  └─ ApplicationDbContext.cs
│  ├─ docs
│  │  ├─ api-call-reference.md
│  │  ├─ api-for-pms.md
│  │  ├─ api-test-postman.md
│  │  ├─ authentication-api.md
│  │  ├─ authorize-setup.md
│  │  ├─ base-entity-audit-api.md
│  │  ├─ publish-iis.md
│  │  ├─ sync-data-tekla.md
│  │  ├─ tekla-api-create-pj.md
│  │  └─ test-connect-api.md
│  ├─ dotnet-tools.json
│  ├─ DTOs
│  │  ├─ AuthDtos.cs
│  │  ├─ ConnectionStatusDto.cs
│  │  ├─ IfcExportDto.cs
│  │  ├─ StatusDtos.cs
│  │  ├─ TeklaSyncDtos.cs
│  │  ├─ UdaDtos.cs
│  │  └─ UserDtos.cs
│  ├─ Entities
│  │  ├─ BaseEntity.cs
│  │  ├─ SYS_User.cs
│  │  ├─ Tekla_JointData.cs
│  │  └─ Tekla_PieceMarkData.cs
│  ├─ inp
│  ├─ Migrations
│  │  ├─ 20260730035018_AddSystemAuditFields.cs
│  │  ├─ 20260730035018_AddSystemAuditFields.Designer.cs
│  │  ├─ 20260804034657_AddTeklaSyncTables.cs
│  │  ├─ 20260804034657_AddTeklaSyncTables.Designer.cs
│  │  └─ ApplicationDbContextModelSnapshot.cs
│  ├─ Program.cs
│  ├─ Properties
│  │  ├─ launchSettings.json
│  │  └─ PublishProfiles
│  ├─ Services
│  │  ├─ AuthService.cs
│  │  ├─ CurrentUserService.cs
│  │  ├─ IAuthService.cs
│  │  ├─ ICurrentUserService.cs
│  │  ├─ ITeklaService.cs
│  │  ├─ ITeklaSyncService.cs
│  │  ├─ IUserService.cs
│  │  ├─ TeklaService.cs
│  │  ├─ TeklaSyncService.cs
│  │  └─ UserService.cs
│  ├─ SRE-Tekla-API.csproj
│  ├─ SRE-Tekla-API.http
│  └─ WeatherForecast.cs
├─ SRE-Tekla-API.slnx
└─ TeklaAgent
   ├─ App.config
   ├─ Controllers
   │  ├─ IfcExportController.cs
   │  └─ UdaController.cs
   ├─ docs
   │  └─ structure-tekla-agent.md
   ├─ DTOs
   │  ├─ IfcExportDto.cs
   │  └─ UdaDto.cs
   ├─ inp
   │  ├─ objects.inp
   │  └─ TeklaOpenAPI_Reference.chm
   ├─ Models
   │  └─ InpModels.cs
   ├─ packages.config
   ├─ Program.cs
   ├─ Properties
   │  └─ AssemblyInfo.cs
   ├─ Services
   │  ├─ ITeklaService.cs
   │  └─ TeklaService.cs
   └─ TeklaAgent.csproj

```