using System;
using System.IO;
using UnityEngine;

namespace ThePencilRoom
{
    public enum PencilColor
    {
        Natural = 0,
        Yellow = 1,
        Red = 2,
        Black = 3,
        Teal = 4,
        Green = 5,
        Orange = 6,
        White = 7
    }

    public enum GraphiteGrade
    {
        HB = 0,
        B2 = 1,
        B4 = 2
    }

    public enum PencilStage
    {
        RawBlock = 0,       // Untouched cedar wood block
        Grooved = 1,        // Center channel carved by knife or groove machine
        LeadFitted = 2,     // Cut graphite stick placed in channel
        Glued = 3,          // Glue brushed along channel
        Assembled = 4,      // Second half + press clamped
        Trimmed = 5,        // Excess wood trimmed to length
        Sanded = 6,         // Smoothed body
        Painted = 7,        // Coated in Yellow/Red/Black/Teal paint
        Completed = 8       // Ferrule & eraser crimped -> ready for inspection!
    }

    public enum RawPartKind
    {
        PencilWorkpiece = 0,
        GraphiteRod = 1,
        CedarTopHalf = 2,
        FerruleKit = 3,
        FinishedBox = 4,
        PowderPouch = 5,
        UnfiredLeadRod = 6
    }

    public enum QualityGrade
    {
        F = 0, // 0..29 Rejected
        D = 1, // 30..49 Usually rejected
        C = 2, // 50..69 Discounted
        B = 3, // 70..89 Standard
        A = 4  // 90..100 Bonus + Rep
    }

    [Serializable]
    public struct QualityReport
    {
        public int Straightness;       // 0..20
        public int CoreAlignment;      // 0..20
        public int SurfaceSmoothness;  // 0..15
        public int PaintCoverage;      // 0..15
        public int LengthAccuracy;     // 0..10
        public int FerruleAndEraser;   // 0..10
        public int Intactness;         // 0..10

        public bool PaintSmudged;
        public bool WoodCracked;
        public bool LeadMisaligned;
        public bool WrongColorOrGrade;
        public bool BuiltByMachine;
        public bool GlueOverflow;
        public bool OverSanded;
        public bool TipBluntOrSnapped;
        public bool TipUneven;

        public int TotalScore => Mathf.Clamp(
            Straightness + CoreAlignment + SurfaceSmoothness + PaintCoverage + LengthAccuracy + FerruleAndEraser + Intactness,
            0, 100);

        public QualityGrade Grade
        {
            get
            {
                int s = TotalScore;
                if (s >= 90) return QualityGrade.A;
                if (s >= 70) return QualityGrade.B;
                if (s >= 50) return QualityGrade.C;
                if (s >= 30) return QualityGrade.D;
                return QualityGrade.F;
            }
        }

        public string BuildDefectSummary()
        {
            var sb = new System.Text.StringBuilder();
            if (WoodCracked) sb.Append("Gỗ nứt; ");
            if (LeadMisaligned) sb.Append("Lệch lõi chì; ");
            if (GlueOverflow) sb.Append("Keo tràn; ");
            if (OverSanded) sb.Append("Mài mỏng/xước; ");
            if (PaintSmudged) sb.Append("Sơn lem/chảy; ");
            if (WrongColorOrGrade) sb.Append("Sai màu/độ cứng; ");
            if (LengthAccuracy < 6) sb.Append("Quá ngắn/sai dài; ");
            if (FerruleAndEraser < 6) sb.Append("Tẩy gắn lệch; ");
            if (TipBluntOrSnapped) sb.Append("Đầu chì cùn/gãy; ");
            if (TipUneven) sb.Append("Gọt vát lệch; ");
            if (Intactness < 7) sb.Append("Va đập trầy; ");
            return sb.Length == 0 ? "Không có lỗi." : sb.ToString().TrimEnd(' ', ';');
        }
    }

    public enum MiniMechanicMode
    {
        None = 0,
        SteadyDragPressure = 1,
        AlignSnapClick = 2,
        GlueJustRight = 3,
        RotateSand360 = 4,
        PaintRotateTiming = 5,
        ScrewPressClamp = 6,
        PhysicalChisel = 7,
        KneadAndExtrude = 8,
        KilnFiring = 9,
        FerruleCrimp = 10,
        SharpenTip = 11
    }

    public struct StationHudFeedback
    {
        public bool Active;
        public MiniMechanicMode Mode;
        public string Title;
        public string VerbHint;
        public float PrimaryProgress;   // 0..1 overall completion or depth
        public float GaugeValue;        // 0..1 pressure / cut pos / glue level / paint load
        public float SweetMin;          // 0..1 target zone min
        public float SweetMax;          // 0..1 target zone max
        public float DangerMin;         // 0..1 danger threshold
        public float TrackDeviation;    // -1..1 for steady hand or angle/alignment delta
        public int SectorMask;          // 8-bit bitmask for 360 degree coverage
        public int SubStepDone;         // e.g. 2/3 groove passes
        public int SubStepTotal;
        public string StatusWarning;
        public bool IsInSweetSpot;
        public float ExtraAngleDeg;     // -15..+15 blade angle for PhysicalChisel
        public string ExtraWoodInfo;    // Grain / Moisture / Hardness summary
        public bool KnotAlert;          // True when near wood knot
    }

