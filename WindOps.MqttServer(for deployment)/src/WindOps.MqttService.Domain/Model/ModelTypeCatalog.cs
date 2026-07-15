namespace WindOps.MqttService.Domain.Model;

/// <summary>
/// The authoritative catalog of all 11 turbine model types and their exact tag lists,
/// transcribed verbatim from the MQTT Embedded v1 spec (Section 7) and the Type 11 spec
/// (Section 5), which in turn mirror Vesratile.Common/TypeX.cs FieldType strings.
/// </summary>
public static class ModelTypeCatalog
{
    // ----- Verbatim tag lists (order preserved; matches legacy CSV field order) -----

    private const string Type1Tags =
        "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, WindSpeed, Pitch, Status, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, Ambient_Temp, nacel_temp, Gear_Temp, Gen1_Temp, Control_Temp, Bearing_Temp, Total_Hours, Line_Ok, Turbine_Ok, Run_Hours, Gen1_Hours, Hydraulic_Temp, Date_S, Time_S";

    private const string Type2M1Tags =
        "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, Power, WindSpeed, GRPM, RRPM, G1_Temp, G2_Temp, G3_Temp, G4_Temp, G5_Temp, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, PAT_Gen1, PAT_Gen2, Import_Kwh, Gen1_Hours, Gen2_Hours, Date, Time, Status, Date_S, Time_S";

    private const string Type2M2Tags =
        "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, Power, WindSpeed, GRPM, RRPM, G1_Temp, G2_Temp, G3_Temp, G4_Temp, G5_Temp, G6_Temp, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, PAT_Gen1, PAT_Gen2, Import_Kwh, Gen1_Hours, Gen2_Hours, Date, Time, Status, Date_S, Time_S";

    private const string Type3Tags =
        "Message_ID, IMEI, DATE_F, TIME_F, Project_Version, ID_Number, GRPM, RRPM, Windspeed, Power, Reactive_Power, Time, Date, Hydraulic_Pressure, Nacelle_Position, Frequency, Power_Factor, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Thyristor_Temp, Main_Panel_Temp, Gen1_Temp, Gen2_Temp, Bearing_Temp, Gear_Temp, Ambient_Temp, Nacel_Temp, Temp9, Temp10, Production_Total, Total_Hours, PAT_Gen1, Gen1_Hours, PAT_Gen2, Gen2_Hours, Import_Kwh, Import_Kvarh, Yaw_CW_Counts, Yaw_CCW_Counts, Dummy1, Dummy2, Dummy3, Dummy4, Dummy5, Dummy6, Dummy7, Dummy8, Dummy9, Dummy10, Dummy11, CPCM, Status, Date_S, Time_S";

    private const string Type4Tags =
        "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, Power, Windspeed, GRPM, RRPM, Nacel_Temp, Gen1_Temp, Gen2_Temp, Gen_Bear1_Temp, Gen_Bear2_Temp, Gear_Oil_Temp, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, PAT_Gen1, PAT_Gen2, Import_Kwh, Gen1_Hours, Gen2_Hours, Date, Time, Yaw_Angle, Twist_Pulse, Status, Date_S, Time_S";

    private const string Type5Tags =
        "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Neutral_Current, Resistive_Power_Fundamental_Harmonics, Resistive_Power_Fundamental, Reactive_Power, Apparent_Power, Frequency, R_Power_factor, Y_Power_factor, B_Power_factor, Average_Power_factor, Angle_V1, Angle_V2, Angle_V3, Average_Voltage, Import_Fundamental_Harmonic, Export_Fundamental_Harmonic, Import_Fundamental, Export_Fundamental, Reactive_Quadrat_1, Reactive_Quadrat_4, Reactive_Quadrat_2, Reactive_Quadrat_3, Apparent, Apparent_Import, Apparent_Export, Date_S, Time_S";

    private const string Type6Tags =
        "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, WindSpeed, Pitch, Status_Old, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, PAM_Gen0, PAM_Gen1, PAM_Gen2, PATP_Gen0, PATP_Gen1, PATP_Gen2, Total_Hours, Line_Ok, Turbine_Ok, Run_Hours, Gen1_Hours, Month_Total, Month_Line_Ok, Month_Turbine_Ok, Month_Run, Month_Gen1, Trip_Total, Trip_Line_Ok, Trip_Turbine_Ok, Trip_Run, Trip_Gen1, Status, Ambient_Temp, Nacel_Temp, Gear_Temp, Gen1_Temp, Control_Temp, Bearing_Temp, Hydraulic_Temp, Date_S, Time_S";

