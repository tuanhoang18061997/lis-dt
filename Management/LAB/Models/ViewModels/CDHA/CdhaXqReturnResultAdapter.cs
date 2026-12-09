using Management.BL;
using Management.Models;
using System.Collections.Generic;
using System.Linq;

namespace Management.Models.ViewModels.CDHA
{
    // The ONLY module-dependent mapping for the XQ ReturnResult migration.
    // Future CT/MR/SA modules use separate adapters, not changes to shared Razor.
    public static class CdhaXqReturnResultAdapter
    {
        public static CdhaReturnResultOptions Options() => new()
        {
            ModulePrefix = "xq",
            ScreenPrefix = "returnresult",
            ActionPrefix = "ReturnResult",
            ModuleTitle = "X Quang",
            PacsTitle = "XQ PACS Viewer",
            PacsDefaultSize = "75",
            ReaderNameSuffix = "userReturnResultXQ",
            EnablePacs = true,
            EnablePrint = true,
            EnableInvalid = true,
            EnableSignedPdf = true,
            IsReadOnly = true
        };

        public static CdhaReturnResultViewModel Create(
            List<Patient>? patients = null,
            List<ResultCDHA>? results = null,
            Patient? patient = null,
            List<BenhAnModel>? medicalRecords = null)
        {
            var record = medicalRecords?.FirstOrDefault(x => x.Id == patient?.BenhAn);
            return new CdhaReturnResultViewModel
            {
                Options = Options(),
                Patients = patients ?? new(),
                Results = results ?? new(),
                PatientInfo = patient,
                MedicalRecordName = record?.Name ?? string.Empty,
                DisplayGetSampleTime = patient?.GetSampleTimeXQ,
                DisplayReturnResultTime = patient?.ReturnResultTimeXQ,
                ReaderName = patient?.UserReturnXQ?.Name ?? string.Empty
            };
        }
    }
}
