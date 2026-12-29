using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TenantCore.Infrastructure.Persistence.ClinicMigrations
{
    // ipd-clinical-flow D8 — hand-written part of the AddIpdClinicalRecord migration.
    //
    // Seeds the spec §12 gynae/obstetric master-list values as GLOBAL defaults (ApplicationId
    // NULL, visible to every clinic, read-only in the UI). Unlike the older lookup seeds (which use
    // InsertData), every row here is a guarded insert: it is skipped when a global row with the
    // same Type and the same Value (case-insensitive) already exists — several spec values
    // ("Urine routine", "Not significant", …) already exist and would otherwise break the unique
    // (ApplicationId, Type, Value) index and fail the migration. Ids are deterministic
    // (prefix e91 + 5-digit type), so Down() removes exactly what this migration could have added.
    public partial class AddIpdClinicalRecord
    {
        private static readonly DateTime SeedTime = new(2026, 11, 21, 0, 0, 0, DateTimeKind.Utc);

        // (HistoryItemType value, values) — mirrors TenantCore.Shared.Enums.HistoryItemType.
        private static readonly (int Type, string[] Values)[] IpdLookupSeed =
        [
            (1, ["3-4 days / 30 days / regular", "5 days / 28 days / regular", "Irregular cycles", "Scanty flow", "Heavy flow with clots"]),
            (2, ["Not significant", "Hypertension", "Diabetes mellitus", "Hypothyroidism", "Asthma", "Previous abdominal surgery",
                 "Previous LSCS", "Drug allergy", "Blood transfusion in past"]),
            (3, ["Not significant", "Diabetes in family", "Hypertension in family", "Twin pregnancy in family", "Congenital anomaly in family"]),
            (4, ["Uterus term size", "Cephalic presentation", "Breech presentation", "Transverse lie", "FHS regular",
                 "Uterine contractions 3 in 10 minutes", "Scar tenderness absent"]),
            (5, ["Cervical os closed", "Os 2 cm", "Os 4 cm", "Os fully dilated", "Membranes intact", "Membranes ruptured, clear liquor",
                 "Meconium-stained liquor", "Vertex at station 0"]),
            (8, ["Primigravida at term in labour", "Multigravida at term in labour", "Post-dated pregnancy", "Pre-eclampsia",
                 "Gestational diabetes mellitus", "Oligohydramnios", "Breech presentation", "Previous LSCS in labour",
                 "Antepartum haemorrhage", "Premature rupture of membranes", "Missed abortion", "Incomplete abortion",
                 "Ectopic pregnancy", "Fibroid uterus", "Ovarian cyst", "Menorrhagia", "Pelvic inflammatory disease"]),
            (9, ["Hb", "Blood group and Rh", "Urine routine", "HIV", "HBsAg", "VDRL", "Blood sugar fasting and post meal", "OGTT",
                 "Thyroid profile (TSH)", "USG obstetric", "NST", "Platelet count", "LFT", "KFT"]),
            (10, ["Labour pains", "Pain in abdomen", "Leaking per vaginum", "Bleeding per vaginum", "Decreased fetal movements",
                  "Headache and blurring of vision", "Swelling of feet", "Fever", "Vomiting", "Burning micturition", "Amenorrhoea"]),
            (11, ["G1P0", "G2P1L1", "G2P0A1", "G3P2L2", "Previous normal delivery", "Previous LSCS", "Previous abortion",
                  "Previous stillbirth", "Conceived after treatment"]),
            (12, ["Pulse", "BP", "Temperature", "Pallor present", "Pallor absent", "Pedal oedema present", "Pedal oedema absent",
                  "Per abdomen: uterus term size, cephalic, FHS regular", "Per speculum: cervix healthy",
                  "Per vaginum: os 3 cm dilated, 50 percent effaced, vertex at station -1, membranes intact"]),
            (13, ["Nil by mouth", "Monitor FHS every 30 minutes", "Strict BP monitoring", "Shift to labour room", "Prepare for LSCS",
                  "Catheterise and keep intake-output chart"]),
            (14, ["Normal vaginal delivery", "Vacuum-assisted", "Forceps-assisted", "LSCS", "LSCS with tubal ligation"]),
            (15, ["Episiotomy and repair", "Normal delivery", "Lower segment caesarean section", "Dilatation and curettage",
                  "Suction evacuation", "Hysterectomy", "Laparoscopic cystectomy", "Cervical encirclage", "Manual removal of placenta"]),
            (16, ["IV fluids", "Antibiotics", "Oxytocin augmentation", "Magnesium sulphate", "Antihypertensives", "Insulin",
                  "Blood transfusion", "Analgesics", "Iron sucrose infusion"]),
            (17, ["None", "Postpartum haemorrhage", "Perineal tear", "Wound infection", "Eclampsia", "Anaemia", "Retained products",
                  "Pre-eclampsia"]),
            (18, ["Mother and baby stable", "Afebrile, vitals stable", "Uterus well contracted, lochia normal", "Wound clean and healthy",
                  "Breastfeeding established", "Baby referred to NICU, mother stable"]),
            (19, ["Exclusive breastfeeding for 6 months", "Iron and calcium tablets as prescribed",
                  "Review after 7 days, or for suture removal on day 7", "Avoid heavy lifting for 6 weeks",
                  "Newborn vaccines as per schedule", "Return at once for fever, heavy bleeding, foul discharge or wound pus"]),
            (20, ["Discharged, improved", "Discharged on request", "Left against medical advice (LAMA)", "Referred to another hospital",
                  "Absconded", "Expired"]),
            (21, ["Baby cried immediately", "Apgar 8 and 9", "Skin-to-skin done", "Breastfeeding initiated", "Vitamin K given",
                  "BCG, OPV and Hepatitis B given", "Baby shifted to NICU"]),
            (22, ["Inj. Oxytocin", "Inj. Ceftriaxone", "Inj. Paracetamol", "Inj. Pantoprazole", "Inj. Tranexamic acid",
                  "Tab. Iron and folic acid", "Tab. Calcium", "Syrup lactulose"])
            // 23–26 (Surgeon, Assistant, Anaesthetist, Sister) are clinic-specific names — not seeded.
        ];

        private static string SeedId(int type, int index) => $"e91{type:D5}-0000-0000-0000-{index + 1:D12}";

        private static void SeedIpdClinicalLookups(MigrationBuilder migrationBuilder)
        {
            var createdAt = SeedTime.ToString("yyyy-MM-ddTHH:mm:ss");
            foreach (var (type, values) in IpdLookupSeed)
            {
                for (var i = 0; i < values.Length; i++)
                {
                    var value = values[i].Replace("'", "''");
                    migrationBuilder.Sql($@"
INSERT INTO [clinic].[HistoryLookupItems] ([Id], [ApplicationId], [Type], [Value], [CreatedAt])
SELECT '{SeedId(type, i)}', NULL, {type}, N'{value}', '{createdAt}'
WHERE NOT EXISTS (
    SELECT 1 FROM [clinic].[HistoryLookupItems]
    WHERE [ApplicationId] IS NULL AND [Type] = {type} AND LOWER([Value]) = LOWER(N'{value}'));");
                }
            }
        }

        private static void RemoveIpdClinicalLookups(MigrationBuilder migrationBuilder)
        {
            foreach (var (type, values) in IpdLookupSeed)
            {
                var ids = string.Join(", ", values.Select((_, i) => $"'{SeedId(type, i)}'"));
                migrationBuilder.Sql($"DELETE FROM [clinic].[HistoryLookupItems] WHERE [Id] IN ({ids});");
            }
        }
    }
}