    private const string Type7Tags =
        "Message_ID, IMEI, DATE_F, TIME_F, Project_Version, ID_Number, RRPM, GRPM, Windspeed, Date, Time, Power, Reactive_Power, L_N_Voltage_R, L_N_Voltage_Y, L_N_Voltage_B, L_L_Voltage_RY, L_L_Voltage_YB, L_L_Voltage_BR, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, Active_Total_Gen_Import, Active_Total_Gen_Export, Reactive_Total_Gen_Import, Reactive_Total_Gen_Export, Active_Gen1_Import, Active_Gen1_Export, Reactive_Gen1_Import, Reactive_Gen1_Export, Active_Gen2_Import, Active_Gen2_Export, Reactive_Gen2_Import, Reactive_Gen2_Export, G1_Connected_Counts, G2_Connected_Counts, Gen_Init_Date, Gen_Init_Time, Status, Control_Panel_Temp, Gear_Bearing1_Temp, Gear_Bearing2_Temp, Gear_Box_Oil_Temp, Gen_Winding1_Temp, Gen_Winding2_Temp, Gen_DE_Bearing_Temp, Gen_DE_NDE_Bearing_Temp, Nacelle_Temp, Main_Bearing_Temp, Transformer_Oil_Temp, Nacelle_Position, Cable_Twist, Tip_Pressure, Kwh_Positive, Kwh_Negative, Kvar_Positive, Kvar_Negative, Total_Hours, Operate_Hours, Grid_Failure_Hours, Stopped_Hours, Min3_Wind_Speed, Min3_Wind_Dir, Min3_Active_Power, Date_S, Time_S";

    private const string Type8Tags =
        "Message_ID, IMEI, DATE_F, TIME_F, Project_Version, ID_Number, RRPM, GRPM, Windspeed, Date, Time, Power, Reactive_Power, L_N_Voltage_R, L_N_Voltage_Y, L_N_Voltage_B, L_L_Voltage_RY, L_L_Voltage_YB, L_L_Voltage_BR, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, Active_Total_Gen_Import, Active_Total_Gen_Export, Reactive_Total_Gen_Import, Reactive_Total_Gen_Export, Active_Gen1_Import, Active_Gen2_Import, Active_Gen1_Export, Active_Gen2_Export, Reactive_Gen1_Import, Reactive_Gen2_Import, Reactive_Gen1_Export, Reactive_Gen2_Export, G1_Connected_Counts, G2_Connected_Counts, Gen_Init_Date, Gen_Init_Time, Status, Control_Panel_Temp, Gear_Bearing1_Temp, Gear_Bearing2_Temp, Gear_Box_Oil_Temp, Gen_Winding1_Temp, Gen_Winding2_Temp, Gen_DE_Bearing_Temp, Gen_DE_NDE_Bearing_Temp, Nacelle_Temp, Nacelle_Position, Cable_Twist, Kwh_Positive, Kwh_Negative, Kvar_Positive, Kvar_Negative, Total_Hours, Operate_Hours, Grid_Failure_Hours, Stopped_Hours, Min3_Wind_Speed, Min3_Wind_Dir, Min3_Active_Power, Date_S, Time_S";

    private const string Type9Tags =
        "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, Windspeed, Pitch, Reactive_Power, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Frequency, Power_factor, P_Kwh, C_Kwh, P_Kvarh, C_Kvarh, Prev_P_Kwh, Prev_C_Kwh, Prev_P_Kvarh, Prev_C_Kvarh, G1_P_Kwh, G1_C_Kwh, G1_P_Kvarh, G1_C_Kvarh, G2_P_Kwh, G2_C_Kwh, G2_P_Kvarh, G2_C_Kvarh, Oil_Pressure, Oil_Min, Twist, Nacelle, Wind_Direction, Wind_Vane, G1_L1Temp, G1_L2Temp, G1_L3Temp, G2_L1Temp, Gear_OilSump, Hub_Bearing, Outdoor, G2_L2Temp, Gearbox_HSS, Capacit_Panel, G2L3, Fluid_Coupling, GBearing_DE, GBearing_NDE, Nacel, HSS_Outer, Internal_Main, Password_Level, Access_Rights, DataScan_Count, Status, Operate_Timer, Stopped_Timer, WP3000Ok_Timer, GridOk_Timer, Gen1_Hours, Gen2_Hours, Prev_Operate_Timer, Prev_Stopped_Timer, Prev_WP3000Ok_Timer, Prev_GridOk_Timer, Eventlog, OPC_ID, Date_S, Time_S";