    [Serializable]
    public class OrderSpec
    {
        public int OrderNumber;
        public int Day;
        public string CodeName;
        public int RequiredCount;
        public PencilColor RequiredColor;
        public GraphiteGrade RequiredGrade;
        public QualityGrade MinQualityGrade;
        public float DueHour;
        public bool ForbidMachines;
        public bool NoBranding;
        public string ForemanInstruction;
        public string CreepyMemo;
        public int RewardCredits;
        public int ReputationGain;
    }

    [Serializable]
    public class PencilRoomProfile
    {
        public int SaveVersion = 10;
        public int Day = 1;
        public float HourOfDay = 8.0f; // 08:00 -> 22:00
        public int Credits = 120;
        public int Reputation = 0;

        public int ActiveOrderIndex = 0;
        public int DeliveredToday = 0;
        public int RejectedToday = 0;
        public bool OrderCompletedToday = false;

        // Player Tools (GDD Section 6)
        public bool HasSharpKnife = false;       // 150 Cr
        public bool HasAutoClamp = false;        // 300 Cr
        public bool HasGraphiteRuler = false;    // 250 Cr
        public bool HasAdvInspector = false;     // 400 Cr

        // Automation Machines (GDD Section 6 MVP)
        public bool HasGrooveMachine = false;    // 800 Cr
        public bool HasGraphiteMachine = false;  // 650 Cr
        public int MachineDustLevel = 0;         // 0..100
        public bool GrooveMachineJammed = false;
        public bool GraphiteMachineJammed = false;
        public bool PowerBreakerOn = true;

        // Consumables & Room Progression
        public int GlueStock = 12;
        public int PaintStock = 16;
        public bool MachineRoomOpen = false;
        public bool LockedCorridorOpen = false;
        public bool BasementHatchOpen = false;
        public int CollectedCluesMask = 0;
        public int MemoryEchoesMask = 0;
        public int ReturnDropsMask = 0;
        public int LoopResetCount = 0;
        public int MemoryLevel = 0; // 0..100% (Art Bible v2.0 Memory visual progression)
        public int TotalCraftedEver = 0;
        public int TotalInspectScoreSum = 0;

        // Settings / UX & 7-Day Narrative Flags
        public bool AssistMode = false;
        public string EndingReached = "";

        public bool KeptRedPencil_Day2 = false;
        public bool Day2AnomalyTriggered = false;
        public bool SavedMemoryPencil_Day3 = false;
        public int SavedMemoryPencilCount = 0;
        public bool Day4LetterTriggered = false;
        public bool ReadForbiddenLetter_Day4 = false;
        public bool DestroyedLetter_Day4 = false;
        public bool InterruptedMachine_Day5 = false;
        public bool Day5Processing3Paused = false;
        public bool ListenedToOwnRecording_Day6 = false;
        public bool CompletedFinalOrder_Day7 = false;
        public bool EnteredControlRoom_Day7 = false;
        public bool DestroyedSystem_Day7 = false;

        // FINAL Script Story Flags (#07 Painter / Professor / #06 Surprise)
        public bool EnteredArchiveDay6 = false;
        public bool HasBreakerKey = false;
        public bool HasDiary = false;
        public bool HasFile06 = false;
        public bool HeardChainsDay1 = false;
        public bool SawDrawingDay2 = false;
        public bool SawKilnWarningDay3 = false;
        public bool TriggeredArtistReflexDay4 = false;
        public bool FoundCloth06Day5 = false;
    }

    public static class PencilRoomSave
    {
        private static string FilePath => Path.Combine(Application.persistentDataPath, "the_pencil_room_save.json");

        public static PencilRoomProfile Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var p = JsonUtility.FromJson<PencilRoomProfile>(File.ReadAllText(FilePath));
                    if (p != null && p.SaveVersion >= 10)
                    {
                        p.Day = Mathf.Clamp(p.Day, 1, 7);
                        return p;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PencilRoomSave] Reset to fresh save: {ex.Message}");
            }
            return new PencilRoomProfile();
        }

        public static void Save(PencilRoomProfile profile)
        {
            if (profile == null) return;
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(profile, true));
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PencilRoomSave] Save failed: {ex.Message}");
            }
        }

        public static void Delete()
        {
            try { if (File.Exists(FilePath)) File.Delete(FilePath); } catch { }
        }
    }
}
