using Management.Models;
using System;
using System.Collections.Generic;

namespace Management.Models.ViewModels.CDHA
{
    // Reusable UI configuration for CDHA ReturnResult screens.
    // Module-specific mapping and handler conventions belong in adapters.
    public sealed class CdhaReturnResultOptions
    {
        public string ModulePrefix { get; init; } = string.Empty;
        public string ScreenPrefix { get; init; } = "returnresult";
        public string ActionPrefix { get; init; } = string.Empty;
        public string ModuleTitle { get; init; } = "CDHA";
        public string PacsTitle { get; init; } = "XEM ẢNH PACS";
        public string PacsDefaultSize { get; init; } = "75";
        public string ReaderNameSuffix { get; init; } = "userReturnResult";
        public bool EnablePacs { get; init; } = false;
        public bool EnablePrint { get; init; } = true;
        public bool EnableInvalid { get; init; } = true;
        public bool EnableSignedPdf { get; init; } = false;
        public bool IsReadOnly { get; init; } = true;
        public string DescriptionTitle { get; init; } = "MÔ TẢ KẾT QUẢ";
        public string Id(string suffix) => $"{ModulePrefix}_{ScreenPrefix}_{suffix}";
        public string Action(string suffix) => $"{ActionPrefix}_{suffix}()";
        public string ActionWithId(string suffix, long id) => $"{ActionPrefix}_{suffix}({id})";
        public string HostId(string suffix) => $"{ScreenPrefix}_{suffix}";
        public string ModuleHostId(string suffix) => $"{ScreenPrefix}_{ModulePrefix}-right-service-{suffix}";
        public string ModuleClass(string suffix) => $"{ModulePrefix}-{suffix}";
    }

    public sealed class CdhaReturnResultViewModel
    {
        public CdhaReturnResultOptions Options { get; init; } = new();
        public List<Patient> Patients { get; init; } = new();
        public List<ResultCDHA> Results { get; init; } = new();
        public Patient? PatientInfo { get; init; }
        public string MedicalRecordName { get; init; } = string.Empty;
        public DateTime? DisplayGetSampleTime { get; init; }
        public DateTime? DisplayReturnResultTime { get; init; }
        public string ReaderName { get; init; } = string.Empty;
    }
}