    private const string Type10Tags =
        "Message_ID, IMEI, DATE_F, TIME_F, Project_Version, ID_Number, GRPM, RRPM, Windspeed, Pitch, Status, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, Production_Total, Total_Hours, Line_Hours, Line_Ok, Turbine_Ok, Run_Hours, Gen1_Hours, Gen2_Hours, Ambient_Temp, Gen1_Temp, Gear_Temp, Gen2_Temp, Hydraulic_Temp, Nacel_Temp, Control_Temp, Bearing_Temp, Date_S, Time_S";

    private const string Type11Tags =
        "Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, tag_grpm, tag_rrpm, tag_windspd, tag_pitch, tag_react, tag_date, tag_time, tag_power, tag_status, tag_warning, tag_prod_kwh, tag_cons_kwh, tag_prod_kvarh, tag_cons_kvarh, tag_yaw_dir, tag_yaw_angle, tag_r_vol, tag_y_vol, tag_b_vol, tag_r_curr, tag_y_curr, tag_b_curr, tag_freq, tag_pow_factor, tag_small_g_kwh, tag_big_g_kwh, tag_pow_10_mins, tag_wind_10_mins, tag_gw_temp, tag_gv_temp, tag_gu_temp, tag_thy_temp, tag_amb_temp, tag_gearbox_temp, tag_nacl_temp, tag_gearbox_hss_temp, tag_cap_pnl_temp, tag_small_gw_temp, tag_small_gv_temp, tag_small_gu_temp, tag_hub_bear_temp, tag_fluid_couple_temp, tag_gen_de_bear_temp, tag_gen_nde_bear_temp, tag_hss_otr_temp, tag_intrnl_temp, tag_gad_kwh, tag_gam_kwh, tag_gay_kwh, tag_total_hrs, tag_access_hrs, tag_work_hrs, tag_wtg_ok_hrs, tag_grid_ok_hrs, tag_mac_tdy_avblty, tag_mac_mth_avblty, tag_mac_yr_avblty, tag_grid_tdy_avblty, tag_grid_mth_avblty, tag_grid_yr_avblty, tag_capcty_tdy_avblty, tag_capcty_mth_avblty, tag_capcty_yr_avblty, Log_Val, Acc_Val, Dummy1, Dummy2, Dummy3, Dummy4, Dummy5, Dummy6, Dummy7, Dummy8, Dummy9, Dummy10, Dummy11, Dummy12, Dummy13, Dummy14, Dummy15, Dummy16, Date_S, Time_S";

    /// <summary>Event tag names shared by all model types (Embedded spec Section 5).</summary>
    public static readonly IReadOnlyList<string> EventTags = new[]
    {
        "Message_ID", "IMEI", "Date_F", "Time_F", "Status", "Date", "Time", "Date_S", "Time_S", "Project_Version"
    };

    private static readonly Dictionary<int, ModelTypeDefinition> ByModelType = Build();

    private static ModelTypeVariant Variant(string name, string csv) =>
        new(name, csv.Split(',').Select(s => TagClassifier.Define(s)).ToList());

    private static Dictionary<int, ModelTypeDefinition> Build()
    {
        var defs = new List<ModelTypeDefinition>
        {
            new(1,  new[] { "WTV" },                new[] { Variant("Type1", Type1Tags) }),
            new(2,  new[] { "WTN", "WTP", "WTC" },   new[] { Variant("M1", Type2M1Tags), Variant("M2", Type2M2Tags) }),
            new(3,  new[] { "WTM" },                new[] { Variant("Type3", Type3Tags) }),
            new(4,  new[] { "WTN", "WTP", "WTC" },   new[] { Variant("Type4", Type4Tags) }),
            new(5,  new[] { "WTE" },                new[] { Variant("Type5", Type5Tags) }),
            new(6,  new[] { "WTV" },                new[] { Variant("Type6", Type6Tags) }),
            new(7,  new[] { "WTD" },                new[] { Variant("Type7", Type7Tags) }),
            new(8,  new[] { "WTD" },                new[] { Variant("Type8", Type8Tags) }),
            new(9,  new[] { "WTD" },                new[] { Variant("Type9", Type9Tags) }),
            new(10, new[] { "WTV" },                new[] { Variant("Type10", Type10Tags) }),
            new(11, new[] { "WTS" },                new[] { Variant("Type11", Type11Tags) }),
        };
        return defs.ToDictionary(d => d.ModelType);
    }

    public static IReadOnlyCollection<ModelTypeDefinition> All => ByModelType.Values;

    public static bool TryGet(int modelType, out ModelTypeDefinition definition) =>
        ByModelType.TryGetValue(modelType, out definition!);

    public static ModelTypeDefinition Get(int modelType) =>
        ByModelType.TryGetValue(modelType, out var d)
            ? d
            : throw new ArgumentOutOfRangeException(nameof(modelType), modelType, "Unknown model_type (expected 1-11).");
}
